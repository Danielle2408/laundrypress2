namespace Laundrypress.App.Models;

/// <summary>
/// Vue complète d'une commande : résumé client, remarque générale, lignes et historique.
/// </summary>
public class DetailCommande
{
    public CommandeListeItem Commande { get; set; } = new();
    public string? Remarque { get; set; }
    public List<LigneCommandeDetail> Lignes { get; set; } = [];
    public List<HistoriqueStatutDetail> Historique { get; set; } = [];
}
