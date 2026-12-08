using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

public static class PaiementCalculs
{
    public static (decimal solde, decimal? moitie) MontantsRapides(decimal reste) =>
        (reste, reste < 2m ? null : Math.Floor(reste / 2m));

    public static IReadOnlyList<decimal> CalculerCumuls(IEnumerable<Paiement> paiementsTries)
    {
        decimal cumul = 0m;
        return paiementsTries.Select(p => cumul += p.Montant).ToArray();
    }
}
