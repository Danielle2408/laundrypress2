namespace Laundrypress.App.Helpers;
public static class CartesDashboard
{
    public static IReadOnlyList<string> CartesVisibles(bool peutVoirRecette)=>peutVoirRecette?["Depots","Retraits","Recette","Retards"]:["Depots","Retraits","Retards"];
}
