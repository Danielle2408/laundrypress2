namespace Laundrypress.App.Helpers;
public static class BarresLayout
{
    public static IReadOnlyList<double> CalculerHauteurs(IReadOnlyList<decimal> valeurs,double hauteurMax,decimal maxEchelle)
    {
        if(!double.IsFinite(hauteurMax)||hauteurMax<=0||maxEchelle<=0)return valeurs.Select(_=>0d).ToArray();
        return valeurs.Select(v=>v<=0?0d:(double)Math.Min(1m,v/maxEchelle)*hauteurMax).ToArray();
    }
}
