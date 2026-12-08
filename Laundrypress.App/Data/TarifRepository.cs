using Dapper;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

/// <summary>
/// Accès Dapper aux tables service, type_vetement et tarif.
/// Rappel règle 4.2 : le prix unitaire est COPIÉ dans la ligne de commande au moment du dépôt ;
/// modifier ou supprimer un tarif ne doit jamais toucher aux anciennes commandes.
/// Aucune suppression de service ni de type de vêtement n'est offerte afin de préserver
/// l'intégrité des historiques de commandes : on désactive un service.
/// </summary>
public class TarifRepository : ITarifRepository
{
    private readonly DbConnectionFactory _fabrique;

    public TarifRepository(DbConnectionFactory fabrique)
    {
        _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));
    }

    // ==================== SERVICES ====================

    public List<Service> ObtenirServices(bool seulementActifs = false)
    {
        // Actifs d'abord (true > false en SQL), puis par ordre alphabétique insensible à la casse
        const string sql = @"
            SELECT id, nom, description, actif
            FROM service
            WHERE (@seulementActifs = false OR actif = true)
            ORDER BY actif DESC, LOWER(nom), id;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<Service>(sql, new { seulementActifs }).AsList();
    }

    public int AjouterService(Service service)
    {
        ArgumentNullException.ThrowIfNull(service);

        const string sql = @"
            INSERT INTO service (nom, description, actif)
            VALUES (@Nom, @Description, @Actif)
            RETURNING id;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>(sql, new
        {
            service.Nom,
            service.Description,
            service.Actif
        });
    }

    public void ModifierService(Service service)
    {
        ArgumentNullException.ThrowIfNull(service);

        const string sql = @"
            UPDATE service
            SET nom = @Nom,
                description = @Description,
                actif = @Actif
            WHERE id = @Id;";

        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new
        {
            service.Id,
            service.Nom,
            service.Description,
            service.Actif
        });
    }

    // ==================== TYPES DE VÊTEMENTS ====================

    public List<TypeVetement> ObtenirTypesVetement()
    {
        const string sql = @"
            SELECT id, nom
            FROM type_vetement
            ORDER BY LOWER(nom), id;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<TypeVetement>(sql).AsList();
    }

    public int AjouterTypeVetement(string nom)
    {
        const string sql = @"
            INSERT INTO type_vetement (nom)
            VALUES (@nom)
            RETURNING id;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>(sql, new { nom });
    }

    public void ModifierTypeVetement(TypeVetement typeVetement)
    {
        ArgumentNullException.ThrowIfNull(typeVetement);

        const string sql = @"
            UPDATE type_vetement
            SET nom = @Nom
            WHERE id = @Id;";

        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new { typeVetement.Id, typeVetement.Nom });
    }

    // ==================== TARIFS ====================

    public decimal? ObtenirPrix(int serviceId, int typeVetementId)
    {
        const string sql = @"
            SELECT prix
            FROM tarif
            WHERE service_id = @serviceId
              AND type_vetement_id = @typeVetementId
            LIMIT 1;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<decimal?>(sql, new { serviceId, typeVetementId });
    }

    public List<Tarif> ObtenirTarifs()
    {
        const string sql = @"
            SELECT id, service_id, type_vetement_id, prix
            FROM tarif
            ORDER BY service_id, type_vetement_id;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<Tarif>(sql).AsList();
    }

    public void DefinirPrix(int serviceId, int typeVetementId, decimal prix)
    {
        if (prix < 0)
            throw new ArgumentOutOfRangeException(nameof(prix), "Le prix doit être positif ou nul.");

        const string sql = @"
            INSERT INTO tarif (service_id, type_vetement_id, prix)
            VALUES (@serviceId, @typeVetementId, @prix)
            ON CONFLICT (service_id, type_vetement_id)
            DO UPDATE SET prix = EXCLUDED.prix;";

        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new { serviceId, typeVetementId, prix });
    }

    public void SupprimerPrix(int serviceId, int typeVetementId)
    {
        const string sql = @"
            DELETE FROM tarif
            WHERE service_id = @serviceId
              AND type_vetement_id = @typeVetementId;";

        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new { serviceId, typeVetementId });
    }

    public void DefinirPrixPlusieurs(IEnumerable<ModificationPrix> modifications)
    {
        ArgumentNullException.ThrowIfNull(modifications);

        var liste = modifications.ToList();
        if (liste.Count == 0)
            return;

        foreach (var modif in liste)
        {
            if (modif.Prix.HasValue && modif.Prix.Value < 0)
                throw new ArgumentOutOfRangeException(nameof(modifications), "Tous les prix doivent être positifs ou nuls.");
        }

        const string sqlUpsert = @"
            INSERT INTO tarif (service_id, type_vetement_id, prix)
            VALUES (@ServiceId, @TypeVetementId, @Prix)
            ON CONFLICT (service_id, type_vetement_id)
            DO UPDATE SET prix = EXCLUDED.prix;";

        const string sqlSupprimer = @"
            DELETE FROM tarif
            WHERE service_id = @ServiceId
              AND type_vetement_id = @TypeVetementId;";

        using var connexion = _fabrique.CreerOuverte();


        // Toutes les écritures et suppressions s'exécutent dans UNE seule transaction :
        // soit toute la grille est enregistrée, soit rien n'est modifié en cas d'erreur.
        using var transaction = connexion.BeginTransaction();
        foreach (var modif in liste)
        {
            if (modif.Prix.HasValue)
                connexion.Execute(sqlUpsert, new { modif.ServiceId, modif.TypeVetementId, Prix = modif.Prix.Value }, transaction);
            else
                connexion.Execute(sqlSupprimer, new { modif.ServiceId, modif.TypeVetementId }, transaction);
        }

        transaction.Commit();
    }
}
