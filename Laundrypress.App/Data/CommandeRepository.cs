using System.Data.Common;
using System.Text;
using Dapper;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Npgsql;

namespace Laundrypress.App.Data;

/// <summary>
/// Accès Dapper aux tables commande, ligne_commande et historique_statut.
/// Toutes les opérations multi-tables s'exécutent dans une transaction atomique
/// (fournie par l'appelant ou ouverte localement).
/// </summary>
public class CommandeRepository : ICommandeRepository
{
    private readonly DbConnectionFactory _fabrique;

    public CommandeRepository(DbConnectionFactory fabrique)
    {
        _fabrique = fabrique ?? throw new ArgumentNullException(nameof(fabrique));
    }

    public int Creer(
        Commande commande,
        IReadOnlyList<LigneCommande> lignes,
        int utilisateurId,
        DbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(commande);
        ArgumentNullException.ThrowIfNull(lignes);

        return ExecuterDansTransaction(transaction, (connexion, tx) =>
        {
            const string sqlCommande = @"
                INSERT INTO commande (
                    numero_ticket, client_id, utilisateur_id,
                    date_depot, date_prevue, date_retrait,
                    statut, urgent, remise_pourcent,
                    montant_total, montant_paye, remarque)
                VALUES (
                    @NumeroTicket, @ClientId, @UtilisateurId,
                    @DateDepot, @DatePrevue, @DateRetrait,
                    @StatutTexte, @Urgent, @RemisePourcent,
                    @MontantTotal, @MontantPaye, @Remarque)
                RETURNING id;";

            int commandeId;
            try
            {
                commandeId = connexion.ExecuteScalar<int>(sqlCommande, new
                {
                    commande.NumeroTicket,
                    commande.ClientId,
                    UtilisateurId = commande.UtilisateurId > 0 ? commande.UtilisateurId : utilisateurId,
                    commande.DateDepot,
                    commande.DatePrevue,
                    commande.DateRetrait,
                    StatutTexte = commande.Statut.ToString(),
                    commande.Urgent,
                    commande.RemisePourcent,
                    commande.MontantTotal,
                    commande.MontantPaye,
                    commande.Remarque
                }, tx);
            }
            catch (PostgresException ex) when (EstViolationUniciteTicket(ex))
            {
                throw new TicketDejaExistantException(commande.NumeroTicket, ex);
            }

            const string sqlLigne = @"
                INSERT INTO ligne_commande (
                    commande_id, type_vetement_id, service_id,
                    quantite, prix_unitaire, couleur, remarque, photo, libelle_personnalise)
                VALUES (
                    @CommandeId, @TypeVetementId, @ServiceId,
                    @Quantite, @PrixUnitaire, @Couleur, @Remarque, @Photo, @LibellePersonnalise);";

            foreach (var ligne in lignes)
            {
                connexion.Execute(sqlLigne, new
                {
                    CommandeId = commandeId,
                    ligne.TypeVetementId,
                    ligne.ServiceId,
                    ligne.Quantite,
                    ligne.PrixUnitaire,
                    ligne.Couleur,
                    ligne.Remarque,
                    ligne.Photo,
                    ligne.LibellePersonnalise
                }, tx);
            }

            const string sqlHistoriqueInitial = @"
                INSERT INTO historique_statut (
                    commande_id, ancien_statut, nouveau_statut, utilisateur_id, commentaire)
                VALUES (
                    @commandeId, NULL, @nouveauStatut, @utilisateurId, NULL);";

            connexion.Execute(sqlHistoriqueInitial, new
            {
                commandeId,
                nouveauStatut = StatutCommande.Recu.ToString(),
                utilisateurId
            }, tx);

            return commandeId;
        });
    }

    public Commande? ObtenirParId(int id)
    {
        const string sql = @"
            SELECT id, numero_ticket, client_id, utilisateur_id,
                   date_depot, date_prevue, date_retrait,
                   statut, urgent, remise_pourcent,
                   montant_total, montant_paye, remarque
            FROM commande
            WHERE id = @id
            LIMIT 1;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<Commande>(sql, new { id });
    }

    public Commande? ObtenirParTicket(string numeroTicket)
    {
        if (string.IsNullOrWhiteSpace(numeroTicket))
            return null;

        var ticketPropre = numeroTicket.Trim().ToUpperInvariant();

        const string sql = @"
            SELECT id, numero_ticket, client_id, utilisateur_id,
                   date_depot, date_prevue, date_retrait,
                   statut, urgent, remise_pourcent,
                   montant_total, montant_paye, remarque
            FROM commande
            WHERE UPPER(numero_ticket) = @ticket
            LIMIT 1;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.QuerySingleOrDefault<Commande>(sql, new { ticket = ticketPropre });
    }

