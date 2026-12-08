using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

/// <summary>
/// Tests du catalogue des écrans de navigation.
/// </summary>
public class EcransTests
{
    [Fact]
    public void Tous_ContientDouzeEcrans()
    {
        Assert.Equal(12, Ecrans.Tous.Count);
    }

    [Fact]
    public void Tous_NomsSontUniquesEtLibellesNonVides()
    {
        var noms = Ecrans.Tous.Select(e => e.Nom).ToList();

        Assert.Equal(noms.Count, noms.Distinct(StringComparer.Ordinal).Count());
        Assert.All(Ecrans.Tous, e =>
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Nom));
            Assert.False(string.IsNullOrWhiteSpace(e.Libelle));
        });
    }

    [Fact]
    public void EstConnu_CaisseVrai_InexistantFaux()
    {
        Assert.True(Ecrans.EstConnu("Caisse"));
        Assert.False(Ecrans.EstConnu("Inexistant"));
    }
}
