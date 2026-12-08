namespace Laundrypress.App.Helpers;
public static class Pourcentages
{
    public static IReadOnlyList<int> Repartir(IReadOnlyList<int> valeurs)
    {
        if(valeurs.Count==0)return [];
        var total=valeurs.Where(x=>x>0).Sum(x=>(long)x);if(total==0)return valeurs.Select(_=>0).ToArray();
        var brut=valeurs.Select(x=>Math.Max(0,x)*100d/total).ToArray();var entiers=brut.Select(Math.Floor).Select(x=>(int)x).ToArray();var reste=100-entiers.Sum();
        foreach(var i in Enumerable.Range(0,valeurs.Count).OrderByDescending(i=>brut[i]-entiers[i]).Take(reste))entiers[i]++;
        return entiers;
    }
}
