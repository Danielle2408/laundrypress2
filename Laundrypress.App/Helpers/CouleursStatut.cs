using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Fournit les codes hexadécimaux de la palette pour les statuts de commande.
/// Volontairement sans dépendance WPF afin de rester testable unitairement.
/// </summary>
public static class CouleursStatut
{
    public const string CouleurRecu = "#3B82F6";
    public const string CouleurEnTraitement = "#F59E0B";
    public const string CouleurPret = "#2E9E5B";
    public const string CouleurRetire = "#6B7280";
    public const string CouleurAnnule = "#D64545";

    /// <summary>
    /// Couleur d'alerte utilisée pour le badge "En retard" (identique au danger).
    /// </summary>
    public const string CouleurEnRetard = "#D64545";

    /// <summary>
    /// Retourne le code hexadécimal associé au statut de la commande.
    /// </summary>
    public static string PourStatut(StatutCommande statut) => statut switch
    {
        StatutCommande.Recu         => CouleurRecu,
        StatutCommande.EnTraitement => CouleurEnTraitement,
        StatutCommande.Pret         => CouleurPret,
        StatutCommande.Retire       => CouleurRetire,
        StatutCommande.Annule       => CouleurAnnule,
        _ => CouleurRetire
    };

    /// <summary>Teinte de texte lisible associée au badge clair du statut.</summary>
    public static string PourTexte(StatutCommande statut) => statut switch
    {
        StatutCommande.Recu => "#1E4A8A",
        StatutCommande.EnTraitement => "#754000",
        StatutCommande.Pret => "#176138",
        StatutCommande.Annule => "#8C2626",
        _ => "#4B5563"
    };

    /// <summary>Renforce l'indicateur ambre pour qu'il reste distinct sur un fond clair.</summary>
    public static string PourIndicateur(StatutCommande statut) => statut switch
    {
        StatutCommande.EnTraitement => "#8A4B00",
        _ => PourStatut(statut)
    };
}
