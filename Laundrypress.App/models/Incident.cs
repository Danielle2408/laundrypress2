namespace Laundrypress.App.Models;

/// <summary>
/// Incident signalé sur une commande (perte, dommage, etc.).
/// </summary>
public class Incident
{
    public int Id { get; set; }
    public int CommandeId { get; set; }
    public TypeIncident Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime DateIncident { get; set; }
    public bool Resolu { get; set; }
    public string? Resolution { get; set; }
    public int? UtilisateurId { get; set; }
    public DateTime? DateResolution { get; set; }
    public int? ResoluPar { get; set; }
}
