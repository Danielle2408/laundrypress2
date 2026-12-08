using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Services;

/// <summary>
/// Règles métier pour le catalogue des services, les types de vêtements et la grille des tarifs.
/// Les opérations de modification contrôlent l'autorisation (Admin uniquement),
/// tandis que la lecture reste ouverte aux rôles autorisés au dépôt (Caissier).
/// </summary>
public class TarifService : ITarifLecture
{
    private const string MessageAccesRefuse = "Accès refusé";
    private const string MessageBaseInjoignable = "Une erreur est survenue lors de l’accès aux données. Consultez le journal pour le détail.";

    private readonly ITarifRepository _depot;
    private readonly Func<bool> _aAutorisation;

    public TarifService(ITarifRepository depot, Func<bool> aAutorisation)
    {
        _depot = depot ?? throw new ArgumentNullException(nameof(depot));
        _aAutorisation = aAutorisation ?? throw new ArgumentNullException(nameof(aAutorisation));
    }

    // ==================== SERVICES (ÉCRITURE) ====================

    public ResultatOperation AjouterService(string nom, string? description = null)
    {
        if (!_aAutorisation())
            return new ResultatOperation(false, MessageAccesRefuse);

        var erreurSaisie = ValiderChampsService(nom, description, out var nomPropre, out var descPropre);
        if (erreurSaisie is not null)
            return new ResultatOperation(false, erreurSaisie);

        try
        {
            var existants = _depot.ObtenirServices(seulementActifs: false);
            if (NomExisteDeja(existants.Select(s => (s.Id, s.Nom)), nomPropre, idExclu: null))
                return new ResultatOperation(false, $"Un service nommé « {nomPropre} » existe déjà");

            _depot.AjouterService(new Service
            {
                Nom = nomPropre,
                Description = descPropre,
                Actif = true
            });

            return new ResultatOperation(true, "Service ajouté");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'ajouter le service", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    public ResultatOperation ModifierService(Service service)
    {
        ArgumentNullException.ThrowIfNull(service);

        if (!_aAutorisation())
            return new ResultatOperation(false, MessageAccesRefuse);

        var erreurSaisie = ValiderChampsService(service.Nom, service.Description, out var nomPropre, out var descPropre);
        if (erreurSaisie is not null)
            return new ResultatOperation(false, erreurSaisie);

        try
        {
            var existants = _depot.ObtenirServices(seulementActifs: false);

            // Renommer avec son propre nom (y compris changement de casse) reste autorisé
            if (NomExisteDeja(existants.Select(s => (s.Id, s.Nom)), nomPropre, idExclu: service.Id))
                return new ResultatOperation(false, $"Un service nommé « {nomPropre} » existe déjà");

            // Interdit de désactiver le dernier service actif afin que le pressing garde une offre active
            if (!service.Actif && !existants.Any(s => s.Id != service.Id && s.Actif))
                return new ResultatOperation(false, "Au moins un service doit rester actif");

            _depot.ModifierService(new Service
            {
                Id = service.Id,
                Nom = nomPropre,
                Description = descPropre,
                Actif = service.Actif
            });

            return new ResultatOperation(true, "Service modifié");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de modifier le service", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    // ==================== TYPES DE VÊTEMENTS (ÉCRITURE) ====================

    public ResultatOperation AjouterTypeVetement(string nom)
    {
        if (!_aAutorisation())
            return new ResultatOperation(false, MessageAccesRefuse);

        var nomPropre = nom?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(nomPropre))
            return new ResultatOperation(false, "Le nom du type de vêtement est obligatoire.");
        if (nomPropre.Length > 60)
            return new ResultatOperation(false, "Le nom du type de vêtement ne peut pas dépasser 60 caractères.");

        try
        {
            var existants = _depot.ObtenirTypesVetement();
            if (NomExisteDeja(existants.Select(t => (t.Id, t.Nom)), nomPropre, idExclu: null))
                return new ResultatOperation(false, $"Un type de vêtement nommé « {nomPropre} » existe déjà");

            _depot.AjouterTypeVetement(nomPropre);
            return new ResultatOperation(true, "Type de vêtement ajouté");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'ajouter le type de vêtement", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    public ResultatOperation ModifierTypeVetement(TypeVetement typeVetement)
    {
        ArgumentNullException.ThrowIfNull(typeVetement);

        if (!_aAutorisation())
            return new ResultatOperation(false, MessageAccesRefuse);

        var nomPropre = typeVetement.Nom?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(nomPropre))
            return new ResultatOperation(false, "Le nom du type de vêtement est obligatoire.");
        if (nomPropre.Length > 60)
            return new ResultatOperation(false, "Le nom du type de vêtement ne peut pas dépasser 60 caractères.");

        try
        {
            var existants = _depot.ObtenirTypesVetement();
            if (NomExisteDeja(existants.Select(t => (t.Id, t.Nom)), nomPropre, idExclu: typeVetement.Id))
                return new ResultatOperation(false, $"Un type de vêtement nommé « {nomPropre} » existe déjà");

            _depot.ModifierTypeVetement(new TypeVetement
            {
                Id = typeVetement.Id,
                Nom = nomPropre
            });
            return new ResultatOperation(true, "Type de vêtement modifié");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de modifier le type de vêtement", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    // ==================== TARIFS (ÉCRITURE) ====================

    public ResultatOperation DefinirPrix(int serviceId, int typeId, decimal? prix)
    {
        if (!_aAutorisation())
            return new ResultatOperation(false, MessageAccesRefuse);

        if (prix.HasValue && (prix.Value < 0 || prix.Value > MonnaieHelper.MontantMaximum))
            return new ResultatOperation(false, $"Le prix doit être compris entre 0 et {MonnaieHelper.FormaterNombre(MonnaieHelper.MontantMaximum)}.");

        try
        {
            if (prix.HasValue)
                _depot.DefinirPrix(serviceId, typeId, prix.Value);
            else
                _depot.SupprimerPrix(serviceId, typeId);

            return new ResultatOperation(true, "Tarif enregistré");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'enregistrer le tarif", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    public ResultatOperation EnregistrerGrille(IEnumerable<ModificationPrix> modifications)
    {
        ArgumentNullException.ThrowIfNull(modifications);

        if (!_aAutorisation())
            return new ResultatOperation(false, MessageAccesRefuse);

        var liste = modifications.ToList();
        foreach (var modif in liste)
        {
            if (modif.Prix.HasValue && (modif.Prix.Value < 0 || modif.Prix.Value > MonnaieHelper.MontantMaximum))
                return new ResultatOperation(false, $"Le prix doit être compris entre 0 et {MonnaieHelper.FormaterNombre(MonnaieHelper.MontantMaximum)}.");
        }

        try
        {
            _depot.DefinirPrixPlusieurs(liste);
            return new ResultatOperation(true, "Tarifs enregistrés");
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible d'enregistrer la grille tarifaire", ex);
            return new ResultatOperation(false, MessageBaseInjoignable);
        }
    }

    // ==================== LECTURE (SANS CONTRÔLE ADMIN, POUR LE DÉPÔT) ====================

    public List<Service> ObtenirServices(bool seulementActifs = false) =>
        _depot.ObtenirServices(seulementActifs);

    public List<TypeVetement> ObtenirTypesVetement() =>
        _depot.ObtenirTypesVetement();

    public List<Tarif> ObtenirTarifs() =>
        _depot.ObtenirTarifs();

    /// <summary>
    /// Renvoie le prix unitaire applicable lors d'un dépôt, ou null si le service
    /// est désactivé OU si aucun prix n'existe pour ce couple service / vêtement
    /// (le Dépôt affichera alors « Ce service n'est pas proposé pour ce vêtement »).
    /// </summary>
    public decimal? ObtenirPrixPourDepot(int serviceId, int typeVetementId)
    {
        var service = _depot.ObtenirServices(seulementActifs: true)
            .FirstOrDefault(s => s.Id == serviceId && s.Actif);

        if (service is null)
            return null;

        return _depot.ObtenirPrix(serviceId, typeVetementId);
    }

    /// <summary>
    /// Renvoie les services ACTIFS disposant d'un tarif défini pour ce type de vêtement.
    /// </summary>
    public IReadOnlyList<Service> ServicesProposesPourType(int typeVetementId)
    {
        var servicesActifs = _depot.ObtenirServices(seulementActifs: true)
            .Where(s => s.Actif);

        var servicesAvecPrix = _depot.ObtenirTarifs()
            .Where(t => t.TypeVetementId == typeVetementId)
            .Select(t => t.ServiceId)
            .ToHashSet();

        return servicesActifs
            .Where(s => servicesAvecPrix.Contains(s.Id))
            .ToList();
    }

    // ==================== HELPERS PRIVÉS ====================

    private static string? ValiderChampsService(string? nom, string? description, out string nomPropre, out string? descPropre)
    {
        nomPropre = nom?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(nomPropre))
        {
            descPropre = null;
            return "Le nom du service est obligatoire.";
        }

        if (nomPropre.Length > 60)
        {
            descPropre = null;
            return "Le nom du service ne peut pas dépasser 60 caractères.";
        }

        descPropre = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (descPropre is not null && descPropre.Length > 200)
            return "La description ne peut pas dépasser 200 caractères.";

        return null;
    }

    private static bool NomExisteDeja(IEnumerable<(int Id, string Nom)> existants, string nomPropre, int? idExclu)
    {
        return existants.Any(e =>
            (!idExclu.HasValue || e.Id != idExclu.Value) &&
            string.Equals(e.Nom.Trim(), nomPropre, StringComparison.OrdinalIgnoreCase));
    }
}
