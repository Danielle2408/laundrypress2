namespace Laundrypress.App.Models;

/// <summary>
/// Résultat d'une création de commande avec les informations nécessaires au ticket et au suivi.
/// </summary>
public record ResultatCreation(
    bool Succes,
    string Message,
    int CommandeId = 0,
    string? NumeroTicket = null,
    decimal MontantTotal = 0m,
    DateTime? DatePrevue = null);
