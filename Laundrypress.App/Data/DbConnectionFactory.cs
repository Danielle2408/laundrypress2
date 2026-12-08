using Npgsql;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.App.Data;

/// <summary>
/// Résultat d'un test de connexion à la base de données.
/// </summary>
public record ResultatTest(bool Succes, string Message);

/// <summary>
/// Fabrique de connexions PostgreSQL.
/// Centralise la construction de la chaîne de connexion et le test de connectivité.
/// </summary>
public class DbConnectionFactory
{
    private readonly ConfigService _serviceConfiguration;
    private readonly ParametresConnexion? _parametresConnexionFixes;

    public DbConnectionFactory(ConfigService serviceConfiguration)
    {
        _serviceConfiguration = serviceConfiguration;
    }

    public DbConnectionFactory(ParametresConnexion parametres)
    {
        _serviceConfiguration = null!;
        _parametresConnexionFixes = parametres ?? throw new ArgumentNullException(nameof(parametres));
    }

    /// <summary>
    /// Construit la chaîne de connexion Npgsql à partir des paramètres.
    /// </summary>
    public static string ConstruireChaine(ParametresConnexion parametresConnexionUtilises)
    {
        var constructeurChaineConnexion = new NpgsqlConnectionStringBuilder
        {
            Host = parametresConnexionUtilises.Hote,
            Port = parametresConnexionUtilises.Port,
            Database = parametresConnexionUtilises.Base,
            Username = parametresConnexionUtilises.Utilisateur,
            Password = parametresConnexionUtilises.MotDePasse,
            Timeout = 5,            // secondes, pour échouer vite si le serveur est injoignable
            CommandTimeout = 30,
            ApplicationName = "Laundrypress"
        };
        return constructeurChaineConnexion.ConnectionString;
    }

    /// <summary>
    /// Crée une connexion PostgreSQL NON ouverte.
    /// Sans paramètre, utilise la configuration locale.
    /// </summary>
    public NpgsqlConnection Creer(ParametresConnexion? parametres = null)
    {
        var parametresConnexionUtilises = parametres ?? _parametresConnexionFixes ?? _serviceConfiguration.Obtenir();
        return new NpgsqlConnection(ConstruireChaine(parametresConnexionUtilises));
    }

    /// <summary>
    /// Teste la connexion à la base. Ne plante jamais.
    /// Les messages d'erreur sont en français et adaptés à l'utilisateur final.
    /// Le détail technique est envoyé au journal (jamais le mot de passe).
    /// </summary>
    public ResultatTest Tester(ParametresConnexion? parametres = null)
    {
        return TesterAsync(parametres).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Version asynchrone du test de connexion.
    /// </summary>
    public async Task<ResultatTest> TesterAsync(ParametresConnexion? parametres = null)
    {
        try
        {
            await using var connexionBaseDeDonnees = Creer(parametres);
            await connexionBaseDeDonnees.OpenAsync();
            await using var commandeTestConnexion = connexionBaseDeDonnees.CreateCommand();
            commandeTestConnexion.CommandText = "SELECT 1";
            await commandeTestConnexion.ExecuteScalarAsync();
            return new ResultatTest(true, "Connexion réussie");
        }
        catch (NpgsqlException exceptionConnexion) when (exceptionConnexion.SqlState is "28P01" or "28000")
        {
            // Erreur d'authentification PostgreSQL
            Journal.Erreur("Échec d'authentification à la base de données", exceptionConnexion);
            return new ResultatTest(false, "Identifiant ou mot de passe de la base incorrect");
        }
        catch (NpgsqlException exceptionConnexion) when (exceptionConnexion.SqlState == "3D000")
        {
            // La base spécifiée n'existe pas
            var parametresConnexionUtilises = parametres ?? _parametresConnexionFixes ?? _serviceConfiguration.Obtenir();
            Journal.Erreur($"La base '{parametresConnexionUtilises.Base}' n'existe pas", exceptionConnexion);
            return new ResultatTest(false, $"La base '{parametresConnexionUtilises.Base}' n'existe pas sur ce serveur");
        }
        catch (NpgsqlException exceptionConnexion)
        {
            // Autre erreur PostgreSQL (serveur injoignable, etc.)
            Journal.Erreur("Erreur de connexion à la base de données", exceptionConnexion);
            return new ResultatTest(false, "Serveur injoignable : vérifiez l'adresse, le port et le pare-feu");
        }
        catch (TimeoutException exceptionConnexion)
        {
            Journal.Erreur("Délai de connexion dépassé", exceptionConnexion);
            return new ResultatTest(false, "Serveur injoignable : vérifiez l'adresse, le port et le pare-feu");
        }
        catch (Exception exceptionConnexion)
        {
            Journal.Erreur("Erreur inattendue lors du test de connexion", exceptionConnexion);
            return new ResultatTest(false, "Erreur de connexion à la base");
        }
    }
}
