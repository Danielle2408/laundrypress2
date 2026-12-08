using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Laundrypress.App.Controls;
using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

public sealed class LogoLPTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GeometrieChemiseEtLettresEstNonVide(bool simplifiee)
    {
        var valide = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            var traces = LogoLPGeometrie.Creer(simplifiee);
            return !traces.Chemise.Bounds.IsEmpty && traces.Chemise.Bounds.Width > 0 && traces.Chemise.Bounds.Height > 0
                && !traces.Lettres.Bounds.IsEmpty && traces.Lettres.Bounds.Width > 0 && traces.Lettres.Bounds.Height > 0;
        });
        Assert.True(valide);
    }

    [Theory]
    [InlineData(16, true)]
    [InlineData(32, false)]
    [InlineData(96, false)]
    [InlineData(256, false)]
    public void LogoSeMesureEtChoisitLaVarianteSelonLaTaille(int taille, bool varianteSimplifiee)
    {
        var resultat = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            WpfTestResources.Initialiser();
            var logo = new LogoLP { Taille = taille };
            logo.Measure(new Size(taille, taille));
            logo.Arrange(new Rect(0, 0, taille, taille));
            logo.UpdateLayout();
            var simplifie = logo.EstSimplifie;
            logo.ClearValue(FrameworkElement.DataContextProperty);
            return (EstSimplifie: simplifie, Largeur: logo.ActualWidth, Hauteur: logo.ActualHeight);
        });

        Assert.Equal(varianteSimplifiee, resultat.EstSimplifie);
        Assert.True(resultat.Largeur > 0 && resultat.Hauteur > 0);
    }

    [Fact]
    public void RenduContientDesPixelsOrangeEtAnthracite()
    {
        var couleurs = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            WpfTestResources.Initialiser();
            const int taille = 256;
            var logo = new LogoLP { Taille = taille };
            logo.Measure(new Size(taille, taille));
            logo.Arrange(new Rect(0, 0, taille, taille));
            logo.UpdateLayout();
            var bitmap = new RenderTargetBitmap(taille, taille, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(logo);
            var pixels = new byte[taille * taille * 4];
            bitmap.CopyPixels(pixels, taille * 4, 0);
            var orange = false;
            var anthracite = false;
            for (var i = 0; i < pixels.Length; i += 4)
            {
                var b = pixels[i]; var g = pixels[i + 1]; var r = pixels[i + 2];
                orange |= r > 210 && g > 70 && g < 170 && b < 100;
                anthracite |= r is > 10 and < 70 && g is > 20 and < 80 && b is > 30 and < 100;
            }
            return (orange, anthracite);
        });

        Assert.True(couleurs.orange, "Le rendu du logo doit contenir la chemise orange.");
        Assert.True(couleurs.anthracite, "Le rendu du logo doit contenir les lettres anthracite.");
    }
}
