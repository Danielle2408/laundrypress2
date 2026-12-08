using System.Windows.Documents;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

public class TicketServiceTests
{
    private static (DetailCommande Detail, ParametresPressing Parametres) CreerDonnees(bool urgent = true, decimal remise = 10m)
    {
        var detail = new DetailCommande
        {
            Commande = new CommandeListeItem
            {
                NumeroTicket = "PR-20261128-0001", ClientNom = "Awa Mbarga", ClientTelephone = "+237677123456",
                DateDepot = new DateTime(2026, 11, 28, 10, 30, 0), DatePrevue = new DateTime(2026, 12, 1),
                Urgent = urgent, RemisePourcent = remise, MontantTotal = 1755m, MontantPaye = 500m
            },
            Lignes = [new LigneCommandeDetail { Quantite = 3, TypeVetementNom = "Chemise", ServiceNom = "Lavage", PrixUnitaire = 500m, Couleur = "Blanche", Remarque = "Tache café" }],
            Remarque = "À repasser doucement"
        };
        return (detail, new ParametresPressing { NomPressing = "Pressing Test", Devise = "FCFA", RemiseFidelitePourcent = 10 });
    }

    [Fact]
    public void ConstruireModele_ExposeLesDonneesEtFormateLaRemiseFidelite()
    {
        var (detail, parametres) = CreerDonnees();
        var modele = TicketService.ConstruireModele(detail, parametres);

        Assert.Equal("Pressing Test", modele.NomPressing);
        Assert.Equal("PR-20261128-0001", modele.NumeroTicket);
        Assert.Equal("Awa Mbarga", modele.ClientNom);
        Assert.Single(modele.Lignes);
        Assert.Contains("Chemise", modele.Lignes[0].Libelle);
        Assert.Equal("3 × Chemise — Lavage", modele.Lignes[0].Libelle);
        Assert.Equal(MonnaieHelper.Formater(1500m), modele.Lignes[0].MontantTexte);
        Assert.Equal("Blanche · Tache café", modele.Lignes[0].Detail);
        Assert.NotNull(modele.SousTotalTexte);
        Assert.True(modele.Urgent);
        Assert.Contains("28/11/2026", modele.DateDepotTexte);
        Assert.Contains("1 déc.", modele.DatePrevueTexte);
        Assert.Equal("Remise de fidélité -10 %", modele.TexteRemise);
        Assert.Equal(MonnaieHelper.Formater(1755m), modele.TotalTexte);
    }

    [Fact]
    public void ConstruireModele_SansUrgenceNiRemise_NAffichePasDeSousTotal()
    {
        var (detail, parametres) = CreerDonnees(urgent: false, remise: 0m);
        var modele = TicketService.ConstruireModele(detail, parametres);
        Assert.Null(modele.SousTotalTexte);
        Assert.Empty(modele.TexteRemise);
    }

    [Fact]
    public void GenererFlowDocument_CreeUnDocumentNeufEtSansPourcentagePourUrgence()
    {
        var (detail, parametres) = CreerDonnees();
        var modele = TicketService.ConstruireModele(detail, parametres);
        var resultat = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            var premier = TicketService.GenererFlowDocument(modele);
            var second = TicketService.GenererFlowDocument(modele);
            return (
                Largeur: premier.PageWidth,
                MargeCorrecte: premier.PagePadding == new System.Windows.Thickness(12),
                NombreBlocs: premier.Blocks.Count,
                DocumentsDistincts: !ReferenceEquals(premier, second),
                Texte: ExtraireTexte(premier));
        });

        Assert.Equal(302, resultat.Largeur);
        Assert.True(resultat.MargeCorrecte);
        Assert.True(resultat.NombreBlocs > 0);
        Assert.True(resultat.DocumentsDistincts);
        Assert.Contains("Commande urgente", resultat.Texte);
        Assert.DoesNotContain("Urgence 30%", resultat.Texte);
    }

    private static string ExtraireTexte(FlowDocument document) =>
        new TextRange(document.ContentStart, document.ContentEnd).Text;
}