    public List<CommandeListeItem> Rechercher(
        string? texte,
        StatutCommande? statut,
        bool enRetardSeulement,
        int limite = 200)
    {
        var limiteValide = Math.Max(1, limite);
        var (clauseWhere, parametres) = ConstruireFiltreRecherche(texte, statut, enRetardSeulement);
        parametres.Add("limite", limiteValide);

        var sql = $@"
            SELECT c.id,
                   c.numero_ticket,
                   c.client_id,
                   cl.nom AS client_nom,
                   cl.telephone AS client_telephone,
                   c.date_depot,
                   c.date_prevue,
                   c.date_retrait,
                   c.statut,
                   c.urgent,
                   c.remise_pourcent,
                   c.montant_total,
                   c.montant_paye
            FROM commande c
            INNER JOIN client cl ON cl.id = c.client_id
            {clauseWhere}
            ORDER BY CASE WHEN c.statut IN ('Retire', 'Annule') THEN 1 ELSE 0 END ASC,
                     c.date_prevue ASC,
                     c.id ASC
            LIMIT @limite;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<CommandeListeItem>(sql, parametres).AsList();
    }

    public int CompterRecherche(string? texte, StatutCommande? statut, bool enRetardSeulement)
    {
        var (clauseWhere, parametres) = ConstruireFiltreRecherche(texte, statut, enRetardSeulement);

        var sql = $@"
            SELECT COUNT(*)::int
            FROM commande c
            INNER JOIN client cl ON cl.id = c.client_id
            {clauseWhere};";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>(sql, parametres);
    }

    public Dictionary<StatutCommande, int> CompterParStatut()
    {
        // On garantit la présence des 5 statuts dans le dictionnaire résultat, même à 0
        var resultat = new Dictionary<StatutCommande, int>();
        foreach (var statut in Enum.GetValues<StatutCommande>())
            resultat[statut] = 0;

        const string sql = @"
            SELECT statut, COUNT(*)::int AS nombre
            FROM commande
            GROUP BY statut;";

        using var connexion = _fabrique.CreerOuverte();
        foreach (var ligne in connexion.Query<ComptageStatutRow>(sql))
            resultat[ligne.Statut] = ligne.Nombre;

        return resultat;
    }

    public List<LigneCommandeDetail> ObtenirLignes(int commandeId)
    {
        const string sql = @"
            SELECT l.id,
                   l.commande_id,
                   l.type_vetement_id,
                   COALESCE(NULLIF(l.libelle_personnalise, ''), tv.nom) AS type_vetement_nom,
                   l.service_id,
                   s.nom AS service_nom,
                   l.quantite,
                   l.prix_unitaire,
                   l.couleur,
                   l.remarque,
                   l.photo,
                   l.libelle_personnalise
            FROM ligne_commande l
            INNER JOIN type_vetement tv ON tv.id = l.type_vetement_id
            INNER JOIN service s ON s.id = l.service_id
            WHERE l.commande_id = @commandeId
            ORDER BY l.id ASC;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<LigneCommandeDetail>(sql, new { commandeId }).AsList();
    }

    public List<HistoriqueStatutDetail> ObtenirHistorique(int commandeId)
    {
        const string sql = @"
            SELECT h.id,
                   h.commande_id,
                   h.ancien_statut,
                   h.nouveau_statut,
                   h.date_changement,
                   h.utilisateur_id,
                   u.nom AS utilisateur_nom,
                   h.commentaire
            FROM historique_statut h
            INNER JOIN utilisateur u ON u.id = h.utilisateur_id
            WHERE h.commande_id = @commandeId
            ORDER BY h.date_changement ASC, h.id ASC;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<HistoriqueStatutDetail>(sql, new { commandeId }).AsList();
    }

    public bool ChangerStatut(
        int commandeId,
        StatutCommande ancienStatut,
        StatutCommande nouveauStatut,
        int utilisateurId,
        string? commentaire,
        DateTime? dateRetrait,
        DbTransaction? transaction = null)
    {
        return ExecuterDansTransaction(transaction, (connexion, tx) =>
        {
            // Mise à jour conditionnée par l'ancien statut attendu : évite d'écraser une transition
            // déjà effectuée au même instant depuis un autre poste sur le réseau.
            const string sqlUpdate = @"
                UPDATE commande
                SET statut = @nouveau,
                    date_retrait = COALESCE(CAST(@dateRetrait AS timestamp), date_retrait)
                WHERE id = @id
                  AND statut = @ancien;";

            var modifiees = connexion.Execute(sqlUpdate, new
            {
                id = commandeId,
                nouveau = nouveauStatut.ToString(),
                ancien = ancienStatut.ToString(),
                dateRetrait
            }, tx);

            if (modifiees == 0)
                return false;

            const string sqlHistorique = @"
                INSERT INTO historique_statut (
                    commande_id, ancien_statut, nouveau_statut, utilisateur_id, commentaire)
                VALUES (
                    @commandeId, @ancien, @nouveau, @utilisateurId, @commentaire);";

            connexion.Execute(sqlHistorique, new
            {
                commandeId,
                ancien = ancienStatut.ToString(),
                nouveau = nouveauStatut.ToString(),
                utilisateurId,
                commentaire
            }, tx);

            return true;
        });
    }

