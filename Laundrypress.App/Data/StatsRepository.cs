using Dapper;
using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;
namespace Laundrypress.App.Data;
public sealed class StatsRepository : IStatsRepository
{
    private readonly DbConnectionFactory _fabrique;
    public StatsRepository(DbConnectionFactory fabrique)=>_fabrique=fabrique;
    public ResumeDuJourStats ObtenirResumeDuJour(DateTime jour,bool inclureMontants)
    {
        var recette=inclureMontants?"(SELECT COALESCE(SUM(montant),0)::numeric FROM paiement WHERE date_paiement>=CAST(@jour AS timestamp) AND date_paiement<CAST(@fin AS timestamp))":"CAST(NULL AS numeric)";
        var impayesMontant=inclureMontants?"(SELECT COALESCE(SUM(montant_total-montant_paye),0)::numeric FROM commande WHERE statut<>'Annule' AND montant_paye<montant_total)":"CAST(NULL AS numeric)";
        var sql=$@"
SELECT CAST(@jour AS timestamp) AS ""Jour"",
 (SELECT COUNT(*)::integer FROM commande WHERE date_depot>=CAST(@jour AS timestamp) AND date_depot<CAST(@fin AS timestamp) AND statut<>'Annule') AS ""Depots"",
 (SELECT COUNT(*)::integer FROM commande WHERE date_retrait>=CAST(@jour AS timestamp) AND date_retrait<CAST(@fin AS timestamp)) AS ""Retraits"",
 {recette} AS ""Recette"",
 (SELECT COUNT(*)::integer FROM commande WHERE statut IN ('Recu','EnTraitement','Pret') AND date_prevue<now()) AS ""Retards"",
 (SELECT COUNT(*)::integer FROM commande WHERE statut='Pret') AS ""PretsNonRetires"",
 {impayesMontant} AS ""ImpayesMontant"",
 (SELECT COUNT(*)::integer FROM commande WHERE statut<>'Annule' AND montant_paye<montant_total) AS ""ImpayesNombre"";";
        var jourSansFuseau = DateTime.SpecifyKind(jour.Date, DateTimeKind.Unspecified);
        using var c=_fabrique.CreerOuverte();return c.QuerySingle<ResumeDuJourStats>(sql,new{jour=jourSansFuseau,fin=jourSansFuseau.AddDays(1)});
    }
    public IReadOnlyList<RecetteJour> ObtenirRecettesParJour(PeriodeStats p)
    {
        const string sql=@"SELECT date_trunc('day',date_paiement) AS ""Jour"",COALESCE(SUM(montant),0)::numeric AS ""Montant"",COUNT(*)::integer AS ""NombrePaiements"" FROM paiement WHERE date_paiement>=CAST(@debut AS timestamp) AND date_paiement<CAST(@fin AS timestamp) GROUP BY date_trunc('day',date_paiement) ORDER BY 1;";
        using var c=_fabrique.CreerOuverte();return c.Query<RecetteJour>(sql,new{debut=SansFuseau(p.Debut),fin=SansFuseau(p.FinExclue)}).ToList();
    }
    public ResumePeriode ObtenirResumePeriode(PeriodeStats p)
    {
        const string sql=@"SELECT
 (SELECT COALESCE(SUM(montant),0)::numeric FROM paiement WHERE date_paiement>=CAST(@debut AS timestamp) AND date_paiement<CAST(@fin AS timestamp)) AS ""Encaisse"",
 (SELECT COALESCE(SUM(montant_total),0)::numeric FROM commande WHERE date_depot>=CAST(@debut AS timestamp) AND date_depot<CAST(@fin AS timestamp) AND statut<>'Annule') AS ""Facture"",
 (SELECT COUNT(*)::integer FROM commande WHERE date_depot>=CAST(@debut AS timestamp) AND date_depot<CAST(@fin AS timestamp) AND statut<>'Annule') AS ""NombreDepots"",
 (SELECT COALESCE(SUM(montant_total-montant_paye),0)::numeric FROM commande WHERE statut<>'Annule' AND montant_paye<montant_total) AS ""ImpayesMontant"",
 (SELECT COUNT(*)::integer FROM commande WHERE statut<>'Annule' AND montant_paye<montant_total) AS ""ImpayesNombre"";";
        using var c=_fabrique.CreerOuverte();var r=c.QuerySingle<ResumePeriodeSql>(sql,new{debut=SansFuseau(p.Debut),fin=SansFuseau(p.FinExclue)});return new(r.Encaisse,r.Facture,r.NombreDepots,0,r.ImpayesMontant,r.ImpayesNombre);
    }
    private sealed class ResumePeriodeSql { public decimal Encaisse{get;set;} public decimal Facture{get;set;} public int NombreDepots{get;set;} public decimal ImpayesMontant{get;set;} public int ImpayesNombre{get;set;} }
    public IReadOnlyList<TopService> ObtenirTopServices(PeriodeStats p,int limite=5)
    {
        const string sql=@"SELECT s.id AS ""ServiceId"",s.nom AS ""Nom"",SUM(l.quantite)::integer AS ""Quantite"",COALESCE(SUM(l.quantite*l.prix_unitaire),0)::numeric AS ""ChiffreAffaires"" FROM ligne_commande l JOIN commande c ON c.id=l.commande_id JOIN service s ON s.id=l.service_id WHERE c.date_depot>=CAST(@debut AS timestamp) AND c.date_depot<CAST(@fin AS timestamp) AND c.statut<>'Annule' GROUP BY s.id,s.nom ORDER BY ""ChiffreAffaires"" DESC,""Quantite"" DESC LIMIT @limite;";
        using var c=_fabrique.CreerOuverte();return c.Query<TopService>(sql,new{debut=SansFuseau(p.Debut),fin=SansFuseau(p.FinExclue),limite=Math.Clamp(limite,0,100)}).ToList();
    }
    public IReadOnlyList<TopClient> ObtenirTopClients(PeriodeStats p,int limite=5)
    {
        const string sql=@"SELECT cl.id AS ""ClientId"",cl.nom AS ""Nom"",cl.telephone AS ""Telephone"",COUNT(*)::integer AS ""NombreCommandes"",COALESCE(SUM(c.montant_total),0)::numeric AS ""TotalFacture"" FROM commande c JOIN client cl ON cl.id=c.client_id WHERE c.date_depot>=CAST(@debut AS timestamp) AND c.date_depot<CAST(@fin AS timestamp) AND c.statut<>'Annule' GROUP BY cl.id,cl.nom,cl.telephone ORDER BY ""TotalFacture"" DESC LIMIT @limite;";
        using var c=_fabrique.CreerOuverte();return c.Query<TopClient>(sql,new{debut=SansFuseau(p.Debut),fin=SansFuseau(p.FinExclue),limite=Math.Clamp(limite,0,100)}).ToList();
    }
    public IReadOnlyList<RepartitionStatut> ObtenirRepartitionStatuts(PeriodeStats p)
    {
        const string sql=@"SELECT statut AS ""Statut"",COUNT(*)::integer AS ""Nombre"" FROM commande WHERE date_depot>=CAST(@debut AS timestamp) AND date_depot<CAST(@fin AS timestamp) GROUP BY statut;";
        using var c=_fabrique.CreerOuverte();return c.Query<RepartitionStatut>(sql,new{debut=SansFuseau(p.Debut),fin=SansFuseau(p.FinExclue)}).ToList();
    }
    private static DateTime SansFuseau(DateTime valeur) => DateTime.SpecifyKind(valeur, DateTimeKind.Unspecified);
}
