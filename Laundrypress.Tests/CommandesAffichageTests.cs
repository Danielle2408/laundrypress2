using System.Globalization;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.Services;

namespace Laundrypress.Tests;

[Collection("EtatStatique")]
public class CommandesAffichageTests : IDisposable
{
    public CommandesAffichageTests()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
    }

    public void Dispose()
    {
        Session.Fermer();
        ParametreNavigation.Effacer();
    }

    [Theory]
    [InlineData(StatutCommande.Recu, 0)]
    [InlineData(StatutCommande.EnTraitement, 1)]
    [InlineData(StatutCommande.Pret, 2)]
    [InlineData(StatutCommande.Retire, 3)]
    [InlineData(StatutCommande.Annule, -1)]
    public void Convoyeur_PositionCorrespondAuStatut(StatutCommande statut, int position) =>
        Assert.Equal(position, ConvoyeurHelper.PositionEtape(statut));

    [Fact]
    public void Convoyeur_EtapesOrdreFrançais()
    {
        Assert.Equal(["Reçu", "En traitement", "Prêt", "Retiré"], ConvoyeurHelper.Etapes);
    }

    [Fact]
    public void Actions_OperateurRecuPeutAvancerSansAnnulationNiRetrait()
    {
        var actions = ActionsCommande.Pour(StatutCommande.Recu, RoleUtilisateur.Operateur, 0m);
        Assert.True(actions.PeutAvancer);
        Assert.Equal("Passer à En traitement", actions.LibelleAvancer);
        Assert.False(actions.PeutAnnuler);
        Assert.False(actions.PeutAllerAuRetrait);
    }

    [Fact]
    public void Actions_CaissierPretPeutRetirerEtAnnulerNonPayeeMaisPasRelaver()
    {
        var actions = ActionsCommande.Pour(StatutCommande.Pret, RoleUtilisateur.Caissier, 0m);
        Assert.True(actions.PeutAllerAuRetrait);
        Assert.Equal("Aller au retrait", actions.LibelleRetrait);
        Assert.False(actions.PeutRelaver);
        Assert.Equal("Renvoyer en traitement", actions.LibelleRelavage);
        Assert.True(actions.PeutAnnuler);
    }

    [Fact]
    public void Actions_PaiementEtAdminRespectentLeDroitAnnulation()
    {
        var caissier = ActionsCommande.Pour(StatutCommande.Pret, RoleUtilisateur.Caissier, 1m);
        Assert.False(caissier.PeutAnnuler);
        Assert.Equal("Commande déjà payée : seul un administrateur peut l'annuler", caissier.RaisonAnnulationImpossible);
        Assert.True(ActionsCommande.Pour(StatutCommande.Pret, RoleUtilisateur.Admin, 1m).PeutAnnuler);
        Assert.True(ActionsCommande.Pour(StatutCommande.Pret, RoleUtilisateur.Admin, 0m).PeutRelaver);
    }

    [Theory]
    [InlineData(StatutCommande.Retire)]
    [InlineData(StatutCommande.Annule)]
    public void Actions_StatutTerminalSansAction(StatutCommande statut)
    {
        var actions = ActionsCommande.Pour(statut, RoleUtilisateur.Admin, 0m);
        Assert.False(actions.PeutAvancer);
        Assert.False(actions.PeutAllerAuRetrait);
        Assert.False(actions.PeutRelaver);
        Assert.False(actions.PeutAnnuler);
        Assert.Equal("Commande terminée", actions.RaisonAnnulationImpossible);
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    public void FormatDate_IndependantDeLaCulture(string culture)
    {
        var ancienne = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal("sam. 28 nov.", FormatDate.Court(new DateTime(2026, 11, 28)));
            Assert.Equal("sam. 2 janv.", FormatDate.Court(new DateTime(2027, 1, 2)));
            Assert.Equal("28/11/2026 à 14:30", FormatDate.Complet(new DateTime(2026, 11, 28, 14, 30, 0)));
        }
        finally { CultureInfo.CurrentCulture = ancienne; }
    }

    [Fact]
    public void ParametreNavigation_ConsommeUneFoisEtRespecteLeType()
    {
        ParametreNavigation.Deposer("PR-20261128-0001");
        Assert.Equal("PR-20261128-0001", ParametreNavigation.Consommer<string>());
        Assert.Null(ParametreNavigation.Consommer<string>());

        ParametreNavigation.Deposer(17);
        Assert.Null(ParametreNavigation.Consommer<string>());
        Assert.Null(ParametreNavigation.Consommer<int?>());
    }

    [Fact]
    public void ParametreNavigation_NouveauDepotRemplaceLaValeurPrecedente()
    {
        ParametreNavigation.Deposer("ancien");
        ParametreNavigation.Deposer("nouveau");
        Assert.Equal("nouveau", ParametreNavigation.Consommer<string>());
    }
}
