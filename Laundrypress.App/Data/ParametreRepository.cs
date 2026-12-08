using System.Data;
using Dapper;

namespace Laundrypress.App.Data;

/// <summary>
/// Accès Dapper à la table parametre (clé / valeur texte).
/// Utilise INSERT ... ON CONFLICT DO UPDATE pour l'upsert PostgreSQL.
/// </summary>
public class ParametreRepository : IParametreRepository, IDepotSecretQr
{
    private readonly DbConnectionFactory _fabrique;

    public ParametreRepository(DbConnectionFactory fabrique)
    {
        _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));
    }

    public Dictionary<string, string> ObtenirTous()
    {
        const string sql = "SELECT cle, valeur FROM parametre;";

        using var connexion = _fabrique.CreerOuverte();
        var lignes = connexion.Query<(string cle, string valeur)>(sql);

        var resultat = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (cle, valeur) in lignes)
            resultat[cle] = valeur;

        return resultat;
    }

    public string? Obtenir(string cle)
    {
        const string sql = "SELECT valeur FROM parametre WHERE cle = @cle;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<string>(sql, new { cle });
    }

    public void Definir(string cle, string valeur)
    {
        const string sql = @"
            INSERT INTO parametre (cle, valeur)
            VALUES (@cle, @valeur)
            ON CONFLICT (cle) DO UPDATE SET valeur = EXCLUDED.valeur;";

        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new { cle, valeur });
    }

    public void InsererSiAbsent(string cle, string valeur)
    {
        const string sql = "INSERT INTO parametre (cle, valeur) VALUES (@cle, @valeur) ON CONFLICT (cle) DO NOTHING;";
        using var connexion = _fabrique.CreerOuverte();
        connexion.Execute(sql, new { cle, valeur });
    }

    public void DefinirPlusieurs(IDictionary<string, string> paires)
    {
        ArgumentNullException.ThrowIfNull(paires);

        const string sql = @"
            INSERT INTO parametre (cle, valeur)
            VALUES (@cle, @valeur)
            ON CONFLICT (cle) DO UPDATE SET valeur = EXCLUDED.valeur;";

        using var connexion = _fabrique.CreerOuverte();


        // Transaction unique pour garantir la cohérence de l'ensemble des paramètres
        using var transaction = connexion.BeginTransaction();
        foreach (var (cle, valeur) in paires)
            connexion.Execute(sql, new { cle, valeur }, transaction);

        transaction.Commit();
    }
}
