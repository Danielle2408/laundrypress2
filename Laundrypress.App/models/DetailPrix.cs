namespace Laundrypress.App.Models;

/// <summary>
/// Résultat du calcul tarifaire d'une commande : montant brut avant majoration/remise et total net.
/// </summary>
public record DetailPrix(decimal Brut, decimal Total);
