using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

/// <summary>
/// Tests du service ParametresService avec un faux dépôt en mémoire.
/// Aucune dépendance à PostgreSQL ni à WPF.
/// Partage la collection "Session" pour éviter les accès concurrents à Session statique.
/// </summary>
[Collection("EtatStatique")]
public class ParametresServiceTests : IDisposable
{
    public ParametresServiceTests()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
    }

    public void Dispose()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
    }
    // ==================== FAUX DÉPÔT EN MÉMOIRE ====================

    private sealed class FauxParametreRepository : IParametreRepository
    {
        private readonly Dictionary<string, string> _donnees = new(StringComparer.Ordinal);
        private readonly bool _lanceException;

        public FauxParametreRepository(bool lanceException = false) =>
            _lanceException = lanceException;

        public int NombreAppelsDefinirPlusieurs { get; private set; }

        public Dictionary<string, string> ObtenirTous()
        {
            if (_lanceException) throw new InvalidOperationException("Base injoignable");
            return new Dictionary<string, string>(_donnees);
        }

        public string? Obtenir(string cle) =>
            _donnees.GetValueOrDefault(cle);

        public void Definir(string cle, string valeur) =>
            _donnees[cle] = valeur;

        public void DefinirPlusieurs(IDictionary<string, string> paires)
        {
            if (_lanceException) throw new InvalidOperationException("Base injoignable");
            NombreAppelsDefinirPlusieurs++;
            foreach (var (cle, valeur) in paires)
                _donnees[cle] = valeur;
        }

        /// <summary>
        /// Permet de pré-remplir la base fictive pour les tests de lecture.
        /// </summary>
        public void Inserer(string cle, string valeur) =>
            _donnees[cle] = valeur;
    }

    /// <summary>
    /// AuthService minimal avec un utilisateur admin connecté par défaut.
    /// </summary>
    private static AuthService CreerAuthAdmin()
    {
        var depot = new FauxUtilisateurRepository();
        var auth = new AuthService(depot);
        // Simule une session admin ouverte via la propriété statique Session
        Session.Ouvrir(new Utilisateur
        {
            Id = 1,
            Nom = "Admin Test",
            Login = "admin",
            MotDePasseHash = MotDePasseHelper.Hacher("Test1234"),
            Role = RoleUtilisateur.Admin,
            Actif = true
        });
        return auth;
    }

    /// <summary>
    /// AuthService minimal avec un opérateur (pas les droits Paramètres).
    /// </summary>
    private static AuthService CreerAuthOperateur()
    {
        var depot = new FauxUtilisateurRepository();
        var auth = new AuthService(depot);
        Session.Ouvrir(new Utilisateur
        {
            Id = 2,
            Nom = "Opérateur Test",
            Login = "operateur",
            MotDePasseHash = MotDePasseHelper.Hacher("Test1234"),
            Role = RoleUtilisateur.Operateur,
            Actif = true
        });
        return auth;
    }

    // Faux dépôt utilisateur minimal pour construire AuthService
    private sealed class FauxUtilisateurRepository : IUtilisateurRepository
    {
        public Utilisateur? ObtenirParLogin(string login) => null;
        public void MettreAJourMotDePasse(int utilisateurId, string nouveauHash, bool doitChanger) { }
        public int Ajouter(Utilisateur utilisateur) => 1;
    }

    // ==================== RECHARGER ASYNC ====================

    [Fact]
    public async Task RechargerAsync_BaseVide_ValeursParDefaut()
    {
        var depot = new FauxParametreRepository();
        var service = new ParametresService(depot, CreerAuthAdmin());

        var resultat = await service.RechargerAsync();

        Assert.True(resultat.Succes);
        Assert.Equal("Laundrypress", service.Courants.NomPressing);
        Assert.Equal(3, service.Courants.DelaiStandardJours);
        Assert.Equal(1, service.Courants.DelaiUrgenceJours);
        Assert.Equal(30, service.Courants.SupplementUrgencePourcent);
        Assert.Equal(50, service.Courants.SeuilPointsRemise);
        Assert.Equal(10, service.Courants.RemiseFidelitePourcent);
        Assert.Equal(30, service.Courants.JoursAbandon);
    }

    [Fact]
    public async Task RechargerAsync_ValeursStockees_BienLues()
    {
        var depot = new FauxParametreRepository();
        depot.Inserer(ClesParametres.NomPressing, "Mon Pressing");
        depot.Inserer(ClesParametres.DelaiStandardJours, "5");
        depot.Inserer(ClesParametres.DelaiUrgenceJours, "2");
        depot.Inserer(ClesParametres.SupplementUrgencePourcent, "25");
        depot.Inserer(ClesParametres.SeuilPointsRemise, "100");
        depot.Inserer(ClesParametres.RemiseFidelitePourcent, "15");
        depot.Inserer(ClesParametres.JoursAbandon, "60");

        var service = new ParametresService(depot, CreerAuthAdmin());
        await service.RechargerAsync();

        Assert.Equal("Mon Pressing", service.Courants.NomPressing);
        Assert.Equal(5, service.Courants.DelaiStandardJours);
        Assert.Equal(2, service.Courants.DelaiUrgenceJours);
        Assert.Equal(25, service.Courants.SupplementUrgencePourcent);
        Assert.Equal(100, service.Courants.SeuilPointsRemise);
        Assert.Equal(15, service.Courants.RemiseFidelitePourcent);
        Assert.Equal(60, service.Courants.JoursAbandon);
    }

    [Fact]
    public async Task RechargerAsync_ValeurIllisible_DefautPourCetteCle()
    {
        var depot = new FauxParametreRepository();
        depot.Inserer(ClesParametres.DelaiStandardJours, "abc");
        depot.Inserer(ClesParametres.NomPressing, "Mon Pressing");

        var service = new ParametresService(depot, CreerAuthAdmin());
        await service.RechargerAsync();

        // "abc" ne se parse pas : valeur par défaut 3 pour cette clé uniquement
        Assert.Equal(3, service.Courants.DelaiStandardJours);
        // Les autres valeurs lues correctement
        Assert.Equal("Mon Pressing", service.Courants.NomPressing);
    }

    [Fact]
    public async Task RechargerAsync_CultureFrFR_LectureCorrecte()
    {
        var depot = new FauxParametreRepository();
        depot.Inserer(ClesParametres.DelaiStandardJours, "5");

        var service = new ParametresService(depot, CreerAuthAdmin());

        // Simule un thread en culture française
        var culturePrecedente = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("fr-FR");
            await service.RechargerAsync();
            Assert.Equal(5, service.Courants.DelaiStandardJours);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = culturePrecedente;
        }
    }

    [Fact]
    public async Task RechargerAsync_BaseInjoignable_ConserveValeurs()
    {
        var depot = new FauxParametreRepository(lanceException: true);
        var service = new ParametresService(depot, CreerAuthAdmin());

        var resultat = await service.RechargerAsync();

        Assert.False(resultat.Succes);
        // Les valeurs par défaut initiales sont conservées
        Assert.Equal("Laundrypress", service.Courants.NomPressing);
    }

    // ==================== ENREGISTRER ASYNC ====================

    [Fact]
    public async Task EnregistrerAsync_ValeursValides_MisAJour()
    {
        var depot = new FauxParametreRepository();
        var service = new ParametresService(depot, CreerAuthAdmin());

        var nouveaux = new ParametresPressing
        {
            NomPressing = "Nouveau",
            Adresse = "Douala",
            Telephone = "+237 699 000 000",
            Devise = "EUR",
            DelaiStandardJours = 5,
            DelaiUrgenceJours = 2,
            SupplementUrgencePourcent = 20,
            SeuilPointsRemise = 80,
            RemiseFidelitePourcent = 5,
            JoursAbandon = 45
        };

        var resultat = await service.EnregistrerAsync(nouveaux);

        Assert.True(resultat.Succes);
        Assert.Equal("Nouveau", service.Courants.NomPressing);
        Assert.Equal("Douala", service.Courants.Adresse);
        Assert.Equal(5, service.Courants.DelaiStandardJours);
        Assert.Equal(1, depot.NombreAppelsDefinirPlusieurs);
    }

    [Fact]
    public async Task EnregistrerAsync_EvenementDeclenche()
    {
        var depot = new FauxParametreRepository();
        var service = new ParametresService(depot, CreerAuthAdmin());

        var evenementRecu = false;
        service.ParametresChanges += (_, _) => evenementRecu = true;

        await service.EnregistrerAsync(new ParametresPressing());

        Assert.True(evenementRecu);
    }

    [Fact]
    public async Task EnregistrerAsync_ValeursInvalides_RienEcrit()
    {
        var depot = new FauxParametreRepository();
        var service = new ParametresService(depot, CreerAuthAdmin());

        var invalides = new ParametresPressing { NomPressing = "" };
        var resultat = await service.EnregistrerAsync(invalides);

        Assert.False(resultat.Succes);
        Assert.Equal(0, depot.NombreAppelsDefinirPlusieurs);
    }

    [Fact]
    public async Task EnregistrerAsync_ExceptionBase_EchecPropre()
    {
        var depot = new FauxParametreRepository(lanceException: true);
        var service = new ParametresService(depot, CreerAuthAdmin());

        var resultat = await service.EnregistrerAsync(new ParametresPressing());

        Assert.False(resultat.Succes);
        Assert.Contains("Une erreur est survenue", resultat.Message);
    }

    [Fact]
    public async Task EnregistrerAsync_AccesRefuse_NonAdmin()
    {
        var depot = new FauxParametreRepository();
        var service = new ParametresService(depot, CreerAuthOperateur());

        var resultat = await service.EnregistrerAsync(new ParametresPressing());

        Assert.False(resultat.Succes);
        Assert.Equal("Accès refusé", resultat.Message);
        Assert.Equal(0, depot.NombreAppelsDefinirPlusieurs);
    }

    [Fact]
    public async Task RechargerAsync_RecupereChangement()
    {
        var depot = new FauxParametreRepository();
        var service = new ParametresService(depot, CreerAuthAdmin());

        await service.RechargerAsync();
        Assert.Equal("Laundrypress", service.Courants.NomPressing);

        // Simule un changement fait ailleurs (autre instance ou pgAdmin)
        depot.Inserer(ClesParametres.NomPressing, "Modifié ailleurs");
        await service.RechargerAsync();

        Assert.Equal("Modifié ailleurs", service.Courants.NomPressing);
    }
}
