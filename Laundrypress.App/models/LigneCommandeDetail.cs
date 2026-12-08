namespace Laundrypress.App.Models;

/// <summary>
/// Ligne de détail d'une commande enrichie des libellés du vêtement et du service.
/// </summary>
public class LigneCommandeDetail : LigneCommande
{
    public string TypeVetementNom { get; set; } = string.Empty;
    public string ServiceNom { get; set; } = string.Empty;
}
