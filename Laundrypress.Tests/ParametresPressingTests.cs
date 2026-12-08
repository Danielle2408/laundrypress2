using Laundrypress.App.Models;

namespace Laundrypress.Tests;

/// <summary>
/// Tests du modèle ParametresPressing : valeurs par défaut et validation.
/// Aucune dépendance à PostgreSQL ni à WPF.
/// </summary>
public class ParametresPressingTests
{
    // ==================== VALEURS PAR DÉFAUT (SECTION 4.8) ====================

    [Fact]
    public void ValeursParDefaut_ConformesAuCahierDesCharges()
    {
        var p = new ParametresPressing();

        Assert.Equal("Laundrypress", p.NomPressing);
        Assert.Equal("Yaoundé, Cameroun", p.Adresse);
        Assert.Equal("+237 600 000 000", p.Telephone);
        Assert.Equal("FCFA", p.Devise);
        Assert.Equal(3, p.DelaiStandardJours);
        Assert.Equal(1, p.DelaiUrgenceJours);
        Assert.Equal(30, p.SupplementUrgencePourcent);
        Assert.Equal(50, p.SeuilPointsRemise);
        Assert.Equal(10, p.RemiseFidelitePourcent);
        Assert.Equal(30, p.JoursAbandon);
    }

    // ==================== VALIDATION : CAS NOMINAL ====================

    [Fact]
    public void Valider_ValeursParDefaut_AucuneErreur()
    {
        var erreurs = new ParametresPressing().Valider();
        Assert.Empty(erreurs);
    }

    [Fact]
    public void Valider_ModeleMessageInconnu_ErreurLisible()
    {
        var p=new ParametresPressing{ModeleMessageRappel="Bonjour {inconnu}"};
        var erreurs=p.Valider();
        Assert.Contains(nameof(ParametresPressing.ModeleMessageRappel),erreurs.Keys);
        Assert.Contains("inconnu",erreurs[nameof(ParametresPressing.ModeleMessageRappel)]);
    }

    [Fact]
    public void Valider_ModeleMessageDepassant500Caracteres_Erreur()
    {
        var p=new ParametresPressing{ModeleMessageRecu=new string('x',501)};
        Assert.Contains(nameof(ParametresPressing.ModeleMessageRecu),p.Valider().Keys);
    }

    [Theory]
    [InlineData(0,3,3,nameof(ParametresPressing.RappelApresJours))] [InlineData(61,3,3,nameof(ParametresPressing.RappelApresJours))] [InlineData(2,0,3,nameof(ParametresPressing.RappelIntervalleJours))] [InlineData(2,31,3,nameof(ParametresPressing.RappelIntervalleJours))] [InlineData(2,3,0,nameof(ParametresPressing.RappelMax))] [InlineData(2,3,11,nameof(ParametresPressing.RappelMax))]
    public void Valider_ReglesRappelHorsBornes_Erreur(int apres,int intervalle,int max,string champ)
    {
        var p=new ParametresPressing{RappelApresJours=apres,RappelIntervalleJours=intervalle,RappelMax=max};
        var erreurs=p.Valider();
        Assert.Contains(champ,erreurs.Keys);
    }

