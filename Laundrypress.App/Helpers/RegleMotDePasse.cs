namespace Laundrypress.App.Helpers;

/// <summary>Règles communes aux mots de passe permanents et temporaires.</summary>
public static class RegleMotDePasse
{
    public static string? Valider(string? motDePasse, string? ancienMotDePasse = null)
    {
        if (string.IsNullOrEmpty(motDePasse) || motDePasse.Length < 8)
            return "Le nouveau mot de passe doit contenir au moins 8 caractères.";
        if (!motDePasse.Any(char.IsLetter) || !motDePasse.Any(char.IsDigit))
            return "Le nouveau mot de passe doit contenir au moins une lettre et un chiffre.";
        if (ancienMotDePasse is not null && string.Equals(motDePasse, ancienMotDePasse, StringComparison.Ordinal))
            return "Le nouveau mot de passe doit être différent de l'ancien.";
        return null;
    }
}
