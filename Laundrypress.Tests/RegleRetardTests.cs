using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.Tests;

/// <summary>
/// Tests unitaires de la règle centralisée RegleRetard et de sa délégation
/// sur Commande et CommandeListeItem.
/// </summary>
public class RegleRetardTests
{
    private static readonly DateTime _echeance = new(2026, 11, 24, 23, 59, 59);

    [Theory]
    [InlineData(StatutCommande.Recu)]
    [InlineData(StatutCommande.EnTraitement)]
    [InlineData(StatutCommande.Pret)]
    public void EstEnRetard_StatutsActifsEtDateDepassee_RenvoieVrai(StatutCommande statut)
    {
        var apres = _echeance.AddSeconds(1);

        Assert.True(RegleRetard.EstEnRetard(statut, _echeance, apres));
        Assert.True(new Commande { Statut = statut, DatePrevue = _echeance }.EstEnRetardLe(apres));
        Assert.True(new CommandeListeItem { Statut = statut, DatePrevue = _echeance }.EstEnRetardLe(apres));
    }

    [Theory]
    [InlineData(StatutCommande.Retire)]
    [InlineData(StatutCommande.Annule)]
    public void EstEnRetard_StatutsTerminaux_JamaisEnRetard(StatutCommande statut)
    {
        var tresApres = _echeance.AddDays(30);

        Assert.False(RegleRetard.EstEnRetard(statut, _echeance, tresApres));
        Assert.False(new Commande { Statut = statut, DatePrevue = _echeance }.EstEnRetardLe(tresApres));
        Assert.False(new CommandeListeItem { Statut = statut, DatePrevue = _echeance }.EstEnRetardLe(tresApres));
    }

    [Theory]
    [InlineData(StatutCommande.Recu)]
    [InlineData(StatutCommande.EnTraitement)]
    [InlineData(StatutCommande.Pret)]
    public void EstEnRetard_DateFuture_RenvoieFaux(StatutCommande statut)
    {
        var avant = _echeance.AddMinutes(-1);

        Assert.False(RegleRetard.EstEnRetard(statut, _echeance, avant));
        Assert.False(new Commande { Statut = statut, DatePrevue = _echeance }.EstEnRetardLe(avant));
    }

    [Theory]
    [InlineData(StatutCommande.Recu)]
    [InlineData(StatutCommande.EnTraitement)]
    [InlineData(StatutCommande.Pret)]
    public void EstEnRetard_FrontiereExacte_EgaliteNestPasEnRetard(StatutCommande statut)
    {
        Assert.False(RegleRetard.EstEnRetard(statut, _echeance, _echeance));
        Assert.False(new Commande { Statut = statut, DatePrevue = _echeance }.EstEnRetardLe(_echeance));
        Assert.False(new CommandeListeItem { Statut = statut, DatePrevue = _echeance }.EstEnRetardLe(_echeance));
    }

    [Fact]
    public void CommandeListeItem_ResteAPayer_CalculCorrect()
    {
        var item = new CommandeListeItem
        {
            MontantTotal = 5500m,
            MontantPaye = 1500m
        };

        Assert.Equal(4000m, item.ResteAPayer);
    }
}
