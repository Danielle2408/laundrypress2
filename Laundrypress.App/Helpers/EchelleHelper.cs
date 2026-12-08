using Laundrypress.App.Models;
namespace Laundrypress.App.Helpers;
public static class EchelleHelper
{
    public static EchelleStats CalculerGraduations(decimal valeurMax,int nombreMax=5)
    {
        nombreMax=Math.Max(1,nombreMax);
        if(valeurMax<=0)return new(1000,200,Enumerable.Range(1,Math.Min(nombreMax,5)).Select(i=>i*200m).ToArray());
        var puissance=(decimal)Math.Pow(10,Math.Floor(Math.Log10((double)valeurMax)));
        decimal[] facteurs=[1m,2m,2.5m,5m,10m];
        var facteur=facteurs.First(x=>x*puissance>=valeurMax);
        var maximum=facteur*puissance;
        // On conserve exactement le nombre de repères demandé et on inclut toujours le maximum.
        var pas=maximum/nombreMax;
        var liste=Enumerable.Range(1,nombreMax).Select(i=>pas*i).ToArray();
        return new(maximum,pas,liste);
    }
}
