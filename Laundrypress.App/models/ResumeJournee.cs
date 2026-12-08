namespace Laundrypress.App.Models;

/// <summary>Totaux du journal d'encaissement calculés à partir des paiements affichés.</summary>
public class ResumeJournee
{
    public DateTime Jour { get; set; }
    public decimal Total { get; set; }
    public decimal Especes { get; set; }
    public decimal MobileMoney { get; set; }
    public decimal Carte { get; set; }
    public int NombrePaiements { get; set; }
    public double FractionEspeces => Fraction(Especes, Total);
    public double FractionMobileMoney => Fraction(MobileMoney, Total);
    public double FractionCarte => Fraction(Carte, Total);

    public static ResumeJournee Calculer(DateTime jour, IEnumerable<PaiementDetail> paiements)
    {
        ArgumentNullException.ThrowIfNull(paiements);
        var liste = paiements.ToArray();
        return new ResumeJournee
        {
            Jour = jour.Date,
            Total = liste.Sum(p => p.Montant),
            Especes = liste.Where(p => p.Mode == ModePaiement.Especes).Sum(p => p.Montant),
            MobileMoney = liste.Where(p => p.Mode == ModePaiement.MobileMoney).Sum(p => p.Montant),
            Carte = liste.Where(p => p.Mode == ModePaiement.Carte).Sum(p => p.Montant),
            NombrePaiements = liste.Length
        };
    }

    private static double Fraction(decimal montant, decimal total) => total <= 0m ? 0d : (double)(montant / total);
}
