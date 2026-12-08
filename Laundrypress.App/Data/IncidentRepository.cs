using System.Data.Common;
using Dapper;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

/// <summary>Requêtes paramétrées d'accès aux incidents et commandes abandonnées.</summary>
public sealed class IncidentRepository : IIncidentRepository
{
    private const string SelectDetail = @"
        SELECT i.id, i.commande_id, i.type, i.description, i.date_incident, i.resolu,
               i.resolution, i.utilisateur_id, i.date_resolution, i.resolu_par,
               c.numero_ticket, cl.nom AS client_nom, cl.telephone AS client_telephone,
               c.statut AS statut_commande, declarant.nom AS declare_par, resolvant.nom AS resolu_par_nom
        FROM incident i
        INNER JOIN commande c ON c.id = i.commande_id
        INNER JOIN client cl ON cl.id = c.client_id
        LEFT JOIN utilisateur declarant ON declarant.id = i.utilisateur_id
        LEFT JOIN utilisateur resolvant ON resolvant.id = i.resolu_par";

    private readonly DbConnectionFactory _fabrique;

    public IncidentRepository(DbConnectionFactory fabrique) => _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));

    public int Declarer(Incident incident, DbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(incident);
        const string sql = @"
            INSERT INTO incident (commande_id, type, description, date_incident, resolu, resolution, utilisateur_id)
            VALUES (@CommandeId, @Type, @Description, now(), false, NULL, @UtilisateurId)
            RETURNING id;";
        return AvecConnexion(transaction, (connexion, tx) => connexion.ExecuteScalar<int>(sql, new
        {
            incident.CommandeId,
            Type = incident.Type.ToString(),
            incident.Description,
            incident.UtilisateurId
        }, tx));
    }

    public List<IncidentDetail> ObtenirTous(bool seulementOuverts, string? texte, int limite = 300)
    {
        var parametres = new DynamicParameters();
        parametres.Add("ouvert", seulementOuverts);
        parametres.Add("motif", string.IsNullOrWhiteSpace(texte) ? null : $"%{SqlLikeHelper.Echapper(texte.Trim())}%");
        parametres.Add("limite", Math.Clamp(limite, 1, 1000));
        var sql = SelectDetail + @"
            WHERE (NOT CAST(@ouvert AS boolean) OR NOT i.resolu)
              AND (CAST(@motif AS text) IS NULL OR c.numero_ticket ILIKE CAST(@motif AS text) ESCAPE '\'
                   OR cl.nom ILIKE CAST(@motif AS text) ESCAPE '\' OR i.description ILIKE CAST(@motif AS text) ESCAPE '\')
            ORDER BY i.resolu ASC, i.date_incident DESC, i.id DESC
            LIMIT @limite;";
        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<IncidentDetail>(sql, parametres).AsList();
    }

    public IncidentDetail? ObtenirParId(int id)
    {
        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<IncidentDetail>(SelectDetail + " WHERE i.id = @id LIMIT 1;", new { id });
    }

    public List<IncidentDetail> ObtenirParCommande(int commandeId)
    {
        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<IncidentDetail>(SelectDetail + " WHERE i.commande_id = @commandeId ORDER BY i.date_incident DESC;", new { commandeId }).AsList();
    }

    public bool Resoudre(int id, string resolution, int utilisateurId)
    {
        const string sql = @"
            UPDATE incident SET resolu = true, resolution = @resolution,
                date_resolution = now(), resolu_par = @utilisateurId
            WHERE id = @id AND resolu = false;";
        using var connexion = _fabrique.CreerOuverte();
        return connexion.Execute(sql, new { id, resolution, utilisateurId }) == 1;
    }

    public int CompterOuverts() => Compter("WHERE resolu = false");
    public int CompterResolus() => Compter("WHERE resolu = true");

    public List<CommandeAbandonnee> ObtenirCommandesAbandonnees(int jours)
    {
        const string sql = @"
            SELECT c.id, c.numero_ticket, c.client_id, cl.nom AS client_nom, cl.telephone AS client_telephone,
                   c.date_depot, c.date_prevue, c.date_retrait, c.statut, c.urgent, c.remise_pourcent,
                   c.montant_total, c.montant_paye, COALESCE(pret.date_pret, c.date_depot) AS date_pret
            FROM commande c INNER JOIN client cl ON cl.id = c.client_id
            LEFT JOIN LATERAL (
                SELECT MAX(h.date_changement) AS date_pret FROM historique_statut h
                WHERE h.commande_id = c.id AND h.nouveau_statut = 'Pret'
            ) pret ON true
            WHERE c.statut = 'Pret' AND COALESCE(pret.date_pret, c.date_depot) < now() - (@jours * interval '1 day')
            ORDER BY COALESCE(pret.date_pret, c.date_depot), c.id;";
        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<CommandeAbandonnee>(sql, new { jours = Math.Max(0, jours) }).AsList();
    }

    public int CompterAbandonnees(int jours)
    {
        const string sql = @"
            SELECT COUNT(*)::int FROM commande c
            LEFT JOIN LATERAL (
                SELECT MAX(h.date_changement) AS date_pret FROM historique_statut h
                WHERE h.commande_id = c.id AND h.nouveau_statut = 'Pret'
            ) pret ON true
            WHERE c.statut = 'Pret' AND COALESCE(pret.date_pret, c.date_depot) < now() - (@jours * interval '1 day');";
        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>(sql, new { jours = Math.Max(0, jours) });
    }

    private int Compter(string clause)
    {
        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>($"SELECT COUNT(*)::int FROM incident {clause};");
    }

    private T AvecConnexion<T>(DbTransaction? transaction, Func<DbConnection, DbTransaction?, T> action)
    {
        if (transaction is not null)
            return action(transaction.Connection ?? throw new InvalidOperationException("La transaction n'a plus de connexion."), transaction);
        using var connexion = _fabrique.CreerOuverte();
        return action(connexion, null);
    }
}
