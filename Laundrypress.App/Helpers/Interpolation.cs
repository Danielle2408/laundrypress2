namespace Laundrypress.App.Helpers;

public static class Interpolation
{
    public static decimal Interpoler(decimal debut, decimal fin, decimal t)
    {
        var progression = Math.Clamp(t, 0m, 1m);
        return debut + (fin - debut) * progression;
    }
}
