namespace Laundrypress.App.Models;

/// <summary>
/// Type d'incident pouvant survenir sur une commande.
/// Stocké en TEXTE dans la base (monEnum.ToString()).
/// </summary>
public enum TypeIncident
{
    Perte,
    Dommage,
    Autre
}
