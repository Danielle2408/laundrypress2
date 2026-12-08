using System.Data.Common;
using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Xunit;

namespace Laundrypress.Tests;

public sealed class PaiementRetraitServiceTests
{
    [Fact]
    public async Task PaiementService_AcomptePuisSolde_PuisRefuseLeTropPercu()
    {
        var commande = new Commande { Id = 7, ClientId = 3, Statut = StatutCommande.Pret, MontantTotal = 4000, MontantPaye = 0 };
        var commandes = new DepotCommandes(commande);
        var paiements = new DepotPaiements(commandes);
        var service = new PaiementService(paiements, commandes, new ParametresTests(), new ContexteTests(), () => true,
            () => new DateTime(2026, 11, 29, 10, 0, 0));

        var premier = await service.EnregistrerAsync(7, 1500, ModePaiement.Especes);
        var second = await service.EnregistrerAsync(7, 2500, ModePaiement.Carte);
        var trop = await service.EnregistrerAsync(7, 1, ModePaiement.Especes);

        Assert.True(premier.Succes);
        Assert.Equal(1500, premier.NouveauMontantPaye);
        Assert.Equal(2500, premier.NouveauResteAPayer);
        Assert.Equal(4000, second.NouveauMontantPaye);
        Assert.Equal(0, second.NouveauResteAPayer);
        Assert.False(trop.Succes);
        Assert.Equal("Cette commande est déjà soldée", trop.Message);
    }

    [Theory]
    [InlineData(0, "Le montant doit être supérieur à zéro")]
    [InlineData(-1, "Le montant doit être supérieur à zéro")]
    [InlineData(1000.5, "Saisissez un montant entier")]
    [InlineData(2501, "Le montant dépasse le reste à payer")]
    public async Task PaiementService_RefuseLesMontantsInvalides(decimal montant, string message)
    {
        var commandes = new DepotCommandes(new Commande { Id = 7, Statut = StatutCommande.Pret, MontantTotal = 2500 });
        var service = new PaiementService(new DepotPaiements(commandes), commandes, new ParametresTests(), new ContexteTests(), () => true);
        var resultat = await service.EnregistrerAsync(7, montant, ModePaiement.Especes);
        Assert.False(resultat.Succes);
        Assert.Contains(message, resultat.Message);
    }

    [Fact]
    public async Task PaiementService_DepotConcurrentDemandeActualisation()
    {
        var commandes = new DepotCommandes(new Commande { Id = 7, Statut = StatutCommande.Pret, MontantTotal = 2500 });
        var depot = new DepotPaiements(commandes) { Concurrent = true };
        var service = new PaiementService(depot, commandes, new ParametresTests(), new ContexteTests(), () => true);
        var resultat = await service.EnregistrerAsync(7, 1000, ModePaiement.MobileMoney);
        Assert.False(resultat.Succes);
        Assert.Contains("Actualisez", resultat.Message);
    }

    [Fact]
    public async Task PaiementService_EncaisseUnFrancEtRefuseSansDroitsOuSansSession()
    {
        var commandes = new DepotCommandes(new Commande { Id = 7, Statut = StatutCommande.Recu, MontantTotal = 1 });
        var depot = new DepotPaiements(commandes);
        var service = new PaiementService(depot, commandes, new ParametresTests(), new ContexteTests(), () => true);
        Assert.True((await service.EnregistrerAsync(7, 1, ModePaiement.Especes)).Succes);

        var sansDroit = new PaiementService(depot, commandes, new ParametresTests(), new ContexteTests(), () => false);
        Assert.Equal("Accès refusé", (await sansDroit.EnregistrerAsync(7, 1, ModePaiement.Especes)).Message);
        var sansSession = new PaiementService(depot, commandes, new ParametresTests(), new ContexteTests(null), () => true);
        Assert.Contains("connecté", (await sansSession.EnregistrerAsync(7, 1, ModePaiement.Especes)).Message);
    }

    [Fact]
    public async Task RetraitService_EnchaineTransitionPointsEtCommitDansLaMemeTransaction()
    {
        var appels = new List<string>();
        var date = new DateTime(2026, 11, 29, 12, 15, 0);
        var commande = new Commande { Id = 4, ClientId = 9, Statut = StatutCommande.Pret, MontantTotal = 5500, MontantPaye = 5500 };
        var depot = new DepotCommandes(commande, appels);
        var fidelite = new FideliteTests(appels);
        var fabrique = new FabriqueUowTests(appels);
        var service = new RetraitService(depot, fidelite, fabrique, new ParametresTests(), new ContexteTests(), () => date);

        var resultat = await service.RetirerAsync(4);

        Assert.True(resultat.Succes);
        Assert.Equal(5, resultat.PointsGagnes);
        Assert.Equal(25, resultat.NouveauSoldePoints);
        Assert.Equal(new[] { "Demarrer", "ChangerStatut(Pret,Retire,2026-11-29T12:15:00.0000000)", "AjouterPoints(9,5500)", "Commit" }, appels);
        Assert.Same(fabrique.Unite.Transaction, depot.DerniereTransaction);
        Assert.Same(fabrique.Unite.Transaction, fidelite.DerniereTransaction);
    }

