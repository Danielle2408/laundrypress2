namespace Laundrypress.App.Models;

/// <summary>Incident enrichi des informations nécessaires au suivi en caisse.</summary>
public sealed class IncidentDetail : Incident
{
    public string NumeroTicket { get; set; } = string.Empty;
    public string ClientNom { get; set; } = string.Empty;
    public string ClientTelephone { get; set; } = string.Empty;
    public StatutCommande StatutCommande { get; set; }
    public string? DeclarePar { get; set; }
    public string? ResoluParNom { get; set; }
}
