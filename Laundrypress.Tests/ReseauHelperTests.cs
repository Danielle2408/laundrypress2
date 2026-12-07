using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

/// <summary>
/// Tests de détection des adresses réseau locales et Tailscale.
/// </summary>
public class ReseauHelperTests
{
    [Theory]
    [InlineData("100.64.0.1", true)]
    [InlineData("100.100.5.5", true)]
    [InlineData("100.127.255.255", true)]
    [InlineData("100.63.255.255", false)]
    [InlineData("100.128.0.1", false)]
    [InlineData("192.168.1.5", false)]
    [InlineData("abc", false)]
    [InlineData("", false)]
    [InlineData("100.64", false)]
    public void EstAdresseTailscale_ReconnaitUniquementPlageCgnat(string adresse, bool attendu)
    {
        Assert.Equal(attendu, ReseauHelper.EstAdresseTailscale(adresse));
    }

    [Fact]
    public void ObtenirAdressesIp_NeLevePasExceptionEtExclutBoucleLocale()
    {
        var adresses = ReseauHelper.ObtenirAdressesIp();

        Assert.NotNull(adresses);
        Assert.DoesNotContain(adresses, a => a.Adresse.StartsWith("127.", StringComparison.Ordinal));
        Assert.DoesNotContain(adresses, a => a.Adresse.StartsWith("169.254.", StringComparison.Ordinal));
    }
}
