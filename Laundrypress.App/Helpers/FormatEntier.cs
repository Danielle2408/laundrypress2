namespace Laundrypress.App.Helpers;
public static class FormatEntier
{
    public static string Formater(decimal valeur)
    {
        var arrondi=Math.Round(valeur,0,MidpointRounding.AwayFromZero);
        return arrondi.ToString("#,0",System.Globalization.CultureInfo.InvariantCulture).Replace(",", "\u00A0");
    }
}
