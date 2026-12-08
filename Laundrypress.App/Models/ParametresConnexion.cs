namespace Laundrypress.App.Models;

/// <summary>
/// Paramètres de connexion à la base PostgreSQL.
/// Record immuable avec des valeurs par défaut sûres.
/// </summary>
public record ParametresConnexion(
    string Hote = "localhost",
    int Port = 5432,
    string Base = "laundrypress_db",
    string Utilisateur = "laundrypress_user",
    string MotDePasse = "")
{
    public override string ToString() => $"ParametresConnexion {{ Hote = {Hote}, Port = {Port}, Base = {Base}, Utilisateur = {Utilisateur}, MotDePasse = [masqué] }}";
}
