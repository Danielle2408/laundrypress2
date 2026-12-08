using System.Text.RegularExpressions;

namespace Laundrypress.App.Helpers;

public sealed record ValeursMessage(string Client, string Ticket, string DatePrevue, string Jours, string Pressing, string Adresse, string Telephone);

/// <summary>Remplit les messages sans laisser de marqueur nu ou de saut de ligne parasite.</summary>
public static class GabaritMessage
{
    public static string Remplir(string? modele, ValeursMessage valeurs)
    {
        ArgumentNullException.ThrowIfNull(valeurs);
        var remplacements = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["client"] = valeurs.Client, ["ticket"] = valeurs.Ticket, ["date_prevue"] = valeurs.DatePrevue,
            ["jours"] = valeurs.Jours, ["pressing"] = valeurs.Pressing, ["adresse"] = valeurs.Adresse, ["telephone"] = valeurs.Telephone
        };
        var texte = Regex.Replace(modele ?? string.Empty, @"\{([^{}]*)\}", m => remplacements.GetValueOrDefault(m.Groups[1].Value, string.Empty));
        texte = Regex.Replace(texte, @"\r\n|\r|\n", " ");
        return Regex.Replace(texte, @"[\t ]{2,}", " ").Trim();
    }
}
