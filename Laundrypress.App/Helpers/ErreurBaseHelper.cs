using Npgsql;

namespace Laundrypress.App.Helpers;

/// <summary>Fournit un message utilisateur qui distingue une panne réseau d'une erreur SQL ou de données.</summary>
public static class ErreurBaseHelper
{
    public static string Message(Exception exception) => exception switch
    {
        NpgsqlException { InnerException: System.IO.IOException } => "La connexion à la base de données a été interrompue pendant l'échange.",
        NpgsqlException { IsTransient: true } => "Le serveur de base de données est temporairement indisponible.",
        PostgresException => "La base de données a refusé une opération. Consultez le journal pour le détail technique.",
        TimeoutException => "Le délai de réponse de la base de données est dépassé.",
        _ => "Une erreur est survenue pendant l'accès aux données. Consultez le journal pour le détail technique."
    };
}
