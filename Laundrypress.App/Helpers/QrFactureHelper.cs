using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Laundrypress.App.Helpers;

public enum FormatQrFacture { Inconnu, Ligne, Lien }
public sealed record ResultatQr(FormatQrFacture Format, string? Ticket = null, string? Code = null, decimal? Total = null);

/// <summary>Construit et vérifie les charges QR sans inclure de donnée personnelle.</summary>
public static class QrFactureHelper
{
    public static bool SembleCharge(string? charge) => !string.IsNullOrWhiteSpace(charge)
        && (charge.TrimStart().StartsWith("LAUNDRYPRESS|FACTURE|", StringComparison.OrdinalIgnoreCase)
            || Uri.TryCreate(charge, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Query)
               && (uri.Query.Contains("t=", StringComparison.OrdinalIgnoreCase) || uri.Query.Contains("c=", StringComparison.OrdinalIgnoreCase)));

    public static string ConstruireCharge(string ticket, decimal total, string secret, string? urlBase = null)
    {
        var montant = decimal.Round(total, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        var code = CalculerCode(ticket, montant, secret);
        if (string.IsNullOrWhiteSpace(urlBase)) return $"LAUNDRYPRESS|FACTURE|{ticket}|{montant}|{code}";
        var separateur = urlBase.Contains('?') ? '&' : '?';
        return $"{urlBase}{separateur}t={Uri.EscapeDataString(ticket)}&m={montant}&c={code}";
    }

    public static ResultatQr Analyser(string charge)
    {
        if (string.IsNullOrWhiteSpace(charge)) return new(FormatQrFacture.Inconnu);
        if (charge.StartsWith("LAUNDRYPRESS|FACTURE|", StringComparison.Ordinal))
        {
            var p = charge.Split('|');
            if (p.Length != 5 || p[4].Length != 8 || !p[4].All(Uri.IsHexDigit)
                || !decimal.TryParse(p[3], NumberStyles.None, CultureInfo.InvariantCulture, out var total)) return new(FormatQrFacture.Inconnu);
            return new(FormatQrFacture.Ligne, p[2], p[4].ToUpperInvariant(), total);
        }
        if (!Uri.TryCreate(charge, UriKind.Absolute, out var uri)) return new(FormatQrFacture.Inconnu);
        Dictionary<string, string> q;
        try
        {
            q = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Split('=', 2)).Where(x => x.Length == 2)
                .GroupBy(x => Uri.UnescapeDataString(x[0]), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => Uri.UnescapeDataString(g.Last()[1]), StringComparer.OrdinalIgnoreCase);
        }
        catch (UriFormatException) { return new(FormatQrFacture.Inconnu); }
        if (!q.TryGetValue("t", out var ticket) || !q.TryGetValue("c", out var code) || code.Length != 8 || !code.All(Uri.IsHexDigit))
            return new(FormatQrFacture.Inconnu);
        decimal? montant = q.TryGetValue("m", out var brut) && decimal.TryParse(brut, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
        return new(FormatQrFacture.Lien, ticket, code.ToUpperInvariant(), montant);
    }

    public static bool VerifierCode(string ticket, decimal total, string code, string secret)
    {
        var montant = decimal.Round(total, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
        return VerifierCode(ticket, montant, code, secret);
    }

    private static bool VerifierCode(string ticket, string montant, string code, string secret)
    {
        if (code.Length != 8 || !code.All(Uri.IsHexDigit)) return false;
        var attendu = Encoding.ASCII.GetBytes(CalculerCode(ticket, montant, secret));
        var recu = Encoding.ASCII.GetBytes(code.ToUpperInvariant());
        return CryptographicOperations.FixedTimeEquals(attendu, recu);
    }

    private static string CalculerCode(string ticket, string total, string secret) =>
        Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{ticket}|{total}")))[..8];
}