    [Fact]
    public async Task RetraitService_RefusEtConflitNeCreditentAucunPoint()
    {
        var appels = new List<string>();
        var pasPret = new Commande { Id = 1, ClientId = 2, Statut = StatutCommande.Recu, MontantTotal = 2500 };
        var fabrique = new FabriqueUowTests(appels);
        var fidelite = new FideliteTests(appels);
        var service = new RetraitService(new DepotCommandes(pasPret, appels), fidelite, fabrique,
            new ParametresTests(), new ContexteTests());
        Assert.Equal("Linge pas encore prêt", (await service.RetirerAsync(1)).Message);
        Assert.Empty(appels);

        var pret = new Commande { Id = 2, ClientId = 2, Statut = StatutCommande.Pret, MontantTotal = 2500, MontantPaye = 2500 };
        var depotConflit = new DepotCommandes(pret, appels) { ChangementReussi = false };
        var serviceConflit = new RetraitService(depotConflit, fidelite, fabrique,
            new ParametresTests(), new ContexteTests(), () => new DateTime(2026, 11, 29, 12, 15, 0));
        var conflit = await serviceConflit.RetirerAsync(2);
        Assert.False(conflit.Succes);
        Assert.Contains("Actualisez", conflit.Message);
        Assert.Equal(new[] { "Demarrer", "ChangerStatut(Pret,Retire,2026-11-29T12:15:00.0000000)", "Rollback" }, appels);
    }

    [Fact]
    public async Task RetraitService_EchecDuCreditAnnuleLaTransition()
    {
        var appels = new List<string>();
        var commande = new Commande { Id = 2, ClientId = 2, Statut = StatutCommande.Pret, MontantTotal = 4000, MontantPaye = 4000 };
        var depot = new DepotCommandes(commande, appels);
        var fidelite = new FideliteTests(appels) { Resultat = new(false, "Base de données injoignable", 0, 0) };
        var fabrique = new FabriqueUowTests(appels);
        var service = new RetraitService(depot, fidelite, fabrique, new ParametresTests(), new ContexteTests(),
            () => new DateTime(2026, 11, 29, 12, 15, 0));
        var resultat = await service.RetirerAsync(2);
        Assert.False(resultat.Succes);
        Assert.Equal(new[] { "Demarrer", "ChangerStatut(Pret,Retire,2026-11-29T12:15:00.0000000)", "AjouterPoints(2,4000)", "Rollback" }, appels);
    }

    [Fact]
    public async Task RetraitService_NormaliseLeTicketAvantLectureEtRetourneLeDetail()
    {
        var commande = new Commande { Id = 5, NumeroTicket = "PR-20261128-0003" };
        var depot = new DepotCommandes(commande);
        var detail = new DetailCommande { Commande = new CommandeListeItem { Id = 5, NumeroTicket = commande.NumeroTicket } };
        var service = new RetraitService(depot, new FideliteTests([]), new FabriqueUowTests([]), new ParametresTests(),
            new ContexteTests(), chargerDetail: id => Task.FromResult(new ResultatOperation<DetailCommande?>(id == 5, "", id == 5 ? detail : null)));
        var resultat = await service.ObtenirPourRetraitAsync("pr202611280003");
        Assert.True(resultat.Succes);
        Assert.Same(detail, resultat.Valeur);
        Assert.Equal("Format de ticket invalide (exemple : PR-20261128-0003)", (await service.ObtenirPourRetraitAsync("abc")).Message);
    }

    [Theory]
    [InlineData(0, 1000, false, "supérieur à zéro")]
    [InlineData(-50, 1000, false, "supérieur à zéro")]
    [InlineData(100.5, 1000, false, "entier")]
    [InlineData(1500, 1000, false, "dépasse le reste")]
    [InlineData(1000, 1000, true, "")]
    public void PaiementService_ValiderMontant_RespecteLesBornes(decimal montant, decimal reste, bool succes, string fragment)
    {
        var commandes = new DepotCommandes(new Commande { Id = 1 });
        var service = new PaiementService(new DepotPaiements(commandes), commandes, new ParametresTests(), new ContexteTests(), () => true);
        var resultat = service.ValiderMontant(montant, reste);
        Assert.Equal(succes, resultat.Succes);
        if (!string.IsNullOrEmpty(fragment)) Assert.Contains(fragment, resultat.Message);
    }

    private sealed class ParametresTests : IParametresService
    {
        public ParametresPressing Courants { get; } = new();
        public event EventHandler? ParametresChanges { add { } remove { } }
        public Task<ResultatOperation> RechargerAsync() => Task.FromResult(new ResultatOperation(true, ""));
        public Task<ResultatOperation> EnregistrerAsync(ParametresPressing nouveaux) => Task.FromResult(new ResultatOperation(true, ""));
    }

