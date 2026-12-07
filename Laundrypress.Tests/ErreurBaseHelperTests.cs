using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

public sealed class ErreurBaseHelperTests
{
    [Fact]
    public void ErreurInattendue_NePretendPasQueLeServeurEstInjoignable()
    {
        var message = ErreurBaseHelper.Message(new InvalidOperationException("secret-de-test-xyz"));
        Assert.Contains("erreur", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("injoignable", message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret-de-test-xyz", message);
    }
}
