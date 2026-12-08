using System.Data.Common;
using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de FideliteService avec faux dépôt client et faux service de paramètres.
/// Vérifie le calcul des points, le suivi dynamique des seuils et la consommation sécurisée.
/// </summary>
public class FideliteServiceTests
{
    private sealed class FauxParametresService : IParametresService
    {
        public ParametresPressing Courants { get; set; } = new();

        public event EventHandler? ParametresChanges;

        public Task<ResultatOperation> RechargerAsync() =>
            Task.FromResult(new ResultatOperation(true, "OK"));

        public Task<ResultatOperation> EnregistrerAsync(ParametresPressing nouveaux)
        {
            Courants = nouveaux;
            ParametresChanges?.Invoke(this, EventArgs.Empty);
            return Task.FromResult(new ResultatOperation(true, "OK"));
        }
    }

    private sealed class FauxClientRepositoryFidelite : IClientRepository
    {
        public Dictionary<int, int> Soldes { get; } = [];
        public int? DernierRetraitPoints { get; private set; }
        public DbTransaction? DerniereTransactionRecue { get; private set; }
        public Exception? ExceptionSimulee { get; set; }

        public int AjouterPoints(int clientId, int points, DbTransaction? transaction = null)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            DerniereTransactionRecue = transaction;
            Soldes[clientId] = Soldes.GetValueOrDefault(clientId) + points;
            return Soldes[clientId];
        }

        public int? RetirerPoints(int clientId, int points, DbTransaction? transaction = null)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            DernierRetraitPoints = points;
            DerniereTransactionRecue = transaction;

            var actuel = Soldes.GetValueOrDefault(clientId);
            if (actuel < points)
                return null;

            Soldes[clientId] = actuel - points;
            return Soldes[clientId];
        }

        // Méthodes non utilisées par FideliteService
        public List<Client> Rechercher(string? texte, int limite = 200) => [];
        public int CompterClients(string? texte) => 0;
        public Client? ObtenirParId(int id) => null;
        public Client? ObtenirParTelephone(string telephoneNormalise) => null;
        public int Ajouter(Client client) => 1;
        public void Modifier(Client client) { }
        public void Supprimer(int id) { }
        public int CompterCommandes(int clientId) => 0;
        public List<Commande> ObtenirHistorique(int clientId, int limite = 100) => [];
    }

    private readonly FauxClientRepositoryFidelite _depot = new();
    private readonly FauxParametresService _parametres = new();

    private FideliteService CreerService() => new(_depot, _parametres);

    [Theory]
    [InlineData(0, 0)]
    [InlineData(999, 0)]
    [InlineData(1000, 1)]
    [InlineData(5500, 5)]
    [InlineData(12999, 12)]
    [InlineData(-100, 0)]
    public void CalculerPoints_DivisionEntiereVersLeBas(decimal total, int pointsAttendus)
    {
        var service = CreerService();

        Assert.Equal(pointsAttendus, service.CalculerPoints(total));
    }

    [Fact]
    public void PeutUtiliserRemise_RespecteSeuilParDefautEtSeuilModifie()
    {
        var service = CreerService();

        // Seuil par défaut : 50
        Assert.False(service.PeutUtiliserRemise(49));
        Assert.True(service.PeutUtiliserRemise(50));

        // Paramètre modifié dynamiquement à 20
        _parametres.Courants.SeuilPointsRemise = 20;
        Assert.False(service.PeutUtiliserRemise(19));
        Assert.True(service.PeutUtiliserRemise(20));
    }

    [Fact]
    public void ObtenirRemisePourcent_SuitSeuilEtPourcentageParametres()
    {
        var service = CreerService();

        Assert.Equal(0m, service.ObtenirRemisePourcent(49));
        Assert.Equal(10m, service.ObtenirRemisePourcent(50));

        // Changement dynamique de pourcentage dans les paramètres
        _parametres.Courants.RemiseFidelitePourcent = 15;
        Assert.Equal(0m, service.ObtenirRemisePourcent(49));
        Assert.Equal(15m, service.ObtenirRemisePourcent(50));
    }

    [Fact]
    public void PointsAvantRemise_CalculePointsManquantsJusquAuSeuil()
    {
        var service = CreerService();

        Assert.Equal(50, service.PointsAvantRemise(0));
        Assert.Equal(18, service.PointsAvantRemise(32));
        Assert.Equal(1, service.PointsAvantRemise(49));
        Assert.Equal(0, service.PointsAvantRemise(50));
        Assert.Equal(0, service.PointsAvantRemise(75));

        _parametres.Courants.SeuilPointsRemise = 20;
        Assert.Equal(5, service.PointsAvantRemise(15));
    }

    [Fact]
    public void UtiliserPoints_SoldeSuffisant_RetireSeuilPoints()
    {
        _depot.Soldes[1] = 65;
        var service = CreerService();

        var resultat = service.UtiliserPoints(1);

        Assert.True(resultat.Succes);
        Assert.Equal(50, _depot.DernierRetraitPoints);
        Assert.Equal(15, _depot.Soldes[1]);
    }

    [Fact]
    public void UtiliserPoints_SoldeInsuffisant_EchoueSansRetirerDePoints()
    {
        _depot.Soldes[1] = 49;
        var service = CreerService();

        var resultat = service.UtiliserPoints(1);

        Assert.False(resultat.Succes);
        Assert.Equal(49, _depot.Soldes[1]);
    }

    [Fact]
    public void AjouterPointsPourRetrait_5500Fcfa_Credite5Points()
    {
        _depot.Soldes[1] = 10;
        var service = CreerService();

        var resultat = service.AjouterPointsPourRetrait(1, 5500m);

        Assert.True(resultat.Succes);
        Assert.Equal(5, resultat.PointsGagnes);
        Assert.Equal(15, resultat.NouveauSoldePoints);
        Assert.Equal(15, _depot.Soldes[1]);
    }

    [Fact]
    public void MethodesDepot_ExceptionBase_RetourneEchecSansPlanter()
    {
        _depot.ExceptionSimulee = new InvalidOperationException("Base indisponible");
        var service = CreerService();

        var r1 = service.UtiliserPoints(1);
        var r2 = service.AjouterPointsPourRetrait(1, 5000m);

        Assert.False(r1.Succes);
        Assert.Contains("Base de données injoignable", r1.Message);
        Assert.False(r2.Succes);
        Assert.Contains("Base de données injoignable", r2.Message);
    }
}
