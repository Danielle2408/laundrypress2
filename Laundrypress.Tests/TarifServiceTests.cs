using Laundrypress.App.Data;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de TarifService avec un faux dépôt en mémoire.
/// Aucune dépendance à PostgreSQL, WPF ni appsettings.json.
/// </summary>
public class TarifServiceTests
{
    private sealed class FauxTarifRepository : ITarifRepository
    {
        public List<Service> Services { get; } = [];
        public List<TypeVetement> Types { get; } = [];
        public List<Tarif> Tarifs { get; } = [];

        public Exception? ExceptionSimulee { get; set; }
        public int NombreAppelsDefinirPrixPlusieurs { get; private set; }
        public int NombreAppelsSupprimerPrix { get; private set; }

        private int _prochainServiceId = 1;
        private int _prochainTypeId = 1;
        private int _prochainTarifId = 1;

        public List<Service> ObtenirServices(bool seulementActifs = false)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            return Services
                .Where(s => !seulementActifs || s.Actif)
                .OrderByDescending(s => s.Actif)
                .ThenBy(s => s.Nom, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public int AjouterService(Service service)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            var copie = new Service
            {
                Id = _prochainServiceId++,
                Nom = service.Nom,
                Description = service.Description,
                Actif = service.Actif
            };
            Services.Add(copie);
            return copie.Id;
        }

        public void ModifierService(Service service)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            var existant = Services.First(s => s.Id == service.Id);
            existant.Nom = service.Nom;
            existant.Description = service.Description;
            existant.Actif = service.Actif;
        }

