using System;

namespace Laundrypress.App.Models;

//Représente le compte d'un employé enregistré dans le pressing.
public class Utilisateur
{
    public int Id { get; set; }

    public string Nom { get; set; } = string.Empty;// Nom de l'employé, vide à la création de l'objet.

    public string Login { get; set; } = string.Empty;

    public string MotDePasseHash { get; set; } = string.Empty;// ENCAPSULATION : get et set donnent accès au champ interne par une propriété. 
    public RoleUtilisateur Role { get; set; }

    public bool Actif { get; set; }// Indique si le compte est actif.

    public bool DoitChangerMotDePasse { get; set; }

    public DateTime CreeLe { get; set; }// Date et heure de création du compte.
}