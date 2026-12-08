namespace Laundrypress.App.Helpers;

/// <summary>Calculs WCAG 2.1 pour choisir des couleurs de texte lisibles.</summary>
public static class ContrastHelper
{
    public static double LuminanceRelative(string hex)
    {
        var (r, g, b) = LireRgb(hex);
        static double Lin(double composante)
        {
            var s = composante / 255d;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Lin(r) + 0.7152 * Lin(g) + 0.0722 * Lin(b);
    }

    public static double Ratio(string hexA, string hexB)
    {
        var a = LuminanceRelative(hexA);
        var b = LuminanceRelative(hexB);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    public static string AjusterPourContraste(string hexTexte, string hexFond, double ratioMin = 4.5)
    {
        if (ratioMin is < 1 or > 21) throw new ArgumentOutOfRangeException(nameof(ratioMin), "Le ratio WCAG doit être compris entre 1 et 21.");
        var rgb = LireRgb(hexTexte);
        var fond = LireRgb(hexFond);
        if (Ratio(Format(rgb), Format(fond)) >= ratioMin) return Format(rgb);

        var clair = LuminanceRelative(Format(fond)) < 0.179;
        var cible = clair ? (255, 255, 255) : (0, 0, 0);
        if (Ratio(Format(cible), Format(fond)) < ratioMin)
            throw new ArgumentOutOfRangeException(nameof(ratioMin), "Le contraste demandé n'est pas atteignable avec ce fond.");

        for (var pas = 1; pas <= 1000; pas++)
        {
            var t = pas / 1000d;
            var ajuste = (
                (int)Math.Round(rgb.R + (cible.Item1 - rgb.R) * t),
                (int)Math.Round(rgb.G + (cible.Item2 - rgb.G) * t),
                (int)Math.Round(rgb.B + (cible.Item3 - rgb.B) * t));
            var resultat = Format(ajuste);
            if (Ratio(resultat, Format(fond)) >= ratioMin) return resultat;
        }
        return Format(cible);
    }

    public static string MeilleurTexte(string hexFond)
    {
        const string blanc = "#FFFFFF";
        const string sombre = "#1F2937";
        return Ratio(blanc, hexFond) >= Ratio(sombre, hexFond) ? blanc : sombre;
    }

    private static (int R, int G, int B) LireRgb(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var valeur = hex.Trim();
        if (!valeur.StartsWith('#')) throw new FormatException($"Couleur hexadécimale invalide : {hex}");
        valeur = valeur[1..];
        if (valeur.Length == 3) valeur = string.Concat(valeur.Select(c => new string(c, 2)));
        if (valeur.Length == 8) valeur = valeur[2..];
        if (valeur.Length != 6 || !uint.TryParse(valeur, System.Globalization.NumberStyles.HexNumber, null, out var rgb))
            throw new FormatException($"Couleur hexadécimale invalide : {hex}");
        return ((int)(rgb >> 16), (int)((rgb >> 8) & 0xFF), (int)(rgb & 0xFF));
    }

    private static string Format((int R, int G, int B) rgb) => $"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}";
}
