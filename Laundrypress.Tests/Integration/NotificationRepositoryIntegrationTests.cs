using Dapper;
using Laundrypress.App.Helpers;
using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Services.Messagerie;

namespace Laundrypress.Tests.Integration;

public sealed class NotificationRepositoryIntegrationTests(BaseDeTestFixture fixture) : IClassFixture<BaseDeTestFixture>
{
    [FaitSiBaseDeTest]
    [Trait("Category","Integration")]
    public async Task ParcoursServiceReel_EnregistreUnRappelPrepareDansLaBase()
    {
        var cfg=fixture.Parametres; var factory=new DbConnectionFactory(new ParametresConnexion(cfg.Host??"localhost",cfg.Port,cfg.Database!,cfg.Username??"",cfg.Password??""));
        await new DatabaseInitializer(factory).InitialiserAsync(); var suffix=Guid.NewGuid().ToString("N"); var clientId=0; var commandeId=0;
        await using(var c=new Npgsql.NpgsqlConnection(fixture.Chaine))
        {
            await c.OpenAsync(); var user=await c.ExecuteScalarAsync<int>("SELECT id FROM utilisateur WHERE actif ORDER BY id LIMIT 1");
            clientId=await c.ExecuteScalarAsync<int>("INSERT INTO client(nom,telephone,accepte_whatsapp) VALUES(@n,@t,true) RETURNING id",new{n="Parcours "+suffix,t="+237"+DateTime.UtcNow.Ticks.ToString()[^9..]});
            commandeId=await c.ExecuteScalarAsync<int>(@"INSERT INTO commande(numero_ticket,client_id,utilisateur_id,date_depot,date_prevue,statut,montant_total)
VALUES(@ticket,@client,@user,CAST(@date AS timestamp),CAST(@date AS timestamp),'Pret',1500) RETURNING id",new{ticket="PR-"+suffix,client=clientId,user,date=DateTime.Now.AddDays(-5)});
            await c.ExecuteAsync("INSERT INTO historique_statut(commande_id,ancien_statut,nouveau_statut,date_changement,utilisateur_id) VALUES(@id,'EnTraitement','Pret',CAST(@date AS timestamp),@user)",new{id=commandeId,user,date=DateTime.Now.AddDays(-5)});
        }
        try
        {
            var repo=new NotificationRepository(factory); var service=new NotificationClientService(repo,new ClientRepository(factory),null!,new ParametresFake(),new MessagerieFake(),()=>true,()=>null,maintenant:()=>DateTime.Now,
                obtenirDetail:_=>Task.FromResult(new ResultatOperation<DetailCommande?>(true,"",new DetailCommande{Commande=new CommandeListeItem{Id=commandeId,ClientId=clientId,NumeroTicket="PR-"+suffix,DatePrevue=DateTime.Today.AddDays(2)}})),
                genererPdf:_=>Task.FromResult(new ResultatOperation<FichierFacture?>(true,"",new FichierFacture([1,2,3],"recu.pdf"))),
                configuration:()=>new ConfigurationWhatsApp{Mode=ModeWhatsApp.Lien},attendre:(_,_)=>Task.CompletedTask);
            var resultat=await service.EnvoyerRappelsAsync([commandeId]);
            Assert.Equal(1,resultat.Prepares); Assert.Equal(1,repo.CompterRappels(commandeId));
            Assert.Contains(repo.ObtenirParCommande(commandeId),x=>x.Statut=="Prepare"&&x.Type=="Rappel");
        }
        finally
        {
            await using var c=new Npgsql.NpgsqlConnection(fixture.Chaine); await c.OpenAsync();
            await c.ExecuteAsync("DELETE FROM notification_client WHERE commande_id=@id; DELETE FROM historique_statut WHERE commande_id=@id; DELETE FROM commande WHERE id=@id; DELETE FROM client WHERE id=@client",new{id=commandeId,client=clientId});
        }
    }

    private sealed class ParametresFake : IParametresService
    {
        public ParametresPressing Courants {get;}=new(); public event EventHandler? ParametresChanges {add{} remove{}}
        public Task<ResultatOperation> RechargerAsync()=>Task.FromResult(new ResultatOperation(true,""));
        public Task<ResultatOperation> EnregistrerAsync(ParametresPressing p)=>Task.FromResult(new ResultatOperation(true,""));
    }
    private sealed class MessagerieFake : IMessagerieWhatsAppFactory,IMessagerieWhatsApp
    {
        public IMessagerieWhatsApp Creer()=>this;
        public Task<ResultatEnvoi> EnvoyerFactureAsync(DestinataireWhatsApp d,string t,byte[] b,string n,ValeursMessage v,CancellationToken ct=default)=>Task.FromResult(new ResultatEnvoi(true,"Prepare","Préparé."));
        public Task<ResultatEnvoi> EnvoyerRappelAsync(DestinataireWhatsApp d,string t,byte[] pdf,string nom,ValeursMessage v,CancellationToken ct=default)=>Task.FromResult(new ResultatEnvoi(true,"Prepare","Conversation ouverte avec le reçu PDF."));
        public Task<ResultatEnvoi> EnvoyerAvisPretAsync(DestinataireWhatsApp d,string t,byte[] pdf,string nom,ValeursMessage v,CancellationToken ct=default)=>Task.FromResult(new ResultatEnvoi(true,"Prepare","Avis envoyé."));
        public Task<ResultatEnvoi> TesterAsync(string t,CancellationToken ct=default)=>Task.FromResult(new ResultatEnvoi(true,"Prepare","Test."));
    }

    [FaitSiBaseDeTest]
    [Trait("Category","Integration")]
    public async Task ConsentementEtNotificationsPersistentEtLesEchecsNeComptentPasCommeRappels()
    {
        var cfg=fixture.Parametres;
        var factory=new DbConnectionFactory(new ParametresConnexion(cfg.Host??"localhost",cfg.Port,cfg.Database!,cfg.Username??"",cfg.Password??""));
        await new DatabaseInitializer(factory).InitialiserAsync();
        var suffix=Guid.NewGuid().ToString("N"); var clientId=0; var commandeId=0;
        await using(var c=new Npgsql.NpgsqlConnection(fixture.Chaine))
        {
            await c.OpenAsync();
            var user=await c.ExecuteScalarAsync<int>("SELECT id FROM utilisateur WHERE actif ORDER BY id LIMIT 1");
            clientId=await c.ExecuteScalarAsync<int>("INSERT INTO client(nom,telephone,accepte_whatsapp) VALUES(@n,@t,false) RETURNING id",new{n="Notif "+suffix,t="+237"+DateTime.UtcNow.Ticks.ToString()[^9..]});
            commandeId=await c.ExecuteScalarAsync<int>(@"INSERT INTO commande(numero_ticket,client_id,utilisateur_id,date_depot,date_prevue,statut,montant_total)
VALUES(@ticket,@client,@user,CAST(@pret AS timestamp),CAST(@pret AS timestamp),'Pret',1500) RETURNING id;",new{ticket="NT-"+suffix,client=clientId,user,pret=DateTime.Now.AddDays(-5)});
            await c.ExecuteAsync("INSERT INTO historique_statut(commande_id,ancien_statut,nouveau_statut,date_changement,utilisateur_id) VALUES(@id,'EnTraitement','Pret',CAST(@date AS timestamp),@user)",new{id=commandeId,user,date=DateTime.Now.AddDays(-5)});
        }
        try
        {
            var clients=new ClientRepository(factory); clients.DefinirConsentementWhatsApp(clientId,true);
            Assert.True(clients.ObtenirParId(clientId)!.AccepteWhatsApp);
            var repo=new NotificationRepository(factory);
            Assert.Equal(0,repo.CompterRappels(commandeId));
            var candidats=repo.ObtenirCandidats(); Assert.Contains(candidats,x=>x.CommandeId==commandeId&&x.AccepteWhatsApp);
            repo.Enregistrer(new NotificationClient{CommandeId=commandeId,ClientId=clientId,Type="Rappel",Canal="Api",Statut="Echec",Detail="Erreur contrôlée"});
            Assert.Equal(0,repo.CompterRappels(commandeId));
            repo.Enregistrer(new NotificationClient{CommandeId=commandeId,ClientId=clientId,Type="Rappel",Canal="Lien",Statut="Prepare",Detail="Conversation ouverte"});
            Assert.Equal(1,repo.CompterRappels(commandeId));
            Assert.Equal(2,repo.ObtenirParCommande(commandeId).Count);
        }
        finally
        {
            await using var c=new Npgsql.NpgsqlConnection(fixture.Chaine); await c.OpenAsync();
            await c.ExecuteAsync("DELETE FROM notification_client WHERE commande_id=@id; DELETE FROM historique_statut WHERE commande_id=@id; DELETE FROM commande WHERE id=@id; DELETE FROM client WHERE id=@client",new{id=commandeId,client=clientId});
        }
    }
}
