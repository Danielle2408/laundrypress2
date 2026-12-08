using Laundrypress.App.Models;
using Laundrypress.App.Models.Stats;
namespace Laundrypress.App.Helpers;
public static class SeriesJournalieres
{
    public static IReadOnlyList<RecetteJour> RemplirJoursManquants(PeriodeStats periode,IEnumerable<RecetteJour> donnees)
    {
        var parJour=donnees.GroupBy(x=>x.Jour.Date).ToDictionary(g=>g.Key,g=>new RecetteJour(g.Key,g.Sum(x=>x.Montant),g.Sum(x=>x.NombrePaiements)));
        var resultat=new List<RecetteJour>();
        for(var jour=periode.Debut.Date;jour<periode.FinExclue.Date;jour=jour.AddDays(1)) resultat.Add(parJour.GetValueOrDefault(jour,new RecetteJour(jour,0,0)));
        return resultat;
    }
}
