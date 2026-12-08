namespace Laundrypress.App.Helpers;

/// <summary>Règles pures de calcul des délais d'abandon.</summary>
public static class RegleAbandon
{
    public static bool EstAbandonnee(DateTime datePret, DateTime maintenant, int jours) =>
        jours >= 0 && maintenant - datePret > TimeSpan.FromDays(jours);

    public static int JoursEcoules(DateTime datePret, DateTime maintenant) =>
        Math.Max(0, (int)Math.Floor((maintenant - datePret).TotalDays));
}
