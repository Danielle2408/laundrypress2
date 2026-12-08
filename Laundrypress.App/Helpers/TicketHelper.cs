using System.Text.RegularExpressions;

namespace Laundrypress.App.Helpers;

public static partial class TicketHelper
{
    public static string? Normaliser(string? saisie)
    {
        if (string.IsNullOrWhiteSpace(saisie)) return null;
        var qr = QrFactureHelper.Analyser(saisie.Trim());
        if (qr.Format != FormatQrFacture.Inconnu && !string.IsNullOrWhiteSpace(qr.Ticket))
            saisie = qr.Ticket;
        var valeur = saisie.Trim().ToUpperInvariant().Replace('_', '-');
        valeur = Regex.Replace(valeur, @"\s+", "-");
        if (!valeur.StartsWith("PR", StringComparison.Ordinal)) valeur = "PR-" + valeur;
        if (valeur.StartsWith("PR", StringComparison.Ordinal) && !valeur.StartsWith("PR-", StringComparison.Ordinal))
            valeur = "PR-" + valeur[2..].TrimStart('-');
        if (Regex.IsMatch(valeur, @"^PR\d{8}\d{4}$")) valeur = $"PR-{valeur[2..10]}-{valeur[10..]}";
        else if (Regex.IsMatch(valeur, @"^PR-\d{12}$")) valeur = $"PR-{valeur[3..11]}-{valeur[11..]}";
        return Regex.IsMatch(valeur, @"^PR-\d{8}-\d{4}$") ? valeur : null;
    }
}
