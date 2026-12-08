namespace Laundrypress.App.Helpers;
public static class Salutation
{
    public static string Pour(DateTime heure)=>heure.Hour is >=5 and <18?"Bonjour":"Bonsoir";
    public static string PremierPrenom(string? nom)
    {
        var premier=nom?.Trim().Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return string.IsNullOrEmpty(premier)?string.Empty:char.ToUpperInvariant(premier[0])+premier[1..];
    }
}
