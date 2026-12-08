using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

/// <summary>
/// Contrat d'accès aux services, types de vêtements et tarifs en base de données.
/// Interface injectable permettant les tests unitaires sans PostgreSQL.
/// </summary>
public interface ITarifRepository
{
    List<Service> ObtenirServices(bool seulementActifs = false);
    int AjouterService(Service service);
    void ModifierService(Service service);

    List<TypeVetement> ObtenirTypesVetement();
    int AjouterTypeVetement(string nom);
    void ModifierTypeVetement(TypeVetement typeVetement);

    decimal? ObtenirPrix(int serviceId, int typeVetementId);
    List<Tarif> ObtenirTarifs();
    void DefinirPrix(int serviceId, int typeVetementId, decimal prix);
    void SupprimerPrix(int serviceId, int typeVetementId);
    void DefinirPrixPlusieurs(IEnumerable<ModificationPrix> modifications);
}
