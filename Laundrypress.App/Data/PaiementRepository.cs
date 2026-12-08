using System.Data.Common;
using Dapper;
using Laundrypress.App.Models;

namespace Laundrypress.App.Data;

public sealed class PaiementRepository : IPaiementRepository
{
    private readonly DbConnectionFactory _fabrique;
    public PaiementRepository(DbConnectionFactory fabrique) => _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));

    public ResultatEnregistrementPaiement? Enregistrer(Paiement paiement, DbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(paiement);
        if (paiement.Montant <= 0 || decimal.Truncate(paiement.Montant) != paiement.Montant)
            throw new ArgumentOutOfRangeException(nameof(paiement), "Le montant doit être un entier positif.");

        return Executer(transaction, (connexion, tx) =>
        {
            const string update = @"UPDATE commande SET montant_paye = montant_paye + @Montant
                WHERE id = @CommandeId AND statut <> 'Annule'
                  AND montant_paye + @Montant <= montant_total
                RETURNING montant_paye;";
            var nouveauMontant = connexion.QuerySingleOrDefault<decimal?>(update, paiement, tx);
            if (!nouveauMontant.HasValue) return null;
            const string insert = @"INSERT INTO paiement (commande_id, montant, mode, date_paiement, utilisateur_id)
                VALUES (@CommandeId, @Montant, @Mode, @DatePaiement, @UtilisateurId) RETURNING id;";
            var id = connexion.ExecuteScalar<int>(insert, new
            {
                paiement.CommandeId, paiement.Montant, Mode = paiement.Mode.ToString(),
                paiement.DatePaiement, paiement.UtilisateurId
            }, tx);
            return new ResultatEnregistrementPaiement(id, nouveauMontant.Value);
        });
    }

    public List<PaiementDetail> ObtenirParCommande(int commandeId)
    {
        const string sql = @"SELECT p.id, p.commande_id AS CommandeId, p.montant, p.mode, p.date_paiement AS DatePaiement,
            p.utilisateur_id AS UtilisateurId, c.numero_ticket AS NumeroTicket, cl.nom AS ClientNom, u.nom AS UtilisateurNom
            FROM paiement p JOIN commande c ON c.id=p.commande_id JOIN client cl ON cl.id=c.client_id
            JOIN utilisateur u ON u.id=p.utilisateur_id WHERE p.commande_id=@commandeId ORDER BY p.date_paiement, p.id;";
        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<PaiementDetail>(sql, new { commandeId }).AsList();
    }

    public PaiementDetail? ObtenirParId(int paiementId)
    {
        const string sql = @"SELECT p.id, p.commande_id AS CommandeId, p.montant, p.mode, p.date_paiement AS DatePaiement,
            p.utilisateur_id AS UtilisateurId, c.numero_ticket AS NumeroTicket, cl.nom AS ClientNom, u.nom AS UtilisateurNom
            FROM paiement p JOIN commande c ON c.id=p.commande_id JOIN client cl ON cl.id=c.client_id
            JOIN utilisateur u ON u.id=p.utilisateur_id WHERE p.id=@paiementId;";
        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<PaiementDetail>(sql, new { paiementId });
    }

    public List<PaiementDetail> ObtenirParJour(DateTime jour)
    {
        const string sql = @"SELECT p.id, p.commande_id AS CommandeId, p.montant, p.mode, p.date_paiement AS DatePaiement,
            p.utilisateur_id AS UtilisateurId, c.numero_ticket AS NumeroTicket, cl.nom AS ClientNom, u.nom AS UtilisateurNom
            FROM paiement p JOIN commande c ON c.id=p.commande_id JOIN client cl ON cl.id=c.client_id
            JOIN utilisateur u ON u.id=p.utilisateur_id WHERE p.date_paiement >= @debut AND p.date_paiement < @fin
            ORDER BY p.date_paiement, p.id;";
        using var connexion = _fabrique.CreerOuverte();
        var debut = DateTime.SpecifyKind(jour.Date, DateTimeKind.Unspecified);
        return connexion.Query<PaiementDetail>(sql, new { debut, fin = debut.AddDays(1) }).AsList();
    }

    public List<CommandeListeItem> ObtenirCommandesImpayees()
    {
        const string sql = @"SELECT c.id, c.numero_ticket AS NumeroTicket, c.client_id AS ClientId, cl.nom AS ClientNom,
            cl.telephone AS ClientTelephone, c.date_depot AS DateDepot, c.date_prevue AS DatePrevue,
            c.date_retrait AS DateRetrait, c.statut, c.urgent, c.remise_pourcent AS RemisePourcent,
            c.montant_total AS MontantTotal, c.montant_paye AS MontantPaye
            FROM commande c JOIN client cl ON cl.id=c.client_id
            WHERE c.statut <> 'Annule' AND c.montant_paye < c.montant_total ORDER BY c.date_prevue, c.id;";
        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<CommandeListeItem>(sql).AsList();
    }

    private T Executer<T>(DbTransaction? transaction, Func<DbConnection, DbTransaction?, T> action)
    {
        if (transaction is not null)
        {
            var connexionTransaction = transaction.Connection ?? throw new InvalidOperationException("Transaction sans connexion associée.");
            return action(connexionTransaction, transaction);
        }
        using var connexion = _fabrique.CreerOuverte();

        using var tx = connexion.BeginTransaction();
        try { var resultat = action(connexion, tx); tx.Commit(); return resultat; }
        catch { tx.Rollback(); throw; }
    }
}
