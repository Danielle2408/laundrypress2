namespace Laundrypress.App.Helpers;

/// <summary>Transporte un seul paramètre entre deux écrans sans le conserver ensuite.</summary>
public static class ParametreNavigation
{
    private static object? _valeur;

    public static void Deposer(object valeur) => _valeur = valeur;

    public static T? Consommer<T>()
    {
        var valeur = _valeur;
        _valeur = null;
        return valeur is T resultat ? resultat : default;
    }

    public static object? ConsommerObjet()
    {
        var valeur=_valeur;_valeur=null;return valeur;
    }

    public static void Effacer() => _valeur = null;
}
