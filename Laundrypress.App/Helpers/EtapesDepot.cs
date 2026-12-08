namespace Laundrypress.App.Helpers;

public static class EtapesDepot
{
    public static IReadOnlyList<string> Libelles { get; } = ["Client", "Articles", "Récapitulatif"];
    public static double Fraction(int etape) => etape switch { <= 0 => 0d, 1 => 0.5d, _ => 1d };
}
