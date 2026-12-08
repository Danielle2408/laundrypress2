using System.Data.Common;
using Dapper;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

/// <summary>
/// Accès Dapper aux tables client et commande (historique & fidélité).
/// Toutes les requêtes sont paramétrées et les jokers LIKE sont échappés
/// pour éviter qu'une saisie contenant %, _ ou \ ne fausse la recherche.
/// </summary>
public class ClientRepository : IClientRepository
{
    private readonly DbConnectionFactory _fabrique;

    public ClientRepository(DbConnectionFactory fabrique)
    {
        _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));
    }

    /// <summary>
    /// Échappe les caractères spéciaux \, % et _ avant insertion dans un motif SQL LIKE / ILIKE.
    /// Délègue au helper partagé pour éviter toute duplication entre les dépôts.
    /// </summary>
    public static string EchapperPourLike(string? texte) => SqlLikeHelper.Echapper(texte);

    public List<Client> Rechercher(string? texte, int limite = 200)
    {
        var limiteValide = Math.Max(1, limite);
        var critere = ConstruireParametresRecherche(texte);

        if (critere is null)
        {
            const string sqlTous = @"
                SELECT id, nom, telephone, email, adresse, points_fidelite, accepte_whatsapp, cree_le
                FROM client
                ORDER BY LOWER(nom), id
                LIMIT @limite;";

            using var connexion = _fabrique.CreerOuverte();
            return connexion.Query<Client>(sqlTous, new { limite = limiteValide }).AsList();
        }

        const string sqlFiltre = @"
            SELECT id, nom, telephone, email, adresse, points_fidelite, accepte_whatsapp, cree_le
            FROM client
            WHERE nom ILIKE @motifNom ESCAPE '\'
               OR (@avecChiffres AND telephone LIKE @motifTelephone ESCAPE '\')
               OR (CAST(@telNormalise AS text) IS NOT NULL AND telephone = CAST(@telNormalise AS text))
            ORDER BY LOWER(nom), id
            LIMIT @limite;";

        using var connexionFiltree = _fabrique.CreerOuverte();
        return connexionFiltree.Query<Client>(sqlFiltre, new
        {
            critere.Value.MotifNom,
            critere.Value.AvecChiffres,
            critere.Value.MotifTelephone,
            critere.Value.TelNormalise,
            limite = limiteValide
        }).AsList();
    }

    public int CompterClients(string? texte)
    {
        var critere = ConstruireParametresRecherche(texte);
        if (critere is null)
        {
            const string sqlTous = "SELECT COUNT(*) FROM client;";
            using var connexion = _fabrique.CreerOuverte();
            return connexion.ExecuteScalar<int>(sqlTous);
        }

        const string sqlFiltre = @"
            SELECT COUNT(*)
            FROM client
            WHERE nom ILIKE @motifNom ESCAPE '\'
               OR (@avecChiffres AND telephone LIKE @motifTelephone ESCAPE '\')
               OR (CAST(@telNormalise AS text) IS NOT NULL AND telephone = CAST(@telNormalise AS text));";

        using var connexionFiltree = _fabrique.CreerOuverte();
        return connexionFiltree.ExecuteScalar<int>(sqlFiltre, new
        {
            critere.Value.MotifNom,
            critere.Value.AvecChiffres,
            critere.Value.MotifTelephone,
            critere.Value.TelNormalise
        });
    }

    public Client? ObtenirParId(int id)
    {
        const string sql = @"
            SELECT id, nom, telephone, email, adresse, points_fidelite, accepte_whatsapp, cree_le
            FROM client
            WHERE id = @id
            LIMIT 1;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<Client>(sql, new { id });
    }

    public Client? ObtenirParTelephone(string telephoneNormalise)
    {
        if (string.IsNullOrWhiteSpace(telephoneNormalise))
            return null;

        const string sql = @"
            SELECT id, nom, telephone, email, adresse, points_fidelite, accepte_whatsapp, cree_le
            FROM client
            WHERE telephone = @telephone
            LIMIT 1;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<Client>(sql, new { telephone = telephoneNormalise.Trim() });
    }

    public int Ajouter(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);

        const string sql = @"
            INSERT INTO client (nom, telephone, email, adresse, points_fidelite, accepte_whatsapp)
            VALUES (@Nom, @Telephone, @Email, @Adresse, @PointsFidelite, @AccepteWhatsApp)
            RETURNING id;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>(sql, new
        {
            client.Nom,
            client.Telephone,
            client.Email,
            client.Adresse,
            client.PointsFidelite,
            client.AccepteWhatsApp
        });
    }

    public void Modifier(Client client)
    {
        ArgumentNullException.ThrowIfNull(client);

        // On ne réécrit volontairement PAS points_fidelite lors d'une modification de fiche :
        // les points peuvent évoluer en parallèle sur un autre poste (dépôt / retrait atomique).
        const string sql = @"
            UPDATE client
            SET nom = @Nom,
                telephone = @Telephone,
                email = @Email,
                adresse = @Adresse
                , accepte_whatsapp = @AccepteWhatsApp
            WHERE id = @Id;";

        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new
        {
            client.Id,
            client.Nom,
            client.Telephone,
            client.Email,
            client.Adresse,
            client.AccepteWhatsApp
        });
    }

    public void DefinirConsentementWhatsApp(int clientId, bool accepte)
    {
        const string sql = "UPDATE client SET accepte_whatsapp = CAST(@accepte AS boolean) WHERE id = CAST(@clientId AS integer);";
        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new { clientId, accepte });
    }

    public void Supprimer(int id)
    {
        const string sql = "DELETE FROM client WHERE id = @id;";

        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new { id });
    }

    public int CompterCommandes(int clientId)
    {
        const string sql = "SELECT COUNT(*) FROM commande WHERE client_id = @clientId;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>(sql, new { clientId });
    }

    public List<Commande> ObtenirHistorique(int clientId, int limite = 100)
    {
        var limiteValide = Math.Max(1, limite);

        const string sql = @"
            SELECT numero_ticket,
                   date_depot,
                   date_prevue,
                   statut,
                   montant_total
            FROM commande
            WHERE client_id = @clientId
            ORDER BY date_depot DESC, id DESC
            LIMIT @limite;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<Commande>(sql, new { clientId, limite = limiteValide }).AsList();
    }

    public int AjouterPoints(int clientId, int points, DbTransaction? transaction = null)
    {
        if (points < 0)
            throw new ArgumentOutOfRangeException(nameof(points), "Le nombre de points à ajouter doit être positif ou nul.");

        // Mise à jour atomique pour éviter toute perte de points en cas d'accès simultané depuis deux PC
        const string sql = @"
            UPDATE client
            SET points_fidelite = points_fidelite + @points
            WHERE id = @clientId
            RETURNING points_fidelite;";

        if (transaction is not null)
        {
            var connexionTx = transaction.Connection
                ?? throw new InvalidOperationException("La transaction fournie n'est associée à aucune connexion.");

            var soldeTx = connexionTx.QuerySingleOrDefault<int?>(sql, new { clientId, points }, transaction);
            return soldeTx ?? throw new InvalidOperationException($"Client introuvable (id {clientId}).");
        }

        using var connexion = _fabrique.CreerOuverte();
        var solde = connexion.QuerySingleOrDefault<int?>(sql, new { clientId, points });
        return solde ?? throw new InvalidOperationException($"Client introuvable (id {clientId}).");
    }

    public int? RetirerPoints(int clientId, int points, DbTransaction? transaction = null)
    {
        if (points < 0)
            throw new ArgumentOutOfRangeException(nameof(points), "Le nombre de points à retirer doit être positif ou nul.");

        // Contrôle atomique WHERE points_fidelite >= @points pour empêcher un solde négatif
        // si deux caisses tentent de consommer la même remise fidélité au même instant.
        const string sql = @"
            UPDATE client
            SET points_fidelite = points_fidelite - @points
            WHERE id = @clientId
              AND points_fidelite >= @points
            RETURNING points_fidelite;";

        if (transaction is not null)
        {
            var connexionTx = transaction.Connection
                ?? throw new InvalidOperationException("La transaction fournie n'est associée à aucune connexion.");

            return connexionTx.QuerySingleOrDefault<int?>(sql, new { clientId, points }, transaction);
        }

        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<int?>(sql, new { clientId, points });
    }

    private readonly record struct CritereRecherche(
        string MotifNom,
        bool AvecChiffres,
        string MotifTelephone,
        string? TelNormalise);

    private static CritereRecherche? ConstruireParametresRecherche(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return null;

        var propre = texte.Trim();
        var echappe = EchapperPourLike(propre);
        var motifNom = $"%{echappe}%";

        // N'active le filtre téléphonique que si l'utilisateur a saisi au moins un chiffre :
        // sinon LIKE '%%' renverrait tous les clients pour une recherche uniquement textuelle.
        var chiffres = TelephoneHelper.ExtraireChiffres(propre);
        var avecChiffres = chiffres.Length > 0;
        var motifTelephone = avecChiffres ? $"%{EchapperPourLike(chiffres)}%" : string.Empty;

        // Si la saisie est déjà un numéro complet valide (ex. "00237677..."), on compare aussi l'exact normalisé
        var norm = TelephoneHelper.Normaliser(propre);
        var telNormalise = norm.Valide ? norm.Valeur : null;

        return new CritereRecherche(motifNom, avecChiffres, motifTelephone, telNormalise);
    }
}
