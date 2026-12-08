namespace Laundrypress.App.Helpers;

/// <summary>Formatage stable même lorsque l'OS n'a pas les données de culture française.</summary>
public static class FormatDate
{
    private static readonly string[] _jours = ["dim.", "lun.", "mar.", "mer.", "jeu.", "ven.", "sam."];
    private static readonly string[] _mois = ["janv.", "févr.", "mars", "avr.", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc."];
    private static readonly string[] _joursComplets=["dimanche","lundi","mardi","mercredi","jeudi","vendredi","samedi"];
    private static readonly string[] _moisComplets=["janvier","février","mars","avril","mai","juin","juillet","août","septembre","octobre","novembre","décembre"];

    public static string Court(DateTime date) => $"{_jours[(int)date.DayOfWeek]} {date.Day} {_mois[date.Month - 1]}";

    public static string Complet(DateTime date) => FormattableString.Invariant(
        $"{date.Day:00}/{date.Month:00}/{date.Year:0000} à {date.Hour:00}:{date.Minute:00}");
    public static string JourComplet(DateTime date)=>$"{_joursComplets[(int)date.DayOfWeek]} { (date.Day==1?"1er":date.Day.ToString())} {_moisComplets[date.Month-1]} {date.Year}";
}
