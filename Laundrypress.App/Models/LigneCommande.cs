namespace Laundrypress.App.Models;

/// <summary>
/// Ligne de détail d'une commande (un article traité).
/// Les montants sont en FCFA (decimal sans décimales à l'affichage).
/// </summary>
public class LigneCommande
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public int TypeVetementId { get; set; }
    public int ServiceId { get; set; }
    public int Quantite { get; set; }
    public decimal PrixUnitaire { get; set; }
    public string? Couleur { get; set; }
    public string? Remarque { get; set; }
    public string? LibellePersonnalise { get; set; }
    public byte[]? Photo { get; set; }

    /// <summary>
    /// Sous-total de cette ligne (quantité × prix unitaire).
    /// Propriété calculée en lecture seule pour que Dapper l'ignore.
    /// </summary>
    public decimal SousTotal => Quantite * PrixUnitaire;
}
