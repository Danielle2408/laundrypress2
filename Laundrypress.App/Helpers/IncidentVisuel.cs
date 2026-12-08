using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

/// <summary>Associe les incidents à des libellés, icônes et couleurs du design system.</summary>
public static class IncidentVisuel
{
    public static (string Libelle, string CleIcone, string CleCouleur) PourType(TypeIncident type) => type switch
    {
        TypeIncident.Perte => ("Perte", "IconeErreur", "BrosseTexteDangerAccessible"),
        TypeIncident.Dommage => ("Dommage", "IconeIncidents", "BrosseTexteAccentAccessible"),
        TypeIncident.Autre => ("Autre", "IconeInfo", "BrosseTexteDiscretAccessible"),
        _ => ("Inconnu", "IconeInfo", "BrosseTexteDiscretAccessible")
    };

    public static (string Libelle, string CleCouleur) PourEtat(bool resolu) =>
        resolu ? ("Résolu", "BrosseTexteSuccesAccessible") : ("Ouvert", "BrosseTexteDangerAccessible");
}
