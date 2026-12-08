using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;
namespace Laundrypress.App.Data;
public interface IStatsRepository
{
    ResumeDuJourStats ObtenirResumeDuJour(DateTime jour,bool inclureMontants);
    IReadOnlyList<RecetteJour> ObtenirRecettesParJour(PeriodeStats periode);
    ResumePeriode ObtenirResumePeriode(PeriodeStats periode);
    IReadOnlyList<TopService> ObtenirTopServices(PeriodeStats periode,int limite=5);
    IReadOnlyList<TopClient> ObtenirTopClients(PeriodeStats periode,int limite=5);
    IReadOnlyList<RepartitionStatut> ObtenirRepartitionStatuts(PeriodeStats periode);
}
