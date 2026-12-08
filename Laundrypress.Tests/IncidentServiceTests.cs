using System.Data.Common;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

public sealed class IncidentServiceTests
{
    [Theory]
    [InlineData(30, 0, false)]
    [InlineData(30, 1, true)]
    [InlineData(29, 0, false)]
    [InlineData(10, 1, true)]
    public void RegleAbandon_RespecteLesHeuresCompletes(int jours, int minutes, bool attendu)
    {
        var pret = new DateTime(2026, 1, 1, 9, 0, 0);
        Assert.Equal(attendu, RegleAbandon.EstAbandonnee(pret, pret.AddDays(jours).AddMinutes(minutes), jours));
    }

    [Fact]
    public void RegleAbandon_CalculeLesJoursCompletsEtNeComptePasLeFutur()
    {
        var maintenant = new DateTime(2026, 3, 1);
        Assert.Equal(45, RegleAbandon.JoursEcoules(maintenant.AddDays(-45).AddHours(-3), maintenant));
        Assert.Equal(0, RegleAbandon.JoursEcoules(maintenant.AddDays(2), maintenant));
    }

    [Fact]
    public void IncidentVisuel_ExposeDesValeursDistinctesEtIssuesDeLaPalette()
    {
        var visuels = Enum.GetValues<TypeIncident>().Select(IncidentVisuel.PourType).ToArray();
        Assert.All(visuels, v => Assert.False(string.IsNullOrWhiteSpace(v.Libelle + v.CleIcone + v.CleCouleur)));
        Assert.Equal(3, visuels.Select(v => v.Libelle).Distinct().Count());
        Assert.Equal(3, visuels.Select(v => v.CleIcone).Distinct().Count());
        Assert.Equal(3, visuels.Select(v => v.CleCouleur).Distinct().Count());
        Assert.Equal("Ouvert", IncidentVisuel.PourEtat(false).Libelle);
        Assert.Equal("BrosseTexteDangerAccessible", IncidentVisuel.PourEtat(false).CleCouleur);
        Assert.Equal("Résolu", IncidentVisuel.PourEtat(true).Libelle);
        Assert.Equal("BrosseTexteSuccesAccessible", IncidentVisuel.PourEtat(true).CleCouleur);
    }

    [Fact]
    public void TexteHelper_TronqueEtPreserveLesTextesCourts()
    {
        Assert.Equal("court", TexteHelper.Tronquer("court", 8));
        Assert.Equal("ab…", TexteHelper.Tronquer("abcd", 2));
        Assert.Equal(string.Empty, TexteHelper.Tronquer(null, 5));
    }

    [Theory]
    [InlineData("", "Décrivez l'incident (5 caractères au moins)")]
    [InlineData("abcd", "Décrivez l'incident (5 caractères au moins)")]
    [InlineData("501", "500 caractères maximum")]
    public async Task Declarer_RefuseUneDescriptionHorsLimites(string description, string message)
    {
        if (description == "501") description = new string('x', 501);
        var (service, _, _) = CreerService();
        var resultat = await service.DeclarerAsync(10, TypeIncident.Dommage, description);
        Assert.False(resultat.Succes);
        Assert.Equal(message, resultat.Message);
    }

    [Fact]
    public async Task Declarer_AutoriseOperateurSurCommandeRetireEtEnregistreLeDeclarant()
    {
        var (service, depot, commandes) = CreerService(RoleUtilisateur.Operateur);
        commandes.Commande!.Statut = StatutCommande.Retire;
        var resultat = await service.DeclarerAsync(10, TypeIncident.Dommage, "  couture déchirée  ");
        Assert.True(resultat.Succes);
        Assert.Equal("couture déchirée", depot.DernierIncident!.Description);
        Assert.Equal(7, depot.DernierIncident.UtilisateurId);
    }

    [Fact]
    public async Task Declarer_RefuseCommandeInconnueEtAccesRefuse()
    {
        var (service, _, commandes) = CreerService();
        commandes.Commande = null;
        Assert.Equal("Commande introuvable", (await service.DeclarerAsync(10, TypeIncident.Perte, "perte vérifiée")).Message);
        var (interdit, _, _) = CreerService(autorise: false);
        Assert.Equal("Accès refusé", (await interdit.DeclarerAsync(10, TypeIncident.Perte, "perte vérifiée")).Message);
    }

    [Fact]
    public async Task Declarer_ExigeUneSession()
    {
        var (service, _, _) = CreerService(utilisateurConnecte: false);
        Assert.Equal("Vous devez être connecté pour déclarer un incident", (await service.DeclarerAsync(10, TypeIncident.Autre, "incident visible")).Message);
    }

