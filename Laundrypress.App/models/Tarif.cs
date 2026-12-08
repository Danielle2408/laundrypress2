namespace Laundrypress.App.Models;

/// <summary>
/// Tarif unitaire pour un couple service / type de vêtement.
/// Les montants sont en FCFA (decimal sans décimales à l'affichage).
/// </summary>
public class Tarif
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public int TypeVetementId { get; set; }
    public decimal Prix { get; set; }
}
