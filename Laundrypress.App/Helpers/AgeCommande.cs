namespace Laundrypress.App.Helpers;
public static class AgeCommande
{
    public static string Libelle(DateTime depot,DateTime maintenant)
    {
        var jours=Math.Max(0,(maintenant.Date-depot.Date).Days);return jours switch{0=>"aujourd'hui",1=>"hier",_=>$"il y a {jours} jours"};
    }
}
