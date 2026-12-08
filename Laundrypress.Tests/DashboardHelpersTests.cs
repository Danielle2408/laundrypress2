using System.Globalization;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.Tests;

public class DashboardHelpersTests
{
    [Theory]
    [InlineData(4,59,"Bonsoir")][InlineData(5,0,"Bonjour")][InlineData(17,59,"Bonjour")][InlineData(18,0,"Bonsoir")]
    public void Salutation_RespecteLesHeures(int heure,int minute,string attendu)=>Assert.Equal(attendu,Salutation.Pour(new DateTime(2026,1,1,heure,minute,0)));
    [Theory]
    [InlineData("danielle mbarga","Danielle")][InlineData(" admin ","Admin")][InlineData(null,"")][InlineData("   ","")]
    public void PremierPrenom_NettoieEtCapitalise(string? nom,string attendu)=>Assert.Equal(attendu,Salutation.PremierPrenom(nom));
    [Fact]
    public void JourComplet_EstFrancaisEtIndependantDeLaCulture()
    {
        var ancien=CultureInfo.CurrentCulture;try{foreach(var culture in new[]{"fr-FR","en-US"}){CultureInfo.CurrentCulture=new CultureInfo(culture);Assert.Equal("samedi 28 novembre 2026",FormatDate.JourComplet(new(2026,11,28)));Assert.Equal("vendredi 1er janvier 2027",FormatDate.JourComplet(new(2027,1,1)));}}finally{CultureInfo.CurrentCulture=ancien;}
    }
    [Fact]
    public void CartesDashboardEtRetardsRespectentLaConfidentialiteEtLesCasLimites()
    {
        Assert.Equal(new[]{"Depots","Retraits","Recette","Retards"},CartesDashboard.CartesVisibles(true));Assert.Equal(new[]{"Depots","Retraits","Retards"},CartesDashboard.CartesVisibles(false));
        Assert.Equal((NiveauRetards.Calme,false,"Aucun retard"),(EtatRetards.Evaluer(0).Etat,EtatRetards.Evaluer(0).Pulse,EtatRetards.Evaluer(0).Libelle));
        Assert.Equal("3 commande(s) en retard",EtatRetards.Evaluer(3).Libelle);Assert.False(EtatRetards.Evaluer(-1).Pulse);
    }
    [Fact]
    public void AgeEtFiltreCommandesSontDeterministes()
    {
        var aujourdhui=new DateTime(2026,11,29);Assert.Equal("aujourd'hui",AgeCommande.Libelle(aujourdhui,aujourdhui));Assert.Equal("hier",AgeCommande.Libelle(aujourdhui.AddDays(-1),aujourdhui));Assert.Equal("il y a 12 jours",AgeCommande.Libelle(aujourdhui.AddDays(-12),aujourdhui));Assert.Equal("aujourd'hui",AgeCommande.Libelle(aujourdhui.AddDays(2),aujourdhui));
        Assert.Equal(new EtatFiltreCommandes(true,null),FiltreCommandes.VersEtat(new(true,null)));Assert.Equal(new EtatFiltreCommandes(false,StatutCommande.Pret),FiltreCommandes.VersEtat(new(false,StatutCommande.Pret)));Assert.Equal(new EtatFiltreCommandes(false,null),FiltreCommandes.VersEtat(null));
    }
    [Theory][InlineData(0,"0")][InlineData(1234,"1\u00A0234")][InlineData(-1234,"-1\u00A0234")]
    public void FormatEntierFormateAvecUnEspaceInsecable(decimal valeur,string attendu)=>Assert.Equal(attendu,FormatEntier.Formater(valeur));

    [Fact]
    public void DashboardImpayesResume_GereSingulierPlurielEtMasquage()
    {
        Assert.Equal("Impayés : 1 commande · 1\u00A0500\u00A0EUR",Laundrypress.App.ViewModels.DashboardViewModel.FormaterImpayesResume(1,1500m,"EUR"));
        Assert.Equal("Impayés : 3 commandes · 4\u00A0000\u00A0FCFA",Laundrypress.App.ViewModels.DashboardViewModel.FormaterImpayesResume(3,4000m,"FCFA"));
        Assert.Equal("Impayés : 1 commande",Laundrypress.App.ViewModels.DashboardViewModel.FormaterImpayesResume(1,null,"FCFA"));
    }
}
