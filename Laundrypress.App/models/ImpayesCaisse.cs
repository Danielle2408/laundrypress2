namespace Laundrypress.App.Models;

public record ImpayesCaisse(IReadOnlyList<CommandeListeItem> Commandes, decimal TotalImpaye,
    int NombreCommandes, int NombreEnRetard);
