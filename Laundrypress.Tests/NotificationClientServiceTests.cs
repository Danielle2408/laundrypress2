using System.Data.Common;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Laundrypress.App.Services.Messagerie;

namespace Laundrypress.Tests;

public sealed class NotificationClientServiceTests
{
    [Fact]
    public async Task EnvoyerRappel_SansConsentementEnregistreUnEchecSansAppelerMessagerie()
    {
        var contexte=CreerService(accepte:false);
        var resultat=await contexte.Service.EnvoyerRappelAsync(42);
        Assert.False(resultat.Succes); Assert.Equal("Echec",resultat.Statut);
        Assert.Contains("n'a pas accepté",resultat.Message);
        Assert.Single(contexte.Notifications.Lignes);
        Assert.Equal("Echec",contexte.Notifications.Lignes[0].Statut);
        Assert.False(contexte.Messagerie.Utilise);
    }

    [Fact]
    public async Task EnvoyerRappel_PourOperateurEstRefuse()
    {
        var contexte=CreerService(accepte:true,autorise:false);
        var resultat=await contexte.Service.EnvoyerRappelAsync(42);
        Assert.False(resultat.Succes); Assert.Equal("Accès refusé.",resultat.Message);
        Assert.Empty(contexte.Notifications.Lignes);
    }

    [Fact]
    public async Task EnvoyerRappel_AvecConsentementEnregistreLeStatutPrepare()
    {
        var contexte=CreerService(accepte:true);
        var resultat=await contexte.Service.EnvoyerRappelAsync(42);
        Assert.True(resultat.Succes); Assert.Equal("Prepare",resultat.Statut);
        Assert.Single(contexte.Notifications.Lignes); Assert.Equal("Prepare",contexte.Notifications.Lignes[0].Statut);
        Assert.True(contexte.Messagerie.Utilise);
        Assert.True(contexte.Messagerie.RecuPdfFourni);
        Assert.Equal("laundrypress",contexte.Messagerie.MarqueUtilisee);
    }

    [Fact]
    public async Task EnvoyerRappel_SiGenerationPdfEchoueNePreparePasWhatsApp()
    {
        var contexte=CreerService(accepte:true,pdfDisponible:false);
        var resultat=await contexte.Service.EnvoyerRappelAsync(42);
        Assert.False(resultat.Succes); Assert.Contains("reçu PDF",resultat.Message,StringComparison.OrdinalIgnoreCase);
        Assert.False(contexte.Messagerie.Utilise); Assert.Equal("Echec",Assert.Single(contexte.Notifications.Lignes).Statut);
    }

    [Fact]
    public async Task EnvoyerAvisPret_JointLeRecuEtEnregistreLeTypePret()
    {
        var contexte=CreerService(accepte:true);
        var resultat=await contexte.Service.EnvoyerAvisPretAsync(42);
        Assert.True(resultat.Succes); Assert.True(contexte.Messagerie.RecuPdfFourni);
        Assert.Equal("Pret",Assert.Single(contexte.Notifications.Lignes).Type);
    }

    [Fact]
    public async Task EnvoyerRappels_AppliqueReglesCompteProgressionEtAttendEntreEnvois()
    {
        var contexte=CreerService(accepte:true);
        var progressions=new List<ProgressionEnvoiRappels>(); var attentes=new List<TimeSpan>();
        var service=new NotificationClientService(contexte.Notifications,new FauxClients(new Client{Id=7,Nom="Awa",Telephone="+237677123456",AccepteWhatsApp=true}),null!,new FauxParametres(),contexte.Messagerie,()=>true,()=>9,
            obtenirDetail:_=>Task.FromResult(new ResultatOperation<DetailCommande?>(true,"",new DetailCommande{Commande=new CommandeListeItem{Id=42,ClientId=7,NumeroTicket="LP-42",DatePrevue=DateTime.Today.AddDays(2)}})),
            genererPdf:_=>Task.FromResult(new ResultatOperation<FichierFacture?>(true,"",new FichierFacture([1],"recu.pdf"))),
            configuration:()=>new ConfigurationWhatsApp{Mode=ModeWhatsApp.Api},
            attendre:(d,_)=>{attentes.Add(d);return Task.CompletedTask;});
        var candidates=new[]{42,42,43};
        // La commande 43 n'existe pas parmi les candidats et doit être ignorée.
        var resultat=await service.EnvoyerRappelsAsync(candidates,progressions.Add);
        Assert.Equal(2,resultat.Total); Assert.Equal(1,resultat.Prepares); Assert.Equal(1,resultat.Ignores);
        Assert.Equal(2,progressions.Count); Assert.Single(attentes); Assert.Equal(TimeSpan.FromMilliseconds(400),attentes[0]);
    }

