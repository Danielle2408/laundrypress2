using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.Tests;

/// <summary>
/// Tests des codes hexadécimaux associés aux statuts et à l'état en retard.
/// </summary>
public class CouleursStatutTests
{
    [Theory]
    [InlineData(StatutCommande.Recu, "#3B82F6")]
    [InlineData(StatutCommande.EnTraitement, "#F59E0B")]
    [InlineData(StatutCommande.Pret, "#2E9E5B")]
    [InlineData(StatutCommande.Retire, "#6B7280")]
    [InlineData(StatutCommande.Annule, "#D64545")]
    public void PourStatut_RenvoieCodeHexPalette(StatutCommande statut, string hexAttendu)
    {
        Assert.Equal(hexAttendu, CouleursStatut.PourStatut(statut));
    }

    [Fact]
    public void CouleurEnRetard_EstCelleDuDanger()
    {
        Assert.Equal("#D64545", CouleursStatut.CouleurEnRetard);
    }
}
