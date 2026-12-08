namespace Laundrypress.App.Helpers;

/// <summary>
/// Clés des paramètres du pressing en base de données (table parametre).
/// Centralisées ici pour éviter les chaînes magiques dans le code.
/// </summary>
public static class ClesParametres
{
    public const string NomPressing = "nom_pressing";
    public const string Adresse = "adresse";
    public const string Telephone = "telephone";
    public const string Devise = "devise";
    public const string DelaiStandardJours = "delai_standard_jours";
    public const string DelaiUrgenceJours = "delai_urgence_jours";
    public const string SupplementUrgencePourcent = "supplement_urgence_pourcent";
    public const string SeuilPointsRemise = "seuil_points_remise";
    public const string RemiseFidelitePourcent = "remise_fidelite_pourcent";
    public const string JoursAbandon = "jours_abandon";
}
