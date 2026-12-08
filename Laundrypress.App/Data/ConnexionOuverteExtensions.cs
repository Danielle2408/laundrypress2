namespace Laundrypress.App.Data;

/// <summary>Centralise l'ouverture afin que les dépôts ne puissent pas exécuter une commande à connexion fermée.</summary>
public static class ConnexionOuverteExtensions
{
    public static Npgsql.NpgsqlConnection CreerOuverte(this DbConnectionFactory fabrique, Laundrypress.App.Models.ParametresConnexion? parametres = null)
    {
        var connexionBaseDeDonnees = fabrique.Creer(parametres);
        try { connexionBaseDeDonnees.Open(); return connexionBaseDeDonnees; }
        catch { connexionBaseDeDonnees.Dispose(); throw; }
    }

    public static async Task<Npgsql.NpgsqlConnection> CreerOuverteAsync(this DbConnectionFactory fabrique, Laundrypress.App.Models.ParametresConnexion? parametres = null)
    {
        var connexionBaseDeDonnees = fabrique.Creer(parametres);
        try { await connexionBaseDeDonnees.OpenAsync().ConfigureAwait(false); return connexionBaseDeDonnees; }
        catch { await connexionBaseDeDonnees.DisposeAsync().ConfigureAwait(false); throw; }
    }
}
