namespace Laundrypress.App.Models;

/// <summary>
/// Statut d'une commande dans le workflow du pressing.
/// Stocké en TEXTE dans la base (monEnum.ToString()).
/// </summary>
public enum StatutCommande
{
    Recu,
    EnTraitement,
    Pret,
    Retire,
    Annule
}
