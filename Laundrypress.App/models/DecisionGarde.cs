namespace Laundrypress.App.Models;

public enum TypeDecisionGarde
{
    Aucune,
    Deconnecter,
    MettreAJour
}

/// <summary>Résultat d'une vérification périodique du compte connecté.</summary>
public sealed record DecisionGarde(TypeDecisionGarde Type, string? Message = null);
