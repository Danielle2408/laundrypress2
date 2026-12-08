using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

public interface INotificationRepository
{
    int Enregistrer(NotificationClient notification);
    IReadOnlyList<NotificationClient> ObtenirParCommande(int commandeId);
    IReadOnlyList<CandidatRappel> ObtenirCandidats();
    int CompterRappels(int commandeId);
    DateTime? ObtenirDernierRappel(int commandeId);
}
