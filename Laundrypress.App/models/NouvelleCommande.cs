namespace Laundrypress.App.Models;

/// <summary>
/// Paramètres d'entrée pour la création d'une nouvelle commande de pressing.
/// </summary>
public class NouvelleCommande
{
    public int ClientId { get; set; }
    public bool Urgent { get; set; }
    public decimal RemisePourcent { get; set; }
    public bool UtiliserPointsFidelite { get; set; }
    public string? Remarque { get; set; }

    /// <summary>
    /// Imposée uniquement pour les données de démonstration et de test.
    /// Lors d'un dépôt normal, laisser null afin d'utiliser l'horloge du service.
    /// </summary>
    public DateTime? DateDepot { get; set; }

    public List<NouvelleLigne> Lignes { get; set; } = [];
}
