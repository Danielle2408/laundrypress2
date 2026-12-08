using Dapper;
using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;
using Xunit;

namespace Laundrypress.Tests.Integration;

public sealed class StatsRepositoryIntegrationTests : IClassFixture<BaseDeTestFixture>
{
    private readonly BaseDeTestFixture _fixture;
    public StatsRepositoryIntegrationTests(BaseDeTestFixture fixture) => _fixture = fixture;

    [FaitSiBaseDeTest]
    [Trait("Category", "Integration")]
    public async Task ToutesLesRequetesFonctionnentBaseVideEtAvecDonneesEtRespectentLeMasquageMontants()
    {
        var cfg = _fixture.Parametres;
        var parametres = new ParametresConnexion(cfg.Host ?? "localhost", cfg.Port, cfg.Database!, cfg.Username ?? string.Empty, cfg.Password ?? string.Empty);
        var fabrique = new DbConnectionFactory(parametres);
        await new DatabaseInitializer(fabrique).InitialiserAsync();
        var depot = new StatsRepository(fabrique);
        var periodeVide = new PeriodeStats(new DateTime(2099, 1, 1), new DateTime(2099, 1, 2));
        _ = depot.ObtenirResumeDuJour(periodeVide.Debut, true);
        _ = depot.ObtenirRecettesParJour(periodeVide);
        _ = depot.ObtenirResumePeriode(periodeVide);
        _ = depot.ObtenirTopServices(periodeVide);
        _ = depot.ObtenirTopClients(periodeVide);
        _ = depot.ObtenirRepartitionStatuts(periodeVide);
        Assert.Null(depot.ObtenirResumeDuJour(periodeVide.Debut, false).Recette);
        Assert.Null(depot.ObtenirResumeDuJour(periodeVide.Debut, false).ImpayesMontant);

        var suffixe = Guid.NewGuid().ToString("N");
        var date = DateTime.Today;
        int clientId = 0, commandeId = 0;
        await using (var c = new Npgsql.NpgsqlConnection(_fixture.Chaine))
        {
            await c.OpenAsync();
            var utilisateurId = await c.ExecuteScalarAsync<int>("SELECT id FROM utilisateur WHERE actif ORDER BY id LIMIT 1");
            var serviceId = await c.ExecuteScalarAsync<int>("INSERT INTO service(nom) VALUES (@nom) RETURNING id", new { nom = "Integration " + suffixe });
            var vetementId = await c.ExecuteScalarAsync<int>("INSERT INTO type_vetement(nom) VALUES (@nom) RETURNING id", new { nom = "Integration " + suffixe });
            clientId = await c.ExecuteScalarAsync<int>("INSERT INTO client(nom,telephone) VALUES (@nom,@tel) RETURNING id", new { nom = "Integration " + suffixe, tel = "+237" + DateTime.UtcNow.Ticks.ToString()[^9..] });
            commandeId = await c.ExecuteScalarAsync<int>(@"INSERT INTO commande(numero_ticket,client_id,utilisateur_id,date_depot,date_prevue,statut,montant_total,montant_paye)
VALUES (@ticket,@client,@user,@jour,@prevu,'Pret',1200,200) RETURNING id;", new { ticket = "IT-" + suffixe, client = clientId, user = utilisateurId, jour = date, prevu = date.AddDays(-1) });
            await c.ExecuteAsync("INSERT INTO ligne_commande(commande_id,type_vetement_id,service_id,quantite,prix_unitaire) VALUES (@commande,@vetement,@service,2,600)", new { commande = commandeId, vetement = vetementId, service = serviceId });
            await c.ExecuteAsync("INSERT INTO paiement(commande_id,montant,mode,utilisateur_id,date_paiement) VALUES (@commande,200,'Especes',@user,@jour)", new { commande = commandeId, user = utilisateurId, jour = date });
        }

        try
        {
            var periode = new PeriodeStats(date, date.AddDays(1));
            Assert.Equal(1, depot.ObtenirResumeDuJour(date, true).Depots);
            Assert.Equal(1, depot.ObtenirResumeDuJour(date, false).ImpayesNombre);
            Assert.Null(depot.ObtenirResumeDuJour(date, false).Recette);
            Assert.Null(depot.ObtenirResumeDuJour(date, false).ImpayesMontant);
            Assert.Single(depot.ObtenirRecettesParJour(periode));
            Assert.Equal(1, depot.ObtenirResumePeriode(periode).NombreDepots);
            Assert.Contains(depot.ObtenirTopServices(periode), x => x.Quantite == 2);
            Assert.Contains(depot.ObtenirTopClients(periode), x => x.ClientId == clientId);
            Assert.Contains(depot.ObtenirRepartitionStatuts(periode), x => x.Nombre == 1);
        }
        finally
        {
            await using var c = new Npgsql.NpgsqlConnection(_fixture.Chaine);
            await c.OpenAsync();
            await c.ExecuteAsync("DELETE FROM paiement WHERE commande_id=@commande; DELETE FROM ligne_commande WHERE commande_id=@commande; DELETE FROM commande WHERE id=@commande; DELETE FROM incident WHERE commande_id=@commande; DELETE FROM client WHERE id=@client; DELETE FROM service WHERE nom=@service; DELETE FROM type_vetement WHERE nom=@vetement;", new { commande = commandeId, client = clientId, service = "Integration " + suffixe, vetement = "Integration " + suffixe });
        }
    }
}
