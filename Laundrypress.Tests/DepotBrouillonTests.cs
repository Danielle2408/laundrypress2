using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.Tests;

public sealed class DepotBrouillonTests
{
    private static Client ClientTest(int id = 1, int points = 0, string nom = "Awa") => new()
    { Id = id, Nom = nom, Telephone = "+237677123456", PointsFidelite = points };

    private static LigneBrouillon Ligne(int quantite = 1, int service = 1, int type = 1, decimal prix = 500m) => new()
    { Quantite = quantite, ServiceId = service, TypeVetementId = type, TypeVetementNom = "Chemise", ServiceNom = "Lavage", PrixUnitaire = prix };

    [Fact]
    public void AjouterLigne_AccepteUneLigneValideEtRejetteLesQuantitesHorsBornes()
    {
        var brouillon = new DepotBrouillon();
        Assert.True(brouillon.AjouterLigne(Ligne()).Succes);
        Assert.False(brouillon.AjouterLigne(Ligne(0)).Succes);
        Assert.False(brouillon.AjouterLigne(Ligne(1000)).Succes);
        Assert.Single(brouillon.Lignes);
    }

    [Fact]
    public void AjouterLigne_RefuseLa51eAvecLeMessageAttendu()
    {
        var brouillon = new DepotBrouillon();
        for (var i = 0; i < 50; i++) Assert.True(brouillon.AjouterLigne(Ligne()).Succes);
        var resultat = brouillon.AjouterLigne(Ligne());
        Assert.False(resultat.Succes);
        Assert.Equal("Maximum 50 lignes par commande", resultat.Message);
        Assert.Equal(50, brouillon.Lignes.Count);
    }

    [Fact]
    public void ChoisirClientEtAjouterLigne_FontAvancerLesEtapesEtPermettreLaValidation()
    {
        var brouillon = new DepotBrouillon();
        Assert.Equal(0, brouillon.EtapeMaximaleAtteignable);
        Assert.False(brouillon.PeutValider);
        brouillon.ChoisirClient(ClientTest());
        Assert.Equal(1, brouillon.EtapeMaximaleAtteignable);
        Assert.False(brouillon.PeutValider);
        brouillon.AjouterLigne(Ligne());
        Assert.Equal(2, brouillon.EtapeMaximaleAtteignable);
        Assert.True(brouillon.PeutValider);
        Assert.True(brouillon.RetirerLigne(0));
        Assert.False(brouillon.RetirerLigne(0));
        Assert.False(brouillon.PeutValider);
    }

    [Fact]
    public void ChoisirUnAutreClient_DesactiveLaFideliteEtDefinirFideliteRespecteLeSeuil()
    {
        var brouillon = new DepotBrouillon();
        brouillon.ChoisirClient(ClientTest(points: 50));
        Assert.True(brouillon.DefinirFidelite(true, 50));
        brouillon.ChoisirClient(ClientTest(id: 2, points: 60, nom: "Paul"));
        Assert.False(brouillon.UtiliserPointsFidelite);
        brouillon.ChoisirClient(ClientTest(id: 3, points: 49));
        Assert.False(brouillon.DefinirFidelite(true, 50));
        Assert.False(brouillon.UtiliserPointsFidelite);
        Assert.True(brouillon.DefinirFidelite(true, 49));
    }

    [Fact]
    public void Remarque_EstTrimmeeEtLimiteeA250Caracteres()
    {
        var brouillon = new DepotBrouillon { Remarque = $"  {new string('x', 260)}  " };
        Assert.Equal(250, brouillon.Remarque.Length);
        Assert.Equal(new string('x', 250), brouillon.Remarque);
    }

    [Fact]
    public void VersNouvelleCommande_CopieLesReglesEtLesPhotosSansRemiseInterface()
    {
        var brouillon = new DepotBrouillon { Urgent = true, Remarque = " Consigne " };
        brouillon.ChoisirClient(ClientTest(points: 50));
        brouillon.DefinirFidelite(true, 50);
        var photo = new byte[] { 4, 5, 6 };
        var ligne = Ligne(3); ligne.Photo = photo; ligne.Couleur = " Rouge ";
        brouillon.AjouterLigne(ligne);

        var demande = brouillon.VersNouvelleCommande();
        Assert.Equal(1, demande.ClientId);
        Assert.True(demande.Urgent);
        Assert.True(demande.UtiliserPointsFidelite);
        Assert.Equal(0m, demande.RemisePourcent);
        Assert.Equal("Consigne", demande.Remarque);
        Assert.Equal(" Rouge ", Assert.Single(demande.Lignes).Couleur);
        Assert.Equal(new byte[] { 4, 5, 6 }, demande.Lignes[0].Photo);
        Assert.NotSame(photo, demande.Lignes[0].Photo);
    }

    [Fact]
    public void Repricer_MetAJourLesPrixEtRenvoieLesLignesSansTarif()
    {
        var brouillon = new DepotBrouillon();
        var conservee = Ligne(service: 1);
        var retiree = Ligne(service: 2);
        brouillon.AjouterLigne(conservee); brouillon.AjouterLigne(retiree);
        var retirees = brouillon.Repricer((service, _) => service == 1 ? 750m : null);
        Assert.Equal(750m, conservee.PrixUnitaire);
        Assert.Same(retiree, Assert.Single(retirees));
        Assert.Single(brouillon.Lignes);
    }

    [Fact]
    public void CalculerBrut_SommeToutesLesLignes()
    {
        var brouillon = new DepotBrouillon();
        brouillon.AjouterLigne(Ligne(3, prix: 500m));
        brouillon.AjouterLigne(Ligne(1, service: 2, type: 2, prix: 4000m));
        Assert.Equal(5500m, brouillon.CalculerBrut());
    }

    [Fact]
    public void Reinitialiser_VideClientOptionsRemarqueEtArticles()
    {
        var brouillon = new DepotBrouillon { Urgent = true, Remarque = "ok" };
        brouillon.ChoisirClient(ClientTest()); brouillon.AjouterLigne(Ligne());
        brouillon.Reinitialiser();
        Assert.Null(brouillon.ClientId); Assert.Empty(brouillon.Lignes);
        Assert.False(brouillon.Urgent); Assert.False(brouillon.UtiliserPointsFidelite);
        Assert.Empty(brouillon.Remarque); Assert.Equal(0, brouillon.EtapeMaximaleAtteignable);
    }

    [Fact]
    public void EtapesDepotEtBornes_RespectentLesValeursLimites()
    {
        Assert.Equal(new[] { "Client", "Articles", "Récapitulatif" }, EtapesDepot.Libelles);
        Assert.Equal(0d, EtapesDepot.Fraction(0)); Assert.Equal(.5d, EtapesDepot.Fraction(1)); Assert.Equal(1d, EtapesDepot.Fraction(2));
        Assert.Equal(1, Bornes.Limiter(-2, 1, 9)); Assert.Equal(9, Bornes.Limiter(12, 1, 9));
        Assert.Equal(12, Bornes.TexteVersEntier("  12 ", 1));
        Assert.Equal(1, Bornes.TexteVersEntier("abc", 1)); Assert.Equal(5, Bornes.TexteVersEntier("", 5));
    }
}