    private sealed class ContexteTests : IContexteUtilisateur
    {
        public ContexteTests() : this(new Utilisateur { Id = 6, Nom = "Caissière", Role = RoleUtilisateur.Caissier }) { }
        public ContexteTests(Utilisateur? utilisateur) => UtilisateurCourant = utilisateur;
        public Utilisateur? UtilisateurCourant { get; }
    }

    private sealed class DepotCommandes(Commande commande, List<string>? journal = null) : ICommandeRepository
    {
        public bool ChangementReussi { get; set; } = true;
        public DbTransaction? DerniereTransaction { get; private set; }
        public Commande? ObtenirParId(int id) => id == commande.Id ? commande : null;
        public Commande? ObtenirParTicket(string numeroTicket) => numeroTicket == commande.NumeroTicket ? commande : null;
        public bool ChangerStatut(int commandeId, StatutCommande ancienStatut, StatutCommande nouveauStatut,
            int utilisateurId, string? commentaire, DateTime? dateRetrait, DbTransaction? transaction = null)
        {
            journal?.Add($"ChangerStatut({ancienStatut},{nouveauStatut},{dateRetrait:O})");
            DerniereTransaction = transaction;
            if (!ChangementReussi) return false;
            commande.Statut = nouveauStatut; commande.DateRetrait = dateRetrait; return true;
        }
        public int Creer(Commande c, IReadOnlyList<LigneCommande> lignes, int utilisateurId, DbTransaction? transaction = null) => throw new NotImplementedException();
        public List<CommandeListeItem> Rechercher(string? texte, StatutCommande? statut, bool enRetardSeulement, int limite = 200) => throw new NotImplementedException();
        public int CompterRecherche(string? texte, StatutCommande? statut, bool enRetardSeulement) => throw new NotImplementedException();
        public Dictionary<StatutCommande, int> CompterParStatut() => throw new NotImplementedException();
        public List<LigneCommandeDetail> ObtenirLignes(int commandeId) => [];
        public List<HistoriqueStatutDetail> ObtenirHistorique(int commandeId) => [];
        public int ObtenirDernierNumeroTicket(DateTime jour) => throw new NotImplementedException();
        public List<CommandeListeItem> ObtenirEnRetard() => throw new NotImplementedException();
        public List<CommandeListeItem> ObtenirEnCoursLesPlusAnciennes(int limite=5) => throw new NotImplementedException();
    }

    private sealed class DepotPaiements(DepotCommandes commandes) : IPaiementRepository
    {
        private int _id;
        public bool Concurrent { get; set; }
        public ResultatEnregistrementPaiement? Enregistrer(Paiement paiement, DbTransaction? transaction = null)
        {
            if (Concurrent) return null;
            var commande = commandes.ObtenirParId(paiement.CommandeId)!;
            if (commande.Statut == StatutCommande.Annule || commande.ResteAPayer < paiement.Montant) return null;
            commande.MontantPaye += paiement.Montant;
            return new(++_id, commande.MontantPaye);
        }
        public List<PaiementDetail> ObtenirParCommande(int commandeId) => [];
        public PaiementDetail? ObtenirParId(int paiementId) => null;
        public List<PaiementDetail> ObtenirParJour(DateTime jour) => [];
        public List<CommandeListeItem> ObtenirCommandesImpayees() => [];
    }

    private sealed class FabriqueUowTests(List<string> appels) : IFabriqueUniteDeTravail
    {
        public UniteTests Unite { get; } = new(appels);
        public Task<IUniteDeTravail> DemarrerAsync() { appels.Add("Demarrer"); return Task.FromResult<IUniteDeTravail>(Unite); }
    }

    private sealed class UniteTests(List<string> appels) : IUniteDeTravail
    {
        public DbTransaction? Transaction => null;
        public Task CommitAsync() { appels.Add("Commit"); return Task.CompletedTask; }
        public Task RollbackAsync() { appels.Add("Rollback"); return Task.CompletedTask; }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FideliteTests(List<string> appels) : IFideliteService
    {
        public DbTransaction? DerniereTransaction { get; private set; }
        public ResultatPointsRetrait? Resultat { get; set; }
        public int CalculerPoints(decimal totalCommande) => (int)(totalCommande / 1000m);
        public bool PeutUtiliserRemise(int pointsClient) => false;
        public decimal ObtenirRemisePourcent(int pointsClient) => 0;
        public int PointsAvantRemise(int pointsClient) => 0;
        public ResultatOperation UtiliserPoints(int clientId, DbTransaction? transaction = null) => new(true, "");
        public ResultatPointsRetrait AjouterPointsPourRetrait(int clientId, decimal totalCommande, DbTransaction? transaction = null)
        {
            appels.Add($"AjouterPoints({clientId},{totalCommande:0})"); DerniereTransaction = transaction;
            return Resultat ?? new(true, "OK", CalculerPoints(totalCommande), 25);
        }
    }
}
