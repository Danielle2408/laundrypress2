namespace Laundrypress.App.Models;

public record ResultatPaiement(bool Succes, string Message, int PaiementId = 0,
    decimal NouveauMontantPaye = 0m, decimal NouveauResteAPayer = 0m);
