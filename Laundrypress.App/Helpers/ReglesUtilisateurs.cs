using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

/// <summary>Règles pures de protection des comptes et de l'accès administrateur.</summary>
public static class ReglesUtilisateurs
{
    public const string RaisonComptePropre = "Vous ne pouvez pas modifier votre propre compte ici";
    public const string RaisonDernierAdmin = "Au moins un administrateur actif est nécessaire";
    public const string RaisonMotDePassePropre = "Utilisez « Changer mon mot de passe »";

    public static EvaluationUtilisateur Evaluer(Utilisateur cible, Utilisateur courant, int nombreAdminsActifs)
    {
        ArgumentNullException.ThrowIfNull(cible);
        ArgumentNullException.ThrowIfNull(courant);
        var sonCompte = cible.Id == courant.Id;
        var dernierAdminActif = cible.Actif && cible.Role == RoleUtilisateur.Admin && nombreAdminsActifs <= 1;
        var raisonAuto = sonCompte ? RaisonComptePropre : null;
        var raisonAdmin = !sonCompte && dernierAdminActif ? RaisonDernierAdmin : null;
        var raisonRole = sonCompte ? RaisonComptePropre : raisonAdmin;
        var raisonDesactivation = sonCompte ? RaisonComptePropre : raisonAdmin;
        var raisonReinitialisation = sonCompte ? RaisonMotDePassePropre : null;
        return new EvaluationUtilisateur(
            PeutDesactiver: cible.Actif && raisonDesactivation is null,
            PeutReactiver: !cible.Actif,
            PeutChangerRole: raisonRole is null,
            PeutReinitialiserMotDePasse: raisonReinitialisation is null,
            RaisonDesactiver: cible.Actif ? raisonDesactivation : "Ce compte est déjà désactivé",
            RaisonReactiver: !cible.Actif ? null : "Ce compte est déjà actif",
            RaisonChangerRole: raisonRole,
            RaisonReinitialiserMotDePasse: raisonReinitialisation);
    }
}