    [Theory]
    [InlineData(RoleUtilisateur.Admin)]
    [InlineData(RoleUtilisateur.Caissier)]
    public async Task Resoudre_AutoriseAdminsEtCaissiers(RoleUtilisateur role)
    {
        var (service, depot, _) = CreerService(role);
        Assert.True((await service.ResoudreAsync(3, "  couture réparée ")).Succes);
        Assert.Equal("couture réparée", depot.ResolutionEnregistree);
        Assert.Equal(7, depot.ResoluPar);
    }

    [Fact]
    public async Task Resoudre_RefuseOperateurEtConflitConcurrent()
    {
        var (service, depot, _) = CreerService(RoleUtilisateur.Operateur);
        Assert.Equal("Seuls un administrateur ou un caissier peuvent résoudre un incident", (await service.ResoudreAsync(3, "réparée")).Message);
        var (caissier, autreDepot, _) = CreerService(RoleUtilisateur.Caissier);
        autreDepot.ResultatResoudre = false;
        Assert.Equal("Cet incident vient d'être résolu par quelqu'un d'autre. Actualisez la liste.", (await caissier.ResoudreAsync(3, "réparée")).Message);
        Assert.Null(depot.ResolutionEnregistree);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public async Task Resoudre_RefuseUneResolutionTropCourte(string texte)
    {
        var (service, _, _) = CreerService();
        Assert.Equal("La résolution doit contenir au moins 3 caractères", (await service.ResoudreAsync(3, texte)).Message);
    }

    [Fact]
    public async Task Resoudre_RefuseIncidentInconnuOuDejaResolu()
    {
        var (service, depot, _) = CreerService();
        depot.Incident = null;
        Assert.Equal("Incident introuvable", (await service.ResoudreAsync(3, "réparée")).Message);
        depot.Incident = new IncidentDetail { Id = 3, Resolu = true };
        Assert.Equal("Cet incident est déjà résolu", (await service.ResoudreAsync(3, "réparée")).Message);
    }

    [Theory]
    [InlineData("pr-20261128-0003", true)]
    [InlineData(" 20261128 0003 ", true)]
    [InlineData("bad", false)]
    public async Task RechercherCommande_NormaliseLesGraphies(string saisie, bool valide)
    {
        var (service, _, _) = CreerService();
        var resultat = await service.RechercherCommandeAsync(saisie);
        Assert.Equal(valide, resultat.Succes);
        if (!valide) Assert.StartsWith("Format de ticket invalide", resultat.Message);
        else Assert.Equal("PR-20261128-0003", resultat.Valeur!.NumeroTicket);
    }

    [Fact]
    public async Task RechercherCommande_TicketAbsentEstUnResultatAttendu()
    {
        var (service, _, commandes) = CreerService();
        commandes.Commande = null;
        Assert.Equal("Ticket introuvable", (await service.RechercherCommandeAsync("PR-20261128-0003")).Message);
    }

    [Fact]
    public async Task ParametresEtCompteurs_TransmettentLesJoursCourants()
    {
        var depot = new FauxIncidents();
        var commandes = new FauxCommandes();
        var p = new ParametresPressing { JoursAbandon = 45 };
        var serviceParam = new ParametresTests(p);
        var service = new IncidentService(depot, commandes, serviceParam, new ContexteTests { UtilisateurCourant = new Utilisateur { Id = 7, Role = RoleUtilisateur.Admin } }, () => true);
        p.JoursAbandon = 52;
        await service.ObtenirAbandonneesAsync();
        Assert.Equal(52, depot.JoursUtilises);
        var comptes = await service.CompterAsync();
        Assert.True(comptes.Succes);
        Assert.Equal((2, 4, 6), comptes.Valeur);
    }

    [Fact]
    public async Task ExceptionDepot_DevientUnEchecPropre()
    {
        var (service, depot, _) = CreerService();
        depot.LancerException = true;
        var resultat = await service.ObtenirTousAsync(false, null);
        Assert.False(resultat.Succes);
        Assert.StartsWith("Base de données injoignable", resultat.Message);
    }

    [Fact]
    public void Schema_ContientTraçabiliteEtVersionTrois()
    {
        using var flux = typeof(Laundrypress.App.App).Assembly.GetManifestResourceStream("schema.sql")!;
        using var lecteur = new StreamReader(flux);
        var schema = lecteur.ReadToEnd();
        Assert.Contains("date_resolution", schema, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("resolu_par", schema, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("utilisateur_id", schema, StringComparison.OrdinalIgnoreCase);
        Assert.Matches("VALUES\\s*\\(\\s*3\\s*,\\s*'Traçabilité des incidents'", schema);
    }

    private static (IncidentService Service, FauxIncidents Depot, FauxCommandes Commandes) CreerService(
        RoleUtilisateur role = RoleUtilisateur.Admin, bool autorise = true,
        IParametresService? parametres = null, bool utilisateurConnecte = true)
    {
        var depot = new FauxIncidents();
        var commandes = new FauxCommandes();
        var contexte = new ContexteTests
        {
            UtilisateurCourant = utilisateurConnecte ? new Utilisateur { Id = 7, Role = role } : null
        };
        return (new IncidentService(depot, commandes, parametres ?? new ParametresTests(), contexte, () => autorise), depot, commandes);
    }

    private sealed class FauxIncidents : IIncidentRepository
    {
        public Incident? DernierIncident { get; private set; }
        public string? ResolutionEnregistree { get; private set; }
        public int? ResoluPar { get; private set; }
        public bool ResultatResoudre { get; set; } = true;
        public bool LancerException { get; set; }
        public int JoursUtilises { get; private set; }
        public IncidentDetail? Incident { get; set; } = new() { Id = 3, Resolu = false };
        private void Verifier() { if (LancerException) throw new InvalidOperationException("erreur dépôt"); }
        public int Declarer(Incident incident, DbTransaction? transaction = null) { Verifier(); DernierIncident = incident; return 12; }
        public List<IncidentDetail> ObtenirTous(bool seulementOuverts, string? texte, int limite = 300) { Verifier(); return []; }
        public IncidentDetail? ObtenirParId(int id) { Verifier(); return Incident; }
        public List<IncidentDetail> ObtenirParCommande(int commandeId) { Verifier(); return []; }
        public bool Resoudre(int id, string resolution, int utilisateurId) { Verifier(); ResolutionEnregistree = resolution; ResoluPar = utilisateurId; return ResultatResoudre; }
        public int CompterOuverts() { Verifier(); return 2; }
        public int CompterResolus() { Verifier(); return 4; }
        public List<CommandeAbandonnee> ObtenirCommandesAbandonnees(int jours) { Verifier(); JoursUtilises = jours; return []; }
        public int CompterAbandonnees(int jours) { Verifier(); JoursUtilises = jours; return 6; }
    }

    private sealed class FauxCommandes : ICommandeRepository
    {
        public Commande? Commande { get; set; } = new() { Id = 10, NumeroTicket = "PR-20261128-0003", Statut = StatutCommande.Retire };
        private readonly CommandeListeItem _ligne = new() { Id = 10, NumeroTicket = "PR-20261128-0003", Statut = StatutCommande.Retire };
        public int Creer(Commande commande, IReadOnlyList<LigneCommande> lignes, int utilisateurId, DbTransaction? transaction = null) => throw new NotImplementedException();
        public Commande? ObtenirParId(int id) => Commande?.Id == id ? Commande : null;
        public Commande? ObtenirParTicket(string numeroTicket) => Commande?.NumeroTicket == numeroTicket ? Commande : null;
        public List<CommandeListeItem> Rechercher(string? texte, StatutCommande? statut, bool enRetardSeulement, int limite = 200) => [_ligne];
        public int CompterRecherche(string? texte, StatutCommande? statut, bool enRetardSeulement) => 1;
        public Dictionary<StatutCommande, int> CompterParStatut() => [];
        public List<LigneCommandeDetail> ObtenirLignes(int commandeId) => [];
        public List<HistoriqueStatutDetail> ObtenirHistorique(int commandeId) => [];
        public bool ChangerStatut(int commandeId, StatutCommande ancienStatut, StatutCommande nouveauStatut, int utilisateurId, string? commentaire, DateTime? dateRetrait, DbTransaction? transaction = null) => false;
        public int ObtenirDernierNumeroTicket(DateTime jour) => 0;
        public List<CommandeListeItem> ObtenirEnRetard() => [];
        public List<CommandeListeItem> ObtenirEnCoursLesPlusAnciennes(int limite=5) => [];
    }

    private sealed class ContexteTests : IContexteUtilisateur { public Utilisateur? UtilisateurCourant { get; set; } }

    private sealed class ParametresTests(ParametresPressing? valeur = null) : IParametresService
    {
        public ParametresPressing Courants { get; } = valeur ?? new();
        public event EventHandler? ParametresChanges;
        public Task<ResultatOperation> RechargerAsync() => Task.FromResult(new ResultatOperation(true, "OK"));
        public Task<ResultatOperation> EnregistrerAsync(ParametresPressing nouveaux) { ParametresChanges?.Invoke(this, EventArgs.Empty); return Task.FromResult(new ResultatOperation(true, "OK")); }
    }
}
