using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

/// <summary>
/// Tests du hachage et de la vérification de mots de passe.
/// </summary>
public class MotDePasseHelperTests
{
    [Fact]
    public void Hacher_HashDiffereMotDePasse()
    {
        var hash = MotDePasseHelper.Hacher("test123");

        Assert.NotEqual("test123", hash);
    }

    [Fact]
    public void Verifier_BonMotDePasse_RenvoieVrai()
    {
        var hash = MotDePasseHelper.Hacher("monSecret");

        Assert.True(MotDePasseHelper.Verifier("monSecret", hash));
    }

    [Fact]
    public void Verifier_MauvaisMotDePasse_RenvoieFaux()
    {
        var hash = MotDePasseHelper.Hacher("monSecret");

        Assert.False(MotDePasseHelper.Verifier("mauvais", hash));
    }

    [Fact]
    public void Verifier_HashVide_RenvoieFaux()
    {
        Assert.False(MotDePasseHelper.Verifier("test", ""));
    }

    [Fact]
    public void Hacher_DeuxHashsDuMemeMotDePasse_SontDifferents()
    {
        // BCrypt utilise un sel aléatoire, donc deux hashs du même mot de passe diffèrent
        var hash1 = MotDePasseHelper.Hacher("identique");
        var hash2 = MotDePasseHelper.Hacher("identique");

        Assert.NotEqual(hash1, hash2);
    }
}
