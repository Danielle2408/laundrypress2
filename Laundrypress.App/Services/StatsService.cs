using System.Globalization;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;

namespace Laundrypress.App.Services;

public sealed record ResultatStats<T>(bool Succes,string Message,T? Valeur=null) where T:class;

public sealed class StatsService
{
    private readonly IStatsRepository _depot; private readonly Func<bool> _autorise; private readonly Func<bool> _peutVoirRecette; private readonly IContexteUtilisateur _contexte; private readonly Func<DateTime> _horloge;
    public StatsService(IStatsRepository depot,Func<bool> autorise,IContexteUtilisateur contexte,Func<bool> peutVoirRecette,Func<DateTime>? horloge=null){_depot=depot;_autorise=autorise;_contexte=contexte;_peutVoirRecette=peutVoirRecette;_horloge=horloge??(()=>DateTime.Now);}
    public async Task<ResultatStats<ResumeDuJourStats>> ObtenirResumeDuJourAsync(DateTime jour)
    {
        if(_contexte.UtilisateurCourant is null)return new(false,"Vous devez être connecté.");
        try
        {
            var inclure=_peutVoirRecette();
            return new(true,"",await Task.Run(()=>_depot.ObtenirResumeDuJour(jour.Date,inclure)));
        }
        catch(Exception ex){Journal.Erreur("Lecture des statistiques du jour impossible",ex);return new(false,ErreurBaseHelper.Message(ex));}
    }
    public async Task<ResultatStats<StatsPeriode>> ObtenirStatsPeriodeAsync(PeriodeStats periode)
    {
        if(!_autorise())return new(false,"Accès refusé");
        if(periode.Debut.Date>=periode.FinExclue.Date)return new(false,"La date de fin doit être après la date de début");
        if((periode.FinExclue.Date-periode.Debut.Date).TotalDays>366)return new(false,"Période limitée à 366 jours");
        try
        {
            return await Task.Run(()=>
            {
                var resume=_depot.ObtenirResumePeriode(periode);
                var recettes=SeriesJournalieres.RemplirJoursManquants(periode,_depot.ObtenirRecettesParJour(periode));
                resume=resume with { PanierMoyen=resume.NombreDepots==0?0:resume.Facture/resume.NombreDepots };
                var repartition=_depot.ObtenirRepartitionStatuts(periode).ToDictionary(x=>x.Statut,x=>x.Nombre);
                var statuts=Enum.GetValues<StatutCommande>().Select(s=>new RepartitionStatut(s,repartition.GetValueOrDefault(s))).ToArray();
                var stats=new StatsPeriode(periode,resume,recettes,
                    _depot.ObtenirTopServices(periode,5).OrderByDescending(x=>x.ChiffreAffaires).Take(5).ToArray(),
                    _depot.ObtenirTopClients(periode,5).OrderByDescending(x=>x.TotalFacture).Take(5).ToArray(),statuts);
                return new ResultatStats<StatsPeriode>(true,"",stats);
            });
        }
        catch(Exception ex){Journal.Erreur("Lecture des statistiques de période impossible",ex);return new(false,ErreurBaseHelper.Message(ex));}
    }
    public Task<ResultatOperation> ExporterRecettesCsvAsync(StatsPeriode stats,string chemin)
    {
        if (!_autorise()) return Task.FromResult(new ResultatOperation(false,"Accès refusé"));
        if (stats is null) return Task.FromResult(new ResultatOperation(false,"Aucune statistique à exporter."));
        if (string.IsNullOrWhiteSpace(chemin)) return Task.FromResult(new ResultatOperation(false,"Choisissez un emplacement pour le fichier CSV."));
        try
        {
            if (stats.Periode.Debut.Date >= stats.Periode.FinExclue.Date
                || (stats.Periode.FinExclue.Date - stats.Periode.Debut.Date).TotalDays > 366)
                return Task.FromResult(new ResultatOperation(false,"La période des statistiques n'est pas valide."));
            var contenu="Date;Recette;Paiements\r\n"+string.Join("\r\n",stats.Recettes.Select(r=>$"{r.Jour:dd/MM/yyyy};{r.Montant.ToString("0",CultureInfo.InvariantCulture)};{r.NombrePaiements}"));
            ExportCsvHelper.Ecrire(chemin,contenu);return Task.FromResult(new ResultatOperation(true,"Export CSV enregistré."));
        }
        catch(Exception ex){Journal.Erreur("Export CSV des recettes impossible",ex);return Task.FromResult(new ResultatOperation(false,"Impossible d'écrire le fichier CSV. Vérifiez le chemin et les droits d'accès."));}
    }
}
