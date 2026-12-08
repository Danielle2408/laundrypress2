using System.Globalization;

namespace Laundrypress.App.Helpers;

public static class Bornes
{
    public static int Limiter(int valeur, int min, int max)
    {
        if (min > max) throw new ArgumentException("La borne minimale ne peut pas dépasser la borne maximale.");
        return Math.Clamp(valeur, min, max);
    }

    public static int TexteVersEntier(string? texte, int parDefaut) =>
        int.TryParse(texte, NumberStyles.Integer, CultureInfo.InvariantCulture, out var valeur) ? valeur : parDefaut;
}
