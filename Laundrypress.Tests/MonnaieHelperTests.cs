using System.Globalization;
using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

/// <summary>
/// Tests unitaires de MonnaieHelper (formatage et analyse des montants FCFA).
/// Vérifie notamment l'utilisation des espaces insécables (U+00A0) et l'indépendance vis-à-vis de la culture.
/// </summary>
public class MonnaieHelperTests
{
    private const char Nbsp = '\u00A0';

    [Fact]
    public void Formater_1500_AvecEspacesInsecables()
    {
        var resultat = MonnaieHelper.Formater(1500m);
        Assert.Equal($"1{Nbsp}500{Nbsp}FCFA", resultat);
    }

    [Fact]
    public void Formater_Zero_DonneZeroFcfaAvecEspaceInsecable()
    {
        var resultat = MonnaieHelper.Formater(0m);
        Assert.Equal($"0{Nbsp}FCFA", resultat);
    }

    [Fact]
    public void Formater_1234567_AvecSeparateursDeMilliers()
    {
        var resultat = MonnaieHelper.Formater(1_234_567m);
        Assert.Equal($"1{Nbsp}234{Nbsp}567{Nbsp}FCFA", resultat);
    }

    [Fact]
    public void Formater_AutreDevise_RespecteDeviseFournie()
    {
        var resultat = MonnaieHelper.Formater(2500m, "EUR");
        Assert.Equal($"2{Nbsp}500{Nbsp}EUR", resultat);
    }

    [Theory]
    [InlineData("1500", 1500)]
    [InlineData("0", 0)]
    [InlineData("1 500", 1500)]
    [InlineData("1\u00A0500", 1500)]
    [InlineData("1 234 567", 1234567)]
    [InlineData("1500 FCFA", 1500)]
    [InlineData("1500 fcfa", 1500)]
    [InlineData("1\u00A0500\u00A0FCFA", 1500)]
    [InlineData("1500 F", 1500)]
    [InlineData("1500f", 1500)]
    [InlineData("10000000", 10000000)]
    public void AnalyserMontant_EntreesValides_RenvoieValeurAttendue(string saisie, decimal attendu)
    {
        var resultat = MonnaieHelper.AnalyserMontant(saisie);

        Assert.True(resultat.Valide);
        Assert.Equal(attendu, resultat.Valeur);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\u00A0")]
    public void AnalyserMontant_TexteVide_ValideAvecValeurNull(string? saisie)
    {
        var resultat = MonnaieHelper.AnalyserMontant(saisie);

        Assert.True(resultat.Valide);
        Assert.Null(resultat.Valeur);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("FCFA")]
    [InlineData("F")]
    [InlineData("-5")]
    [InlineData("+500")]
    [InlineData("12,5")]
    [InlineData("12.5")]
    [InlineData("10000001")]
    public void AnalyserMontant_EntreesInvalides_RenvoieValideFaux(string saisie)
    {
        var resultat = MonnaieHelper.AnalyserMontant(saisie);

        Assert.False(resultat.Valide);
        Assert.Null(resultat.Valeur);
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    public void FormaterEtAnalyser_IndependantDeLaCulture(string nomCulture)
    {
        var culturePrecedente = Thread.CurrentThread.CurrentCulture;
        var uiPrecedente = Thread.CurrentThread.CurrentUICulture;

        try
        {
            var culture = new CultureInfo(nomCulture);
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;

            Assert.Equal($"1{Nbsp}500{Nbsp}FCFA", MonnaieHelper.Formater(1500m));
            Assert.Equal($"1{Nbsp}234{Nbsp}567{Nbsp}FCFA", MonnaieHelper.Formater(1_234_567m));

            var ok = MonnaieHelper.AnalyserMontant("1 500 FCFA");
            Assert.True(ok.Valide);
            Assert.Equal(1500m, ok.Valeur);

            var koVirgule = MonnaieHelper.AnalyserMontant("12,5");
            var koPoint = MonnaieHelper.AnalyserMontant("12.5");
            Assert.False(koVirgule.Valide);
            Assert.False(koPoint.Valide);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = culturePrecedente;
            Thread.CurrentThread.CurrentUICulture = uiPrecedente;
        }
    }
}
