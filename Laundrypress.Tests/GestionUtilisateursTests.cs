using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.Tests;

public class GestionUtilisateursTests
{
    [Theory]
    [InlineData("abc", false)]
    [InlineData("abcdefgh", false)]
    [InlineData("abcd1234", true)]
    public void RegleMotDePasse_ExigeHuitCaracteresLettreEtChiffre(string valeur,bool valide)
        => Assert.Equal(valide,RegleMotDePasse.Valider(valeur) is null);

    [Fact]
    public void GenerateurMotDePasse_EstDeterministeEtRespecteLesRegles()
    {
        var index=0;
        var a=GenerateurMotDePasse.Generer(12,max=>((index++)*7)%max);
        index=0;
        var b=GenerateurMotDePasse.Generer(12,max=>((index++)*7)%max);
        Assert.Equal(a,b); Assert.Equal(12,a.Length); Assert.Contains(a,char.IsLetter); Assert.Contains(a,char.IsDigit);
        Assert.DoesNotContain(a,c=>"O0Il1".Contains(c));
    }

    [Fact]
    public void ReglesUtilisateurs_ProtegeDernierAdminEtComptePropre()
    {
        var courant=new Utilisateur{Id=1,Role=RoleUtilisateur.Admin,Actif=true};
        var dernier=ReglesUtilisateurs.Evaluer(courant,courant,1);
        Assert.False(dernier.PeutDesactiver); Assert.False(dernier.PeutChangerRole); Assert.False(dernier.PeutReinitialiserMotDePasse);
        var autre=ReglesUtilisateurs.Evaluer(new Utilisateur{Id=2,Role=RoleUtilisateur.Admin,Actif=true},courant,1);
        Assert.False(autre.PeutDesactiver); Assert.Equal(ReglesUtilisateurs.RaisonDernierAdmin,autre.RaisonDesactiver);
    }

    [Fact]
    public void GardeSession_NeDeconnectePasSurErreurDeLectureEtActualiseLesDroits()
    {
        var u=new Utilisateur{Id=1,Nom="A",Role=RoleUtilisateur.Admin,Actif=true};
        Assert.Equal(TypeDecisionGarde.Aucune,GardeSession.Evaluer(u,null,false).Type);
        Assert.Equal(TypeDecisionGarde.MettreAJour,GardeSession.Evaluer(u,new Utilisateur{Id=1,Nom="B",Role=RoleUtilisateur.Operateur,Actif=true},true).Type);
        Assert.Equal(TypeDecisionGarde.Deconnecter,GardeSession.Evaluer(u,new Utilisateur{Id=1,Actif=false},true).Type);
    }
}
