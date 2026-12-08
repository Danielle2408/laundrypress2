namespace Laundrypress.App.Models;

/// <summary>
/// Client du pressing, avec programme de fidélité.
/// </summary>
public class Client
{
    public int Id { get; set; }
    public string Nom { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Adresse { get; set; }
    public int PointsFidelite { get; set; }
    public bool AccepteWhatsApp { get; set; }
    public DateTime CreeLe { get; set; }
}