        public List<TypeVetement> ObtenirTypesVetement()
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            return Types.OrderBy(t => t.Nom, StringComparer.OrdinalIgnoreCase).ToList();
        }

        public int AjouterTypeVetement(string nom)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            var type = new TypeVetement { Id = _prochainTypeId++, Nom = nom };
            Types.Add(type);
            return type.Id;
        }

        public void ModifierTypeVetement(TypeVetement typeVetement)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            var existant = Types.First(t => t.Id == typeVetement.Id);
            existant.Nom = typeVetement.Nom;
        }

        public decimal? ObtenirPrix(int serviceId, int typeVetementId)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            return Tarifs.FirstOrDefault(t => t.ServiceId == serviceId && t.TypeVetementId == typeVetementId)?.Prix;
        }

        public List<Tarif> ObtenirTarifs()
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;
            return [.. Tarifs];
        }

        public void DefinirPrix(int serviceId, int typeVetementId, decimal prix)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            var existant = Tarifs.FirstOrDefault(t => t.ServiceId == serviceId && t.TypeVetementId == typeVetementId);
            if (existant is not null)
                existant.Prix = prix;
            else
                Tarifs.Add(new Tarif { Id = _prochainTarifId++, ServiceId = serviceId, TypeVetementId = typeVetementId, Prix = prix });
        }

        public void SupprimerPrix(int serviceId, int typeVetementId)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            NombreAppelsSupprimerPrix++;
            Tarifs.RemoveAll(t => t.ServiceId == serviceId && t.TypeVetementId == typeVetementId);
        }

        public void DefinirPrixPlusieurs(IEnumerable<ModificationPrix> modifications)
        {
            if (ExceptionSimulee is not null) throw ExceptionSimulee;

            NombreAppelsDefinirPrixPlusieurs++;
            foreach (var mod in modifications)
            {
                if (mod.Prix.HasValue)
                    DefinirPrix(mod.ServiceId, mod.TypeVetementId, mod.Prix.Value);
                else
                    SupprimerPrix(mod.ServiceId, mod.TypeVetementId);
            }
        }
    }

    private readonly FauxTarifRepository _depot = new();

    // ==================== AUTORISATIONS ====================

    [Fact]
    public void Ecriture_SansAutorisation_RefuseToutEtLectureResteOuverte()
    {
        _depot.AjouterService(new Service { Nom = "Lavage", Actif = true });
        _depot.AjouterTypeVetement("Chemise");
        _depot.DefinirPrix(1, 1, 500m);

        var serviceSansDroit = new TarifService(_depot, () => false);

        Assert.Equal("Accès refusé", serviceSansDroit.AjouterService("Repassage").Message);
        Assert.False(serviceSansDroit.AjouterService("Repassage").Succes);
        Assert.False(serviceSansDroit.ModifierService(new Service { Id = 1, Nom = "X", Actif = true }).Succes);
        Assert.False(serviceSansDroit.AjouterTypeVetement("Pantalon").Succes);
        Assert.False(serviceSansDroit.ModifierTypeVetement(new TypeVetement { Id = 1, Nom = "X" }).Succes);
        Assert.False(serviceSansDroit.DefinirPrix(1, 1, 600m).Succes);
        Assert.False(serviceSansDroit.EnregistrerGrille([new ModificationPrix(1, 1, 700m)]).Succes);

        // Lecture ouverte au Caissier lors du dépôt
        Assert.Single(serviceSansDroit.ObtenirServices());
        Assert.Single(serviceSansDroit.ObtenirTypesVetement());
        Assert.Single(serviceSansDroit.ObtenirTarifs());
        Assert.Equal(500m, serviceSansDroit.ObtenirPrixPourDepot(1, 1));
        Assert.Single(serviceSansDroit.ServicesProposesPourType(1));
    }

    // ==================== SERVICES ====================

    [Fact]
    public void AjouterService_Valide_AjouteEtNettoieEspaces()
    {
        var service = new TarifService(_depot, () => true);

        var res = service.AjouterService("  Lavage  ", "  Lavage classique  ");

        Assert.True(res.Succes);
        Assert.Single(_depot.Services);
        Assert.Equal("Lavage", _depot.Services[0].Nom);
        Assert.Equal("Lavage classique", _depot.Services[0].Description);
        Assert.True(_depot.Services[0].Actif);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AjouterService_NomVide_Refuse(string nom)
    {
        var service = new TarifService(_depot, () => true);

        var res = service.AjouterService(nom);

        Assert.False(res.Succes);
        Assert.Empty(_depot.Services);
    }

    [Fact]
    public void AjouterService_NomTropLong_Refuse()
    {
        var service = new TarifService(_depot, () => true);

        var res = service.AjouterService(new string('A', 61));

        Assert.False(res.Succes);
        Assert.Empty(_depot.Services);
    }

    [Fact]
    public void AjouterService_DescriptionTropLongue_Refuse()
    {
        var service = new TarifService(_depot, () => true);

        var res = service.AjouterService("Lavage", new string('D', 201));

        Assert.False(res.Succes);
        Assert.Empty(_depot.Services);
    }

    [Fact]
    public void AjouterService_DoublonInsensibleACasseEtEspaces_Refuse()
    {
        var service = new TarifService(_depot, () => true);
        service.AjouterService("Lavage");

        var res = service.AjouterService("  lavage  ");

        Assert.False(res.Succes);
        Assert.Contains("Un service nommé « lavage » existe déjà", res.Message);
        Assert.Single(_depot.Services);
    }

    [Fact]
    public void ModifierService_MemeNomOuCasseDifferente_Permis()
    {
        var service = new TarifService(_depot, () => true);
        var id = _depot.AjouterService(new Service { Nom = "Lavage", Description = "Ancienne", Actif = true });

        var res = service.ModifierService(new Service { Id = id, Nom = "lavage", Description = "Nouvelle", Actif = true });

        Assert.True(res.Succes);
        Assert.Equal("lavage", _depot.Services[0].Nom);
        Assert.Equal("Nouvelle", _depot.Services[0].Description);
    }

    [Fact]
    public void ModifierService_NomDunAutreService_Refuse()
    {
        var service = new TarifService(_depot, () => true);
        _depot.AjouterService(new Service { Nom = "Lavage", Actif = true });
        var id2 = _depot.AjouterService(new Service { Nom = "Repassage", Actif = true });

        var res = service.ModifierService(new Service { Id = id2, Nom = "  LAVAGE ", Actif = true });

        Assert.False(res.Succes);
        Assert.Contains("existe déjà", res.Message);
    }

    [Fact]
    public void ModifierService_DesactiverDernierServiceActif_Refuse()
    {
        var service = new TarifService(_depot, () => true);
        var id = _depot.AjouterService(new Service { Nom = "Lavage", Actif = true });

        var res = service.ModifierService(new Service { Id = id, Nom = "Lavage", Actif = false });

        Assert.False(res.Succes);
        Assert.Equal("Au moins un service doit rester actif", res.Message);
        Assert.True(_depot.Services[0].Actif);
    }

    [Fact]
    public void ModifierService_DesactiverQuandUnAutreActifExiste_Permis()
    {
        var service = new TarifService(_depot, () => true);
        var id1 = _depot.AjouterService(new Service { Nom = "Lavage", Actif = true });
        _depot.AjouterService(new Service { Nom = "Repassage", Actif = true });

        var res = service.ModifierService(new Service { Id = id1, Nom = "Lavage", Actif = false });

        Assert.True(res.Succes);
        Assert.False(_depot.Services.First(s => s.Id == id1).Actif);
    }

    // ==================== TYPES DE VÊTEMENTS ====================

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AjouterTypeVetement_NomVide_Refuse(string nom)
    {
        var service = new TarifService(_depot, () => true);

        Assert.False(service.AjouterTypeVetement(nom).Succes);
        Assert.Empty(_depot.Types);
    }

    [Fact]
    public void AjouterTypeVetement_Nom61Caracteres_Refuse()
    {
        var service = new TarifService(_depot, () => true);

        Assert.False(service.AjouterTypeVetement(new string('T', 61)).Succes);
        Assert.Empty(_depot.Types);
    }

    [Fact]
    public void AjouterTypeVetement_DoublonInsensibleACasse_Refuse()
    {
        var service = new TarifService(_depot, () => true);
        Assert.True(service.AjouterTypeVetement("Chemise").Succes);

        var doublon = service.AjouterTypeVetement("  CHEMISE ");

        Assert.False(doublon.Succes);
        Assert.Contains("Un type de vêtement nommé « CHEMISE » existe déjà", doublon.Message);
    }

    [Fact]
    public void ModifierTypeVetement_ReglesNomEtUnicite()
    {
        var service = new TarifService(_depot, () => true);
        var id1 = _depot.AjouterTypeVetement("Chemise");
        var id2 = _depot.AjouterTypeVetement("Pantalon");

        // Renommer avec son propre nom : permis
        Assert.True(service.ModifierTypeVetement(new TypeVetement { Id = id1, Nom = "chemise" }).Succes);

        // Renommer vers le nom d'un autre : refusé
        var resDoublon = service.ModifierTypeVetement(new TypeVetement { Id = id1, Nom = "PANTALON" });
        Assert.False(resDoublon.Succes);

        // Renommer vers un nom libre : permis
        Assert.True(service.ModifierTypeVetement(new TypeVetement { Id = id2, Nom = "Jean" }).Succes);
        Assert.Equal("Jean", _depot.Types.First(t => t.Id == id2).Nom);
    }

    // ==================== TARIFS ET GRILLE ====================

    [Theory]
    [InlineData(-1)]
    [InlineData(10000001)]
    public void DefinirPrix_HorsLimites_Refuse(decimal prix)
    {
        var service = new TarifService(_depot, () => true);

        var res = service.DefinirPrix(1, 1, prix);

        Assert.False(res.Succes);
        Assert.Empty(_depot.Tarifs);
    }

    [Fact]
    public void DefinirPrix_Null_SupprimeTarif()
    {
        var service = new TarifService(_depot, () => true);
        _depot.DefinirPrix(1, 1, 500m);

        var res = service.DefinirPrix(1, 1, null);

        Assert.True(res.Succes);
        Assert.Equal(1, _depot.NombreAppelsSupprimerPrix);
        Assert.Empty(_depot.Tarifs);
    }

    [Fact]
    public void EnregistrerGrille_ValideEtInvalide()
    {
        var service = new TarifService(_depot, () => true);

        // Une seule modification invalide bloque toute la grille
        var resInvalide = service.EnregistrerGrille([
            new ModificationPrix(1, 1, 500m),
            new ModificationPrix(1, 2, -10m)
        ]);
        Assert.False(resInvalide.Succes);
        Assert.Equal(0, _depot.NombreAppelsDefinirPrixPlusieurs);

        // Grille valide : appelle la transaction du dépôt
        var resValide = service.EnregistrerGrille([
            new ModificationPrix(1, 1, 800m),
            new ModificationPrix(2, 1, null)
        ]);
        Assert.True(resValide.Succes);
        Assert.Equal(1, _depot.NombreAppelsDefinirPrixPlusieurs);
        Assert.Equal(800m, _depot.ObtenirPrix(1, 1));
    }

    [Fact]
    public void Ecriture_ExceptionDepot_EchecPropreSansException()
    {
        _depot.ExceptionSimulee = new InvalidOperationException("Serveur PostgreSQL arrêté");
        var service = new TarifService(_depot, () => true);

        var resService = service.AjouterService("Lavage");
        var resType = service.AjouterTypeVetement("Chemise");
        var resPrix = service.DefinirPrix(1, 1, 500m);
        var resGrille = service.EnregistrerGrille([new ModificationPrix(1, 1, 500m)]);

        Assert.False(resService.Succes);
        Assert.False(resType.Succes);
        Assert.False(resPrix.Succes);
        Assert.False(resGrille.Succes);
        Assert.Contains("Une erreur est survenue", resService.Message);
    }

    // ==================== LECTURE POUR LE DÉPÔT ====================

    [Fact]
    public void ObtenirPrixPourDepot_ExclutInactifsEtAbsents()
    {
        var idActif = _depot.AjouterService(new Service { Nom = "Lavage", Actif = true });
        var idInactif = _depot.AjouterService(new Service { Nom = "Repassage", Actif = false });
        var idChemise = _depot.AjouterTypeVetement("Chemise");
        var idCostume = _depot.AjouterTypeVetement("Costume");
        var idPantalon = _depot.AjouterTypeVetement("Pantalon");

        _depot.DefinirPrix(idActif, idChemise, 500m);
        _depot.DefinirPrix(idActif, idCostume, 700m);
        _depot.DefinirPrix(idInactif, idChemise, 300m);

        var service = new TarifService(_depot, () => false);

        Assert.Equal(500m, service.ObtenirPrixPourDepot(idActif, idChemise));
        Assert.Null(service.ObtenirPrixPourDepot(idInactif, idChemise));
        Assert.Equal(700m, service.ObtenirPrixPourDepot(idActif, idCostume));
        Assert.Null(service.ObtenirPrixPourDepot(idActif, idPantalon));
    }

    [Fact]
    public void ServicesProposesPourType_ExposeSeulementLesServicesActifsAvecUnPrix()
    {
        var idLavage = _depot.AjouterService(new Service { Nom = "Lavage", Actif = true });
        var idSec = _depot.AjouterService(new Service { Nom = "Nettoyage à sec", Actif = true });
        var idInactif = _depot.AjouterService(new Service { Nom = "Teinture", Actif = false });
        var idChemise = _depot.AjouterTypeVetement("Chemise");

        _depot.DefinirPrix(idLavage, idChemise, 500m);
        _depot.DefinirPrix(idInactif, idChemise, 1200m);
        // idSec n'a aucun prix pour Chemise

        var service = new TarifService(_depot, () => false);
        var proposes = service.ServicesProposesPourType(idChemise);

        Assert.Single(proposes);
        Assert.Contains(proposes,s=>s.Id==idLavage);
        Assert.DoesNotContain(proposes, s => s.Id == idSec);
        Assert.DoesNotContain(proposes, s => s.Id == idInactif);
    }
}
