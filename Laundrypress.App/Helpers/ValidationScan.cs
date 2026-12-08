namespace Laundrypress.App.Helpers;

public static class ValidationScan
{
    public static (bool Accepte, string? Ticket, string Message) Evaluer(string charge, string secret)
    {
        var qr = QrFactureHelper.Analyser(charge);
        if (qr.Format == FormatQrFacture.Inconnu || string.IsNullOrWhiteSpace(qr.Ticket))
            return (false, null, "Ce QR code n'est pas une facture Laundrypress");
        if (qr.Total is null || !QrFactureHelper.VerifierCode(qr.Ticket, qr.Total.Value, qr.Code!, secret))
            return (false, null, "QR code non authentique : code de vérification invalide");
        return (true, qr.Ticket, string.Empty);
    }
}
