using Laundrypress.App.Models;
using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

/// <summary>
/// Tests des enums : vérifie que ToString() renvoie la valeur attendue
/// (car c'est cette valeur texte qui est stockée en base).
/// </summary>
public class EnumTests
{
    [Theory]
    [InlineData(StatutCommande.Recu, "Recu")]
    [InlineData(StatutCommande.EnTraitement, "EnTraitement")]
    [InlineData(StatutCommande.Pret, "Pret")]
    [InlineData(StatutCommande.Retire, "Retire")]
    [InlineData(StatutCommande.Annule, "Annule")]
    public void StatutCommande_ToString_RenvoieValeurAttendue(StatutCommande statut, string attendu)
    {
        Assert.Equal(attendu, statut.ToString());
    }

    [Theory]
    [InlineData(RoleUtilisateur.Admin, "Admin")]
    [InlineData(RoleUtilisateur.Caissier, "Caissier")]
    [InlineData(RoleUtilisateur.Operateur, "Operateur")]
    public void RoleUtilisateur_ToString_RenvoieValeurAttendue(RoleUtilisateur role, string attendu)
    {
        Assert.Equal(attendu, role.ToString());
    }

    [Theory]
    [InlineData(ModePaiement.Especes, "Especes")]
    [InlineData(ModePaiement.MobileMoney, "MobileMoney")]
    [InlineData(ModePaiement.Carte, "Carte")]
    public void ModePaiement_ToString_RenvoieValeurAttendue(ModePaiement mode, string attendu)
    {
        Assert.Equal(attendu, mode.ToString());
    }

    [Theory]
    [InlineData(TypeIncident.Perte, "Perte")]
    [InlineData(TypeIncident.Dommage, "Dommage")]
    [InlineData(TypeIncident.Autre, "Autre")]
    public void TypeIncident_ToString_RenvoieValeurAttendue(TypeIncident type, string attendu)
    {
        Assert.Equal(attendu, type.ToString());
    }

    [Theory]
    [InlineData(StatutCommande.Recu, "Reçu")]
    [InlineData(StatutCommande.EnTraitement, "En traitement")]
    [InlineData(StatutCommande.Pret, "Prêt")]
    [InlineData(StatutCommande.Retire, "Retiré")]
    [InlineData(StatutCommande.Annule, "Annulé")]
    public void StatutCommande_Libelle_RenvoieLibelleFrancais(StatutCommande statut, string attendu)
    {
        Assert.Equal(attendu, statut.Libelle());
    }

    [Theory]
    [InlineData(RoleUtilisateur.Admin, "Administrateur")]
    [InlineData(RoleUtilisateur.Caissier, "Caissier")]
    [InlineData(RoleUtilisateur.Operateur, "Opérateur")]
    public void RoleUtilisateur_Libelle_RenvoieLibelleFrancais(RoleUtilisateur role, string attendu)
    {
        Assert.Equal(attendu, role.Libelle());
    }

    [Theory]
    [InlineData(ModePaiement.Especes, "Espèces")]
    [InlineData(ModePaiement.MobileMoney, "Mobile Money")]
    [InlineData(ModePaiement.Carte, "Carte")]
    public void ModePaiement_Libelle_RenvoieLibelleFrancais(ModePaiement mode, string attendu)
    {
        Assert.Equal(attendu, mode.Libelle());
    }

    [Theory]
    [InlineData(TypeIncident.Perte, "Perte")]
    [InlineData(TypeIncident.Dommage, "Dommage")]
    [InlineData(TypeIncident.Autre, "Autre")]
    public void TypeIncident_Libelle_RenvoieLibelleFrancais(TypeIncident type, string attendu)
    {
        Assert.Equal(attendu, type.Libelle());
    }
}
