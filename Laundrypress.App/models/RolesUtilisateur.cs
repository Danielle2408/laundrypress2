namespace Laundrypress.App.Models;

// Représente les rôles qu'un employé peut avoir dans l'application.
// PostgreSQL conserve le nom du rôle sous forme de texte.
public enum RoleUtilisateur //"enum" liste de choix predefini
{
    Admin,
    Caissier,
    Operateur
}