namespace Laundrypress.App.Models;

/// <summary>
/// Mode de paiement accepté par le pressing.
/// Stocké en TEXTE dans la base (monEnum.ToString()).
/// </summary>
public enum ModePaiement
{
    Especes,
    MobileMoney,
    Carte
}
