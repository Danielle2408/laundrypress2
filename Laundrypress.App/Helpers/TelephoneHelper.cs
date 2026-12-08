using System.Text;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Résultat de la normalisation d'un numéro de téléphone saisi par l'utilisateur.
/// </summary>
public record ResultatTelephone(bool Valide, string? Valeur, string? Message);

/// <summary>
/// Fonctions pures de normalisation et de formatage des numéros de téléphone.
/// Le numéro est STOCKÉ en base sous forme normalisée (pour garantir la fiabilité
/// de la contrainte UNIQUE quelle que soit la saisie) et AFFICHÉ sous forme lisible.
/// Note pour le futur script seed_demo.sql : les numéros insérés directement en SQL
/// devront déjà être sous forme normalisée (ex. "+237677123456").
/// </summary>
public static class TelephoneHelper
{
    /// <summary>
    /// Indicatif téléphonique par défaut : le pressing est situé au Cameroun ;
    /// à rendre paramétrable plus tard dans ParametresPressing si besoin.
    /// </summary>
    public const string IndicatifParDefaut = "+237";

    private const string MessageInvalide = "Numéro de téléphone invalide";

    /// <summary>
    /// Nettoie et normalise un numéro vers le format international "+XXXXXXXX..." (8 à 15 chiffres).
    /// Exemples : "677 12 34 56", "+237 677-12-34-56", "00237677123456", "237677123456",
    /// "(+237) 677123456" produisent tous "+237677123456".
    /// </summary>
    public static ResultatTelephone Normaliser(string? saisie)
    {
        if (string.IsNullOrWhiteSpace(saisie))
            return new ResultatTelephone(false, null, MessageInvalide);

        var propre = NettoyerSeparateurs(saisie);
        if (propre.Length == 0)
            return new ResultatTelephone(false, null, MessageInvalide);

        string candidat;
        if (propre.StartsWith("00", StringComparison.Ordinal))
        {
            // Préfixe international "00" converti en "+" pour uniformiser la clé unique
            candidat = "+" + propre[2..];
        }
        else if (propre.StartsWith('+'))
        {
            candidat = propre;
        }
        else if (propre.StartsWith("237", StringComparison.Ordinal) &&
                 propre.Length == 12 &&
                 EstToutEnChiffresAscii(propre))
        {
            // Saisie locale complète avec indicatif camerounais sans le "+"
            candidat = "+" + propre;
        }
        else if (propre.Length == 9 && EstToutEnChiffresAscii(propre))
        {
            // Numéro national camerounais à 9 chiffres sans indicatif
            candidat = IndicatifParDefaut + propre;
        }
        else
        {
            // Conservé tel quel (avec "+" uniquement s'il était saisi) pour validation ci-dessous
            candidat = propre;
        }

        // Un numéro normalisé valide commence par "+" suivi de 8 à 15 chiffres ASCII (norme E.164)
        if (!candidat.StartsWith('+') ||
            candidat.Length < 9 ||
            candidat.Length > 16 ||
            !EstToutEnChiffresAscii(candidat.AsSpan(1)))
        {
            return new ResultatTelephone(false, null, MessageInvalide);
        }

        return new ResultatTelephone(true, candidat, null);
    }

    /// <summary>
    /// Formate un numéro camerounais normalisé "+237677123456" en "+237 677 12 34 56" (groupes 3-2-2-2).
    /// Les autres formats (internationaux ou non normalisés) sont renvoyés tels quels.
    /// </summary>
    public static string Formater(string? numeroNormalise)
    {
        if (string.IsNullOrEmpty(numeroNormalise))
            return string.Empty;

        // Format camerounais attendu : "+237" (4 caractères) + 9 chiffres = 13 caractères
        if (numeroNormalise.Length == 13 &&
            numeroNormalise.StartsWith(IndicatifParDefaut, StringComparison.Ordinal) &&
            EstToutEnChiffresAscii(numeroNormalise.AsSpan(4)))
        {
            var local = numeroNormalise.AsSpan(4);
            return $"{IndicatifParDefaut} {local[..3]} {local[3..5]} {local[5..7]} {local[7..9]}";
        }

        return numeroNormalise;
    }

    /// <summary>
    /// Extrait uniquement les chiffres ASCII d'une saisie de recherche téléphonique,
    /// permettant de retrouver "+237677123456" à partir de "677 12 34" ou "677-12".
    /// </summary>
    public static string ExtraireChiffres(string? saisie)
    {
        if (string.IsNullOrEmpty(saisie))
            return string.Empty;

        var sb = new StringBuilder(saisie.Length);
        foreach (var c in saisie)
        {
            if (c is >= '0' and <= '9')
                sb.Append(c);
        }

        return sb.ToString();
    }

    private static string NettoyerSeparateurs(string saisie)
    {
        var sb = new StringBuilder(saisie.Length);
        foreach (var c in saisie)
        {
            // Retire espaces (y compris insécables), points, tirets et parenthèses
            if (char.IsWhiteSpace(c) || c is '.' or '-' or '(' or ')')
                continue;

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static bool EstToutEnChiffresAscii(ReadOnlySpan<char> texte)
    {
        foreach (var c in texte)
        {
            if (c is < '0' or > '9')
                return false;
        }

        return texte.Length > 0;
    }
}
