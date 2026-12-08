namespace Laundrypress.App.Models;

/// <summary>
/// Paiement enregistré pour une commande.
/// Les montants sont en FCFA (decimal sans décimales à l'affichage).
/// </summary>
public class Paiement
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public decimal Montant { get; set; }
    public ModePaiement Mode { get; set; }
    public DateTime DatePaiement { get; set; }
    public int UtilisateurId { get; set; }
}
