using Laundrypress.App.Models;
namespace Laundrypress.App.Helpers;
public static class PeriodesStats
{
    public static PeriodeStats DepuisPreset(PresetPeriode preset,DateTime aujourdhui)
    {
        var fin=aujourdhui.Date.AddDays(1);var jours=preset==PresetPeriode.SeptJours?7:30;
        return new PeriodeStats(fin.AddDays(-jours),fin);
    }
    public static ResultatPeriodeStats Personnalisee(DateTime debut,DateTime fin,DateTime aujourdhui)
    {
        debut=debut.Date;fin=fin.Date;
        if(fin<debut)return new(false,null,"La date de fin doit être après la date de début");
        if(fin>aujourdhui.Date)fin=aujourdhui.Date;
        if(fin<debut)return new(false,null,"La date de fin doit être après la date de début");
        if((fin-debut).TotalDays>365)return new(false,null,"Période limitée à 366 jours");
        return new(true,new PeriodeStats(debut,fin.AddDays(1)));
    }
}
