using System; // Donne accès au type DateTime.

namespace Laundrypress.App.Models;

public sealed class UtilisateurListeItem // Représente un compte tel qu'il est affiché dans la liste des utilisateurs.
{
    public int Id { get; set; } // Identifiant du compte en base de données.
    public string Nom { get; set; } = string.Empty; // Nom affiché de l'employé, vide par défaut.
    public string Login { get; set; } = string.Empty; // Identifiant de connexion affiché dans la liste.
    public RoleUtilisateur Role { get; set; } // Rôle attribué au compte.
    public bool Actif { get; set; } // Indique si le compte est actif.
    public bool DoitChangerMotDePasse { get; set; } // Indique si un changement de mot de passe est obligatoire.
    public DateTime CreeLe { get; set; } // Date et heure de création du compte.
}