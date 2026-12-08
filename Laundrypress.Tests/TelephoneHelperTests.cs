using System.Text.RegularExpressions;
using Laundrypress.App.Data;
using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

/// <summary>
/// Tests des fonctions pures de normalisation/formatage téléphonique
/// et d'échappement des caractères spéciaux pour la recherche SQL LIKE/ILIKE.
/// </summary>
public class TelephoneHelperTests
{
    [Theory]
    [InlineData("677 12 34 56")]
    [InlineData("+237 677-12-34-56")]
    [InlineData("00237677123456")]
    [InlineData("237677123456")]
    [InlineData("(+237) 677123456")]
    [InlineData("677.12.34.56")]
    [InlineData("00 237 677 12 34 56")]
    public void Normaliser_ToutesFormesCamerounaises_RetourneFormatUnique(string saisie)
    {
        var resultat = TelephoneHelper.Normaliser(saisie);

        Assert.True(resultat.Valide);
        Assert.Equal("+237677123456", resultat.Valeur);
        Assert.Null(resultat.Message);
    }

    [Theory]
    [InlineData("+33 6 12 34 56 78", "+33612345678")]
    [InlineData("0033 6.12.34.56.78", "+33612345678")]
    [InlineData("+1 555 123 4567", "+15551234567")]
    [InlineData("+12345678", "+12345678")]
    [InlineData("+123456789012345", "+123456789012345")]
    public void Normaliser_FormatsInternationauxValides_SontConserves(string saisie, string attendu)
    {
        var resultat = TelephoneHelper.Normaliser(saisie);

        Assert.True(resultat.Valide);
        Assert.Equal(attendu, resultat.Valeur);
        Assert.Null(resultat.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("123")]
    [InlineData("+1234567")]
    [InlineData("+1234567890123456")]
    [InlineData("1234567890123456")]
    [InlineData("0677123456")]
    [InlineData("+237 677 12 34 5A")]
    public void Normaliser_EntreesInvalides_RetourneMessageInvalide(string? saisie)
    {
        var resultat = TelephoneHelper.Normaliser(saisie);

        Assert.False(resultat.Valide);
        Assert.Null(resultat.Valeur);
        Assert.Equal("Numéro de téléphone invalide", resultat.Message);
    }

    [Fact]
    public void Formater_NumeroCamerounaisNormalise_GroupesLisible()
    {
        var formate = TelephoneHelper.Formater("+237677123456");

        Assert.Equal("+237 677 12 34 56", formate);
    }

    [Fact]
    public void Formater_NumeroInternationalOuVide_RenvoieTelQuel()
    {
        Assert.Equal("+33612345678", TelephoneHelper.Formater("+33612345678"));
        Assert.Equal(string.Empty, TelephoneHelper.Formater(null));
        Assert.Equal(string.Empty, TelephoneHelper.Formater(string.Empty));
    }

    [Fact]
    public void ExtraireChiffres_ConserveUniquementChiffresAscii()
    {
        Assert.Equal("2376771234", TelephoneHelper.ExtraireChiffres("(+237) 677-12.34"));
        Assert.Equal(string.Empty, TelephoneHelper.ExtraireChiffres("Mbarga"));
    }

    [Fact]
    public void EchapperPourLike_NeutraliseJokersPourcentSouligneEtAntislash()
    {
        Assert.Equal(@"100\%", ClientRepository.EchapperPourLike("100%"));
        Assert.Equal(@"a\_b", ClientRepository.EchapperPourLike("a_b"));
        Assert.Equal(@"x\\y\%\_z", ClientRepository.EchapperPourLike(@"x\y%_z"));
        Assert.Equal(string.Empty, ClientRepository.EchapperPourLike(null));

        // Simulation du comportement SQL LIKE avec ESCAPE '\' pour vérifier
        // que "100%" ou "a_b" ne correspondent plus qu'aux caractères littéraux.
        var motifPourcent = ConvertLikeEscapeVersRegex($"%{ClientRepository.EchapperPourLike("100%")}%");
        Assert.Matches(motifPourcent, "Remise 100%");
        Assert.DoesNotMatch(motifPourcent, "1000");

        var motifUnderscore = ConvertLikeEscapeVersRegex($"%{ClientRepository.EchapperPourLike("a_b")}%");
        Assert.Matches(motifUnderscore, "client_a_b");
        Assert.DoesNotMatch(motifUnderscore, "axb");
    }

    private static Regex ConvertLikeEscapeVersRegex(string motifSql)
    {
        var pattern = "^";
        for (int i = 0; i < motifSql.Length; i++)
        {
            var c = motifSql[i];
            if (c == '\\' && i + 1 < motifSql.Length)
            {
                pattern += Regex.Escape(motifSql[i + 1].ToString());
                i++;
            }
            else if (c == '%')
            {
                pattern += ".*";
            }
            else if (c == '_')
            {
                pattern += ".";
            }
            else
            {
                pattern += Regex.Escape(c.ToString());
            }
        }
        pattern += "$";
        return new Regex(pattern, RegexOptions.IgnoreCase);
    }
}
