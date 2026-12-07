namespace Laundrypress.App.Helpers;

/// <summary>
/// Encapsule le hachage et la vérification de mots de passe avec BCrypt.
/// </summary>
public static class MotDePasseHelper
{
    /// <summary>
    /// Produit un hash BCrypt du mot de passe en clair.
    /// </summary>
    public static string Hacher(string motDePasse)
    {
        return BCrypt.Net.BCrypt.HashPassword(motDePasse);
    }

    /// <summary>
    /// Vérifie qu'un mot de passe en clair correspond au hash stocké.
    /// Renvoie false (sans exception) si le hash est invalide ou vide,
    /// pour éviter de planter sur des données corrompues.
    /// </summary>
    public static bool Verifier(string motDePasse, string hash)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(hash))
                return false;

            return BCrypt.Net.BCrypt.Verify(motDePasse, hash);
        }
        catch
        {
            // Hash invalide ou corrompu : on considère la vérification échouée
            return false;
        }
    }
}
