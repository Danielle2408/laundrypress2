namespace Laundrypress.App.Helpers;

/// <summary>
/// Utilitaires partagés pour la construction sécurisée des motifs SQL LIKE / ILIKE.
/// </summary>
public static class SqlLikeHelper
{
    /// <summary>
    /// Échappe les caractères jokers \, % et _ avant insertion dans un motif SQL LIKE / ILIKE
    /// utilisant ESCAPE '\'. L'ordre est critique : '\' doit être doublé en premier.
    /// </summary>
    public static string Echapper(string? texte)
    {
        if (string.IsNullOrEmpty(texte))
            return string.Empty;

        return texte
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }
}
