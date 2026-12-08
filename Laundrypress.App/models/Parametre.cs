namespace Laundrypress.App.Models;

/// <summary>
/// Paramètre de configuration stocké en base (clé / valeur).
/// </summary>
public class Parametre
{
    public string Cle { get; set; } = string.Empty;
    public string Valeur { get; set; } = string.Empty;
}
