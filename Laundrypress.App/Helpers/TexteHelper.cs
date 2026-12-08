namespace Laundrypress.App.Helpers;

/// <summary>Petites transformations de texte métier sans dépendance WPF.</summary>
public static class TexteHelper
{
    public static string Tronquer(string? texte, int longueurMax)
    {
        if (string.IsNullOrEmpty(texte)) return string.Empty;
        if (longueurMax < 0) return "…";
        return texte.Length <= longueurMax ? texte : texte[..longueurMax] + "…";
    }
}