    public int ObtenirDernierNumeroTicket(DateTime jour)
    {
        const string sql = @"
            SELECT COALESCE(MAX(RIGHT(numero_ticket, 4)::int), 0)
            FROM commande
            WHERE numero_ticket LIKE @prefixe || '%'
              AND numero_ticket ~ ('^PR-' || @date || '-[0-9]{4}$');";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.ExecuteScalar<int>(sql, new { prefixe = $"PR-{jour:yyyyMMdd}-", date = jour.ToString("yyyyMMdd") });
    }

    public List<CommandeListeItem> ObtenirEnRetard()
    {
        const string sql = @"
            SELECT c.id,
                   c.numero_ticket,
                   c.client_id,
                   cl.nom AS client_nom,
                   cl.telephone AS client_telephone,
                   c.date_depot,
                   c.date_prevue,
                   c.date_retrait,
                   c.statut,
                   c.urgent,
                   c.remise_pourcent,
                   c.montant_total,
                   c.montant_paye
            FROM commande c
            INNER JOIN client cl ON cl.id = c.client_id
            WHERE c.statut IN ('Recu', 'EnTraitement', 'Pret')
              AND c.date_prevue < @maintenant
            ORDER BY c.date_prevue ASC, c.id ASC;";

        using var connexion = _fabrique.CreerOuverte();
        return connexion.Query<CommandeListeItem>(sql, new { maintenant = DateTime.Now }).AsList();
    }

    public List<CommandeListeItem> ObtenirEnCoursLesPlusAnciennes(int limite=5)
    {
        const string sql=@"SELECT c.id,c.numero_ticket,c.client_id,cl.nom AS client_nom,cl.telephone AS client_telephone,c.date_depot,c.date_prevue,c.date_retrait,c.statut,c.urgent,c.remise_pourcent,c.montant_total,c.montant_paye FROM commande c JOIN client cl ON cl.id=c.client_id WHERE c.statut IN ('Recu','EnTraitement','Pret') ORDER BY c.date_depot ASC,c.id ASC LIMIT @limite;";
        using var connexion=_fabrique.CreerOuverte();
        return connexion.Query<CommandeListeItem>(sql,new{limite=Math.Clamp(limite,0,100)}).AsList();
    }

    // ==================== HELPERS PRIVÉS ====================

    private T ExecuterDansTransaction<T>(DbTransaction? transactionExterne, Func<DbConnection, DbTransaction, T> action)
    {
        if (transactionExterne is not null)
        {
            var connexionTx = transactionExterne.Connection
                ?? throw new InvalidOperationException("La transaction fournie n'est associée à aucune connexion.");

            return action(connexionTx, transactionExterne);
        }

        using var connexion = _fabrique.CreerOuverte();

        using var tx = connexion.BeginTransaction();
        var resultat = action(connexion, tx);
        tx.Commit();
        return resultat;
    }

    private static (string ClauseWhere, DynamicParameters Parametres) ConstruireFiltreRecherche(
        string? texte,
        StatutCommande? statut,
        bool enRetardSeulement)
    {
        var parametres = new DynamicParameters();
        var conditions = new StringBuilder();

        if (!string.IsNullOrWhiteSpace(texte))
        {
            var propre = texte.Trim();
            var motifTexte = $"%{SqlLikeHelper.Echapper(propre)}%";
            var chiffres = TelephoneHelper.ExtraireChiffres(propre);
            var avecChiffres = chiffres.Length > 0;
            var motifTelephone = avecChiffres ? $"%{SqlLikeHelper.Echapper(chiffres)}%" : string.Empty;
            var norm = TelephoneHelper.Normaliser(propre);
            var telNormalise = norm.Valide ? norm.Valeur : null;

            conditions.Append(@"
                AND (c.numero_ticket ILIKE @motifTexte ESCAPE '\'
                     OR cl.nom ILIKE @motifTexte ESCAPE '\'
                     OR (@avecChiffres AND cl.telephone LIKE @motifTelephone ESCAPE '\')
                     OR (CAST(@telNormalise AS text) IS NOT NULL AND cl.telephone = CAST(@telNormalise AS text)))");

            parametres.Add("motifTexte", motifTexte);
            parametres.Add("avecChiffres", avecChiffres);
            parametres.Add("motifTelephone", motifTelephone);
            parametres.Add("telNormalise", telNormalise);
        }

        if (statut.HasValue)
        {
            conditions.Append(" AND c.statut = @statut");
            parametres.Add("statut", statut.Value.ToString());
        }

        if (enRetardSeulement)
        {
            conditions.Append(" AND c.statut IN ('Recu', 'EnTraitement', 'Pret') AND c.date_prevue < @maintenant");
            parametres.Add("maintenant", DateTime.Now);
        }

        var clauseWhere = conditions.Length == 0
            ? string.Empty
            : $"WHERE 1 = 1{conditions}";

        return (clauseWhere, parametres);
    }

    private static bool EstViolationUniciteTicket(PostgresException ex)
    {
        return ex.SqlState == PostgresErrorCodes.UniqueViolation &&
               (string.IsNullOrEmpty(ex.ConstraintName) ||
                ex.ConstraintName.Contains("numero_ticket", StringComparison.OrdinalIgnoreCase));
    }

    private sealed class ComptageStatutRow
    {
        public StatutCommande Statut { get; set; }
        public int Nombre { get; set; }
    }
}
