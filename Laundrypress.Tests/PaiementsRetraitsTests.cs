using System.Windows.Documents;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;
using Xunit;

namespace Laundrypress.Tests;

public class PaiementsRetraitsTests
{
    [Theory]
    [InlineData("pr-20261128-0003", "PR-20261128-0003")]
    [InlineData(" 20261128-0003 ", "PR-20261128-0003")]
    [InlineData("20261128 0003", "PR-20261128-0003")]
    [InlineData("PR202611280003", "PR-20261128-0003")]
    [InlineData("", null)]
    [InlineData("abc", null)]
    [InlineData("PR-2026-1", null)]
    [InlineData(null, null)]
    public void TicketHelper_Normaliser(string? entree, string? attendu) => Assert.Equal(attendu, TicketHelper.Normaliser(entree));

    [Theory]
    [InlineData(StatutCommande.Recu, 0, RoleUtilisateur.Admin, false, CodeRefus.PasPret)]
    [InlineData(StatutCommande.EnTraitement, 2500, RoleUtilisateur.Caissier, false, CodeRefus.PasPret)]
    [InlineData(StatutCommande.Pret, 2500, RoleUtilisateur.Admin, false, CodeRefus.ResteAPayer)]
    [InlineData(StatutCommande.Pret, 0, RoleUtilisateur.Admin, true, CodeRefus.Aucun)]
    [InlineData(StatutCommande.Pret, 0, RoleUtilisateur.Operateur, false, CodeRefus.AccesRefuse)]
    [InlineData(StatutCommande.Pret, 0, null, false, CodeRefus.AccesRefuse)]
    [InlineData(StatutCommande.Annule, 0, RoleUtilisateur.Admin, false, CodeRefus.Annulee)]
    [InlineData(StatutCommande.Retire, 0, RoleUtilisateur.Admin, false, CodeRefus.DejaRetire)]
    public void RegleRetrait_EvalueLePremierRefus(StatutCommande statut, decimal reste, RoleUtilisateur? role,
        bool autorise, CodeRefus code)
    {
        var evaluation = RegleRetrait.Evaluer(statut, reste, new DateTime(2026, 11, 28, 14, 30, 0), role, "FCFA");
        Assert.Equal(autorise, evaluation.Autorise);
        Assert.Equal(code, evaluation.Code);
        if (code == CodeRefus.DejaRetire) Assert.Contains("28/11/2026 à 14:30", evaluation.Message);
        if (code == CodeRefus.ResteAPayer) Assert.Contains("2 500", evaluation.Message!.Replace('\u00A0', ' '));
    }

    [Fact]
    public void PaiementCalculs_CalculeLesMontantsRapidesEtCumuls()
    {
        Assert.Equal((2500m, 1250m), PaiementCalculs.MontantsRapides(2500m));
        Assert.Equal((1m, (decimal?)null), PaiementCalculs.MontantsRapides(1m));
        Assert.Equal((5m, 2m), PaiementCalculs.MontantsRapides(5m));
        Assert.Equal(new decimal[] { 1500m, 4000m }, PaiementCalculs.CalculerCumuls(new[]
        {
            new Paiement { Id = 1, Montant = 1500m }, new Paiement { Id = 2, Montant = 2500m }
        }));
    }

    [Fact]
    public async Task RecuService_ConstruitLeCumulEtUnDocumentNeufSurSta()
    {
        var p1 = new PaiementDetail { Id = 12, Montant = 1500m, Mode = ModePaiement.MobileMoney,
            DatePaiement = new DateTime(2026, 11, 28, 14, 30, 0), NumeroTicket = "PR-20261128-0003", ClientNom = "Awa", UtilisateurNom = "Amin" };
        var p2 = new PaiementDetail { Id = 13, Montant = 2500m, Mode = ModePaiement.Especes,
            DatePaiement = new DateTime(2026, 11, 29, 10, 0, 0), NumeroTicket = p1.NumeroTicket, ClientNom = "Awa", UtilisateurNom = "Amin" };
        var tous = new Paiement[] { p1, p2 };
        var modele1 = RecuService.ConstruireModele(p1, tous, 4000m, new ParametresPressing());
        var modele2 = RecuService.ConstruireModele(p2, tous, 4000m, new ParametresPressing());
        Assert.Equal("RC-000012", modele1.NumeroRecu);
        Assert.Equal("Mobile Money", modele1.ModeLibelle);
        Assert.Contains("1 500", modele1.DejaPayeApresTexte.Replace('\u00A0', ' '));
        Assert.Contains("2 500", modele1.ResteApresTexte.Replace('\u00A0', ' '));
        Assert.Contains("4 000", modele2.DejaPayeApresTexte.Replace('\u00A0', ' '));
        Assert.Contains("0", modele2.ResteApresTexte);

        var lecture = await ThreadSta.ExecuterEnSta(() =>
        {
            var premier = RecuService.GenererFlowDocument(modele1);
            var second = RecuService.GenererFlowDocument(modele1);
            return (Largeur: premier.PageWidth, Blocs: premier.Blocks.Count,
                DocumentsDistincts: !ReferenceEquals(premier, second), Texte: new TextRange(premier.ContentStart, premier.ContentEnd).Text);
        });
        Assert.Equal(302, lecture.Largeur);
        Assert.True(lecture.Blocs > 0);
        Assert.True(lecture.DocumentsDistincts);
        Assert.Contains("REÇU DE PAIEMENT", lecture.Texte);
    }
}
