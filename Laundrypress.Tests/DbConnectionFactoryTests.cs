using Laundrypress.App.Data;
using Laundrypress.App.Models;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de la construction de la chaîne de connexion.
/// Aucune connexion réelle à PostgreSQL n'est nécessaire.
/// </summary>
public class DbConnectionFactoryTests
{
    [Fact]
    public void ConstruireChaine_ContientHotePortBase()
    {
        var parametres = new ParametresConnexion(
            Hote: "mon-serveur",
            Port: 5433,
            Base: "test_db",
            Utilisateur: "test_user",
            MotDePasse: "mdp"
        );

        var chaine = DbConnectionFactory.ConstruireChaine(parametres);

        Assert.Contains("mon-serveur", chaine);
        Assert.Contains("5433", chaine);
        Assert.Contains("test_db", chaine);
        Assert.Contains("test_user", chaine);
    }

    [Fact]
    public void ConstruireChaine_ContientTimeoutCinqSecondes()
    {
        var parametres = new ParametresConnexion();
        var chaine = DbConnectionFactory.ConstruireChaine(parametres);

        // Npgsql utilise "Timeout=5" dans la chaîne de connexion
        Assert.Contains("Timeout=5", chaine);
    }

    [Fact]
    public void ConstruireChaine_MotDePassePresent_ChaineContientMotDePasse()
    {
        // Vérifie que le mot de passe survit au round-trip
        // (NpgsqlConnectionStringBuilder.ConnectionString → NpgsqlConnection)
        var parametres = new ParametresConnexion(MotDePasse: "abc");

        var chaine = DbConnectionFactory.ConstruireChaine(parametres);

        Assert.Contains("abc", chaine);
    }
}
