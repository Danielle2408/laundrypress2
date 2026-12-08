namespace Laundrypress.App.Models;

/// <summary>
/// Trace chaque changement de statut d'une commande pour audit.
/// </summary>
public class HistoriqueStatut
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public StatutCommande? AncienStatut { get; set; }
    public StatutCommande NouveauStatut { get; set; }
    public DateTime DateChangement { get; set; }
    public int UtilisateurId { get; set; }
    public string? Commentaire { get; set; }
}
