namespace Laundrypress.App.Helpers;

using Laundrypress.App.Models;

/// <summary>
/// Extensions pour convertir les enums en libellés français affichables.
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Renvoie le libellé français du statut de commande.
    /// </summary>
    public static string Libelle(this StatutCommande statut) => statut switch
    {
        StatutCommande.Recu         => "Reçu",
        StatutCommande.EnTraitement => "En traitement",
        StatutCommande.Pret         => "Prêt",
        StatutCommande.Retire       => "Retiré",
        StatutCommande.Annule       => "Annulé",
        _ => statut.ToString()
    };

    /// <summary>
    /// Renvoie le libellé français du rôle utilisateur.
    /// </summary>
    public static string Libelle(this RoleUtilisateur role) => role switch
    {
        RoleUtilisateur.Admin    => "Administrateur",
        RoleUtilisateur.Caissier => "Caissier",
        RoleUtilisateur.Operateur => "Opérateur",
        _ => role.ToString()
    };

    /// <summary>
    /// Renvoie le libellé français du mode de paiement.
    /// </summary>
    public static string Libelle(this ModePaiement mode) => mode switch
    {
        ModePaiement.Especes     => "Espèces",
        ModePaiement.MobileMoney => "Mobile Money",
        ModePaiement.Carte       => "Carte",
        _ => mode.ToString()
    };

    /// <summary>
    /// Renvoie le libellé français du type d'incident.
    /// </summary>
    public static string Libelle(this TypeIncident type) => type switch
    {
        TypeIncident.Perte   => "Perte",
        TypeIncident.Dommage => "Dommage",
        TypeIncident.Autre   => "Autre",
        _ => type.ToString()
    };
}