    // ==================== VALIDATION : CHAMPS TEXTUELS ====================

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Valider_NomPressingVide_Erreur(string? nom)
    {
        var p = new ParametresPressing { NomPressing = nom! };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.NomPressing), erreurs.Keys);
    }

    [Fact]
    public void Valider_NomPressing61Caracteres_Erreur()
    {
        var p = new ParametresPressing { NomPressing = new string('A', 61) };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.NomPressing), erreurs.Keys);
    }

    [Fact]
    public void Valider_NomPressing60Caracteres_Valide()
    {
        var p = new ParametresPressing { NomPressing = new string('A', 60) };
        var erreurs = p.Valider();
        Assert.DoesNotContain(nameof(ParametresPressing.NomPressing), erreurs.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Valider_AdresseVide_Erreur(string adresse)
    {
        var p = new ParametresPressing { Adresse = adresse };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.Adresse), erreurs.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Valider_TelephoneVide_Erreur(string telephone)
    {
        var p = new ParametresPressing { Telephone = telephone };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.Telephone), erreurs.Keys);
    }

    [Fact]
    public void Valider_TelephoneAvecLettres_Erreur()
    {
        var p = new ParametresPressing { Telephone = "+237 abc 000" };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.Telephone), erreurs.Keys);
    }

    [Fact]
    public void Valider_TelephoneAvecParentheses_Valide()
    {
        var p = new ParametresPressing { Telephone = "+237 (600) 000-000" };
        var erreurs = p.Valider();
        Assert.DoesNotContain(nameof(ParametresPressing.Telephone), erreurs.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Valider_DeviseVide_Erreur(string devise)
    {
        var p = new ParametresPressing { Devise = devise };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.Devise), erreurs.Keys);
    }

    // ==================== VALIDATION : CHAMPS NUMÉRIQUES ====================

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(61)]
    public void Valider_DelaiStandardHorsLimites_Erreur(int jours)
    {
        var p = new ParametresPressing { DelaiStandardJours = jours };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.DelaiStandardJours), erreurs.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(61)]
    public void Valider_DelaiUrgenceHorsLimites_Erreur(int jours)
    {
        var p = new ParametresPressing { DelaiUrgenceJours = jours, DelaiStandardJours = 60 };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.DelaiUrgenceJours), erreurs.Keys);
    }

    [Fact]
    public void Valider_DelaiUrgenceSuperieurAuStandard_Erreur()
    {
        var p = new ParametresPressing { DelaiStandardJours = 3, DelaiUrgenceJours = 5 };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.DelaiUrgenceJours), erreurs.Keys);
    }

    [Fact]
    public void Valider_DelaiUrgenceEgalAuStandard_Valide()
    {
        var p = new ParametresPressing { DelaiStandardJours = 3, DelaiUrgenceJours = 3 };
        var erreurs = p.Valider();
        Assert.DoesNotContain(nameof(ParametresPressing.DelaiUrgenceJours), erreurs.Keys);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Valider_SupplementUrgenceHorsLimites_Erreur(int pourcent)
    {
        var p = new ParametresPressing { SupplementUrgencePourcent = pourcent };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.SupplementUrgencePourcent), erreurs.Keys);
    }

    [Fact]
    public void Valider_SupplementUrgenceZero_Valide()
    {
        var p = new ParametresPressing { SupplementUrgencePourcent = 0 };
        var erreurs = p.Valider();
        Assert.DoesNotContain(nameof(ParametresPressing.SupplementUrgencePourcent), erreurs.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100001)]
    public void Valider_SeuilPointsHorsLimites_Erreur(int seuil)
    {
        var p = new ParametresPressing { SeuilPointsRemise = seuil };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.SeuilPointsRemise), erreurs.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void Valider_RemiseFideliteZeroOu101_Erreur(int pourcent)
    {
        var p = new ParametresPressing { RemiseFidelitePourcent = pourcent };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.RemiseFidelitePourcent), erreurs.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(366)]
    public void Valider_JoursAbandonHorsLimites_Erreur(int jours)
    {
        var p = new ParametresPressing { JoursAbandon = jours };
        var erreurs = p.Valider();
        Assert.Contains(nameof(ParametresPressing.JoursAbandon), erreurs.Keys);
    }

    // ==================== COPIE ====================

    [Fact]
    public void Copier_CreeUneInstance_Independante()
    {
        var original = new ParametresPressing { NomPressing = "Test" };
        var copie = original.Copier();

        Assert.Equal("Test", copie.NomPressing);

        copie.NomPressing = "Modifié";
        Assert.Equal("Test", original.NomPressing);
    }
}
