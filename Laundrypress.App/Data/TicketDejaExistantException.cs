namespace Laundrypress.App.Data;

/// <summary>
/// Levée lorsqu'une création de commande entre en conflit avec la contrainte d'unicité
/// sur le numéro de ticket (ex. création simultanée depuis deux caisses).
/// </summary>
public class TicketDejaExistantException : Exception
{
    public string NumeroTicket { get; }

    public TicketDejaExistantException(string numeroTicket, Exception? innerException = null)
        : base($"Le numéro de ticket '{numeroTicket}' existe déjà.", innerException)
    {
        NumeroTicket = numeroTicket;
    }
}