    private static Contexte CreerService(bool accepte,bool autorise=true,bool pdfDisponible=true)
    {
        var client=new Client{Id=7,Nom="Awa",Telephone="+237677123456",AccepteWhatsApp=accepte};
        var commande=new CommandeListeItem{Id=42,ClientId=7,ClientNom=client.Nom,ClientTelephone=client.Telephone,NumeroTicket="LP-42",DatePrevue=DateTime.Today.AddDays(2),Statut=StatutCommande.Pret};
        var detail=new DetailCommande{Commande=commande};
        var notifications=new FauxNotifications();
        var clients=new FauxClients(client);
        var parametres=new FauxParametres();
        var messagerie=new FauxMessagerie();
        var service=new NotificationClientService(notifications,clients,null!,parametres,messagerie,()=>autorise,()=>9,
            obtenirDetail:_=>Task.FromResult(new ResultatOperation<DetailCommande?>(true,"",detail)),
            genererPdf:_=>Task.FromResult(new ResultatOperation<FichierFacture?>(pdfDisponible,pdfDisponible?"":"échec attendu",pdfDisponible?new FichierFacture([1,2,3],"recu.pdf"):null)),
            configuration:()=>new ConfigurationWhatsApp{Mode=ModeWhatsApp.Lien});
        return new(service,notifications,messagerie);
    }

    private sealed record Contexte(NotificationClientService Service,FauxNotifications Notifications,FauxMessagerie Messagerie);
    private sealed class FauxNotifications : INotificationRepository
    {
        public List<NotificationClient> Lignes { get; }=[];
        public int Enregistrer(NotificationClient notification){Lignes.Add(notification);notification.Id=Lignes.Count;return notification.Id;}
        public IReadOnlyList<NotificationClient> ObtenirParCommande(int commandeId)=>Lignes.Where(x=>x.CommandeId==commandeId).ToArray();
        public IReadOnlyList<CandidatRappel> ObtenirCandidats()=>[new(){CommandeId=42,ClientId=7,Ticket="LP-42",NomClient="Awa",Telephone="+237677123456",AccepteWhatsApp=true,DatePret=DateTime.Now.AddDays(-3)}];
        public int CompterRappels(int commandeId)=>Lignes.Count(x=>x.CommandeId==commandeId&&x.Type=="Rappel"&&x.Statut is "Prepare" or "Envoye");
        public DateTime? ObtenirDernierRappel(int commandeId)=>null;
    }
    private sealed class FauxClients(Client client) : IClientRepository
    {
        public List<Client> Rechercher(string? texte,int limite=200)=>[client]; public int CompterClients(string? texte)=>1;
        public Client? ObtenirParId(int id)=>id==client.Id?client:null; public Client? ObtenirParTelephone(string tel)=>client;
        public int Ajouter(Client c)=>c.Id; public void Modifier(Client c){} public void DefinirConsentementWhatsApp(int id,bool accepte)=>client.AccepteWhatsApp=accepte;
        public void Supprimer(int id){} public int CompterCommandes(int id)=>0; public List<Commande> ObtenirHistorique(int id,int limite=100)=>[];
        public int AjouterPoints(int id,int points,DbTransaction? tx=null)=>0; public int? RetirerPoints(int id,int points,DbTransaction? tx=null)=>0;
    }
    private sealed class FauxParametres : IParametresService
    {
        public ParametresPressing Courants { get; }=new(){NomPressing="Autre nom enregistré"}; public event EventHandler? ParametresChanges{add{}remove{}}
        public Task<ResultatOperation> RechargerAsync()=>Task.FromResult(new ResultatOperation(true,""));
        public Task<ResultatOperation> EnregistrerAsync(ParametresPressing p)=>Task.FromResult(new ResultatOperation(true,""));
    }
    private sealed class FauxMessagerie : IMessagerieWhatsAppFactory,IMessagerieWhatsApp
    {
        public bool Utilise { get; private set; } public bool RecuPdfFourni { get; private set; } public string? MarqueUtilisee {get;private set;} public IMessagerieWhatsApp Creer()=>this;
        public Task<ResultatEnvoi> EnvoyerFactureAsync(DestinataireWhatsApp d,string ticket,byte[] pdf,string nom,ValeursMessage valeurs,CancellationToken ct=default){Utilise=true;return Task.FromResult(new ResultatEnvoi(true,"Prepare","Conversation prête."));}
        public Task<ResultatEnvoi> EnvoyerRappelAsync(DestinataireWhatsApp d,string ticket,byte[] pdf,string nom,ValeursMessage valeurs,CancellationToken ct=default){Utilise=true;RecuPdfFourni=pdf.Length>0&&nom=="recu.pdf";MarqueUtilisee=valeurs.Pressing;return Task.FromResult(new ResultatEnvoi(true,"Prepare","Conversation prête."));}
        public Task<ResultatEnvoi> EnvoyerAvisPretAsync(DestinataireWhatsApp d,string ticket,byte[] pdf,string nom,ValeursMessage valeurs,CancellationToken ct=default){Utilise=true;RecuPdfFourni=pdf.Length>0&&nom=="recu.pdf";return Task.FromResult(new ResultatEnvoi(true,"Prepare","Avis prêt."));}
        public Task<ResultatEnvoi> TesterAsync(string tel,CancellationToken ct=default)=>Task.FromResult(new ResultatEnvoi(true,"Prepare","Test."));
    }
}
