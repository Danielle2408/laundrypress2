using System.Data.Common;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

public interface IPaiementRepository
{
    ResultatEnregistrementPaiement? Enregistrer(Paiement paiement, DbTransaction? transaction = null);
    List<PaiementDetail> ObtenirParCommande(int commandeId);
    PaiementDetail? ObtenirParId(int paiementId);
    List<PaiementDetail> ObtenirParJour(DateTime jour);
    List<CommandeListeItem> ObtenirCommandesImpayees();
}
