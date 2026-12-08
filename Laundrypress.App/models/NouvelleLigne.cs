namespace Laundrypress.App.Models;

/// <summary>
/// Article saisi dans une demande de création de commande.
/// </summary>
public class NouvelleLigne
{
    public int TypeVetementId { get; set; }
    public int ServiceId { get; set; }
    public int Quantite { get; set; }
    public string? LibellePersonnalise { get; set; }
    public string? Couleur { get; set; }
    public string? Remarque { get; set; }
    public byte[]? Photo { get; set; }

    /// <summary>
    /// Prix indicatif éventuellement transmis par l'interface ; systématiquement
    /// ignoré par CommandeService qui relit le tarif officiel (règle 4.2).
    /// </summary>
    public decimal? PrixUnitaire { get; set; }
}
