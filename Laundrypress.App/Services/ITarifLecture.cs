namespace Laundrypress.App.Services;

/// <summary>
/// Contrat minimal de lecture des tarifs destiné au dépôt et aux commandes,
/// évitant à CommandeService de dépendre de l'ensemble de l'administration des tarifs.
/// </summary>
public interface ITarifLecture
{
    /// <summary>
    /// Renvoie le prix unitaire applicable lors d'un dépôt, ou null si le service
    /// est désactivé ou non proposé pour ce type de vêtement.
    /// </summary>
    decimal? ObtenirPrixPourDepot(int serviceId, int typeVetementId);
}
