namespace Laundrypress.App.Models;

/// <summary>
/// Représente une modification unitaire de tarif dans la grille des prix.
/// Une valeur Prix à null signifie la suppression du tarif (service non proposé pour ce vêtement).
/// </summary>
public record ModificationPrix(int ServiceId, int TypeVetementId, decimal? Prix);
