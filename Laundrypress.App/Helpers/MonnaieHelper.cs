using System.Globalization;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Résultat de l'analyse d'une saisie de montant utilisateur.
/// </summary>
public record ResultatMontant(bool Valide, decimal? Valeur);

/// <summary>
/// Formatage et analyse des montants en FCFA (entiers sans décimales),
/// indépendamment de la culture Windows du poste.
/// </summary>
public static class MonnaieHelper
{
    public const decimal MontantMaximum = 10_000_000m;

    // Espace insécable utilisé comme séparateur de milliers et devant la devise
    private const char EspaceInsecable = '\u00A0';

    private static readonly NumberFormatInfo _formatEntier = new()
    {
        NumberGroupSeparator = EspaceInsecable.ToString(),
        NumberGroupSizes = [3],
        NumberDecimalDigits = 0
    };

    /// <summary>
    /// Formate un montant entier avec séparateur de milliers en espace insécable,
    /// sans décimale (ex. 1500 => "1 500").
    /// </summary>
    public static string FormaterNombre(decimal montant)
    {
        var arrondi = Math.Round(montant, 0, MidpointRounding.AwayFromZero);
        return arrondi.ToString("N0", _formatEntier);
    }

    /// <summary>
    /// Formate un montant complet suivi d'une espace insécable et de la devise
    /// (ex. 1500 => "1 500 FCFA", 0 => "0 FCFA").
    /// </summary>
    public static string Formater(decimal montant, string devise = "FCFA")
    {
        var nombre = FormaterNombre(montant);
        return string.IsNullOrWhiteSpace(devise)
            ? nombre
            : $"{nombre}{EspaceInsecable}{devise.Trim()}";
    }

    /// <summary>Réduit un montant pour les axes de graphique sans dépendre de la culture du poste.</summary>
    public static string FormatCompact(decimal montant)
    {
        var absolu=Math.Abs(montant);
        if(absolu<1000m)return montant.ToString("0",CultureInfo.InvariantCulture);
        var diviseur=absolu>=1_000_000m?1_000_000m:1_000m;
        var suffixe=diviseur==1_000_000m?" M":" k";
        var valeur=montant/diviseur;
        return valeur.ToString("0.#",CultureInfo.InvariantCulture).Replace('.',',')+suffixe;
    }

    /// <summary>
    /// Analyse un montant saisi par l'utilisateur (ex. "1500", "1 500", "1500 FCFA", "1500 F").
    /// Un texte vide ou blanc est valide avec Valeur null (cellule vide).
    /// Refuse le texte non numérique, négatif, décimal ou supérieur à 10 000 000.
    /// Indépendant de la culture du thread courant.
    /// </summary>
    public static ResultatMontant AnalyserMontant(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
            return new ResultatMontant(true, null);

        var propre = texte.Trim();

        // Supprime un éventuel suffixe de devise autorisé ("FCFA" ou "F")
        if (propre.EndsWith("FCFA", StringComparison.OrdinalIgnoreCase))
            propre = propre[..^4].Trim();
        else if (propre.EndsWith("F", StringComparison.OrdinalIgnoreCase))
            propre = propre[..^1].Trim();

        // Un texte ne contenant que la devise (ex. "FCFA") n'est pas un nombre
        if (string.IsNullOrEmpty(propre))
            return new ResultatMontant(false, null);

        // N'accepte que les chiffres ASCII et les espaces séparateurs de milliers
        // (refuse explicitement '-', '+', '.', ',', lettres, etc.)
        var chiffresSeulement = new char[propre.Length];
        var longueur = 0;

        foreach (var c in propre)
        {
            if (c is >= '0' and <= '9')
            {
                chiffresSeulement[longueur++] = c;
            }
            else if (c is ' ' or '\u00A0' or '\u202F')
            {
                // Espace normal, insécable ou insécable fine ignoré
            }
            else
            {
                return new ResultatMontant(false, null);
            }
        }

        if (longueur == 0)
            return new ResultatMontant(false, null);

        var brut = new string(chiffresSeulement, 0, longueur);
        if (!decimal.TryParse(brut, NumberStyles.None, CultureInfo.InvariantCulture, out var valeur))
            return new ResultatMontant(false, null);

        if (valeur > MontantMaximum)
            return new ResultatMontant(false, null);

        return new ResultatMontant(true, valeur);
    }
}
