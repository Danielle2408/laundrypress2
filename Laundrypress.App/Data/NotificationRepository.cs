using Dapper;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

public sealed class NotificationRepository(DbConnectionFactory factory) : INotificationRepository
{
    public int Enregistrer(NotificationClient n)
    {
        const string sql = @"INSERT INTO notification_client(commande_id,client_id,type,canal,statut,detail,utilisateur_id)
VALUES(CAST(@CommandeId AS integer),CAST(@ClientId AS integer),CAST(@Type AS text),CAST(@Canal AS text),CAST(@Statut AS text),CAST(@Detail AS text),CAST(@UtilisateurId AS integer)) RETURNING id;";
        using var c = factory.CreerOuverte(); return c.ExecuteScalar<int>(sql, n);
    }
    public IReadOnlyList<NotificationClient> ObtenirParCommande(int commandeId)
    {
        using var c = factory.CreerOuverte(); return c.Query<NotificationClient>("SELECT id,commande_id AS CommandeId,client_id AS ClientId,type,canal,statut,detail,date_envoi AS DateEnvoi,utilisateur_id AS UtilisateurId FROM notification_client WHERE commande_id=CAST(@id AS integer) ORDER BY date_envoi DESC,id DESC", new { id = commandeId }).AsList();
    }
    public IReadOnlyList<CandidatRappel> ObtenirCandidats()
    {
        const string sql = @"SELECT c.id AS CommandeId,c.client_id AS ClientId,c.numero_ticket AS Ticket,cl.nom AS NomClient,cl.telephone AS Telephone,
cl.accepte_whatsapp AS AccepteWhatsApp,pret.date_changement AS DatePret,
COALESCE(n.nb,0)::integer AS NombreRappels,n.dernier AS DernierRappel,
GREATEST(c.montant_total-c.montant_paye,0)::numeric AS ResteAPayer
FROM commande c JOIN client cl ON cl.id=c.client_id
JOIN LATERAL (SELECT hs.date_changement FROM historique_statut hs WHERE hs.commande_id=c.id AND hs.nouveau_statut='Pret' ORDER BY hs.date_changement DESC,hs.id DESC LIMIT 1) pret ON true
LEFT JOIN LATERAL (SELECT COUNT(*)::integer AS nb,MAX(date_envoi) AS dernier FROM notification_client nc WHERE nc.commande_id=c.id AND nc.type='Rappel' AND nc.statut IN ('Envoye','Prepare')) n ON true
WHERE c.statut='Pret' ORDER BY pret.date_changement,c.id;";
        using var c = factory.CreerOuverte(); return c.Query<CandidatRappel>(sql).AsList();
    }
    public int CompterRappels(int commandeId)
    {
        using var c = factory.CreerOuverte(); return c.ExecuteScalar<int>("SELECT COUNT(*)::integer FROM notification_client WHERE commande_id=CAST(@id AS integer) AND type='Rappel' AND statut IN ('Envoye','Prepare')", new { id = commandeId });
    }
    public DateTime? ObtenirDernierRappel(int commandeId)
    {
        using var c = factory.CreerOuverte(); return c.ExecuteScalar<DateTime?>("SELECT MAX(date_envoi) FROM notification_client WHERE commande_id=CAST(@id AS integer) AND type='Rappel' AND statut IN ('Envoye','Prepare')", new { id = commandeId });
    }
}
