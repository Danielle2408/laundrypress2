using Laundrypress.App.Models;

namespace Laundrypress.Tests;

public sealed class LigneBrouillonTests
{
    [Fact]
    public void SousTotal_CalculeQuantiteFoisPrixUnitaire()
    {
        var ligne = new LigneBrouillon
        {
            Quantite = 3,
            PrixUnitaire = 750m
        };

        Assert.Equal(2250m, ligne.SousTotal);
    }

    [Fact]
    public void Libelle_ContientLaQuantiteLeVetementEtLeService()
    {
        var ligne = new LigneBrouillon
        {
            Quantite = 2,
            TypeVetementNom = "Chemise",
            ServiceNom = "Lavage"
        };

        Assert.Equal("2 × Chemise — Lavage", ligne.Libelle);
    }

    [Fact]
    public void Details_NettoieEtAssembleCouleurEtRemarque()
    {
        var ligne = new LigneBrouillon
        {
            Couleur = " Rouge ",
            Remarque = "  Fragile "
        };

        Assert.Equal("Rouge · Fragile", ligne.Details);
    }
}