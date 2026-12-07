using Laundrypress.App.Models;

namespace Laundrypress.Tests;

/// <summary>
/// Tests des propriétés calculées et de la logique métier des modèles.
/// </summary>
public class ModelTests
{
    [Fact]
    public void Commande_ResteAPayer_CalculCorrect()
    {
        var commande = new Commande
        {
            MontantTotal = 5500m,
            MontantPaye = 2000m
        };

        Assert.Equal(3500m, commande.ResteAPayer);
    }

    [Fact]
    public void LigneCommande_SousTotal_CalculCorrect()
    {
        var ligne = new LigneCommande
        {
            Quantite = 3,
            PrixUnitaire = 500m
        };

        Assert.Equal(1500m, ligne.SousTotal);
    }

    [Fact]
    public void EstEnRetardLe_Recu_DateDepassee_RenvoieVrai()
    {
        // Une commande au statut Recu dont la date prévue est dépassée est en retard
        var commande = new Commande
        {
            Statut = StatutCommande.Recu,
            DatePrevue = new DateTime(2026, 1, 1)
        };

        Assert.True(commande.EstEnRetardLe(new DateTime(2026, 1, 2)));
    }

    [Fact]
    public void EstEnRetardLe_Retire_DateDepassee_RenvoieFaux()
    {
        // Une commande retirée n'est jamais considérée en retard
        var commande = new Commande
        {
            Statut = StatutCommande.Retire,
            DatePrevue = new DateTime(2026, 1, 1)
        };

        Assert.False(commande.EstEnRetardLe(new DateTime(2026, 1, 2)));
    }

    [Fact]
    public void EstEnRetardLe_Recu_DateFuture_RenvoieFaux()
    {
        // La date prévue n'est pas encore dépassée, donc pas en retard
        var commande = new Commande
        {
            Statut = StatutCommande.Recu,
            DatePrevue = new DateTime(2026, 12, 31)
        };

        Assert.False(commande.EstEnRetardLe(new DateTime(2026, 1, 1)));
    }
}
