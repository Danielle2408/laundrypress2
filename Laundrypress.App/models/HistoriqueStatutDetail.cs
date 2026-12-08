namespace Laundrypress.App.Models;

/// <summary>
/// Entrée d'audit de changement de statut enrichie du nom de l'employé auteur.
/// </summary>
public class HistoriqueStatutDetail : HistoriqueStatut
{
    public string UtilisateurNom { get; set; } = string.Empty;
}
