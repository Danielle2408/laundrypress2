namespace Laundrypress.App.Models;

/// <summary>
/// Service proposé par le pressing (lavage, repassage, etc.).
/// </summary>
public class Service
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool Actif { get; set; }
}
