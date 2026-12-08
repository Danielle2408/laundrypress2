namespace Laundrypress.App.Helpers;

public static class NavigationDate
{
    public static DateTime Precedent(DateTime jour) => jour.Date.AddDays(-1);
    public static DateTime Suivant(DateTime jour, DateTime aujourdhui) =>
        jour.Date >= aujourdhui.Date ? aujourdhui.Date : jour.Date.AddDays(1);
    public static bool EstAujourdhui(DateTime jour, DateTime aujourdhui) => jour.Date == aujourdhui.Date;
    public static DateTime Limiter(DateTime jour, DateTime aujourdhui) =>
        jour.Date > aujourdhui.Date ? aujourdhui.Date : jour.Date;
}
