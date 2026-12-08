using System.Buffers.Binary;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

public sealed class IcoWriterTests
{
    private static readonly int[] Tailles = [16, 24, 32, 48, 64, 256];
    private static readonly byte[] SignaturePng = [137, 80, 78, 71, 13, 10, 26, 10];

    [Fact]
    public void AssembleUnIcoValideAvecPlusieursImagesPng()
    {
        var png = SignaturePng.Concat(new byte[8]).ToArray();
        var ico = IcoWriter.Ecrire(Tailles.Select(t => (t, png)).ToArray());
        Assert.Equal((ushort)0, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(0, 2)));
        Assert.Equal((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2, 2)));
        Assert.Equal((ushort)Tailles.Length, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4, 2)));
        for (var i = 0; i < Tailles.Length; i++)
        {
            var entree = 6 + i * 16;
            Assert.Equal(Tailles[i] == 256 ? 0 : Tailles[i], ico[entree]);
            Assert.Equal(Tailles[i] == 256 ? 0 : Tailles[i], ico[entree + 1]);
            var longueur = BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(entree + 8, 4));
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(entree + 12, 4));
            Assert.Equal(SignaturePng, ico.AsSpan((int)offset, (int)longueur)[..8].ToArray());
        }
    }

    [Fact]
    public void IconeAppDuDepotEstLisibleEtContientAuMoinsQuatreTailles()
    {
        var chemin = Path.Combine(RacineDepot.Trouver(), "Laundrypress.App", "Resources", "app.ico");
        var ico = File.ReadAllBytes(chemin);
        Assert.True(ico.Length > 0);
        Assert.Equal((ushort)0, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(0, 2)));
        Assert.Equal((ushort)1, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2, 2)));
        var nombre = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4, 2));
        Assert.True(nombre >= 4);
        for (var i = 0; i < nombre; i++)
        {
            var entree = 6 + i * 16;
            var longueur = BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(entree + 8, 4));
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(entree + 12, 4));
            Assert.Equal(SignaturePng, ico.AsSpan((int)offset, (int)longueur)[..8].ToArray());
        }
        var tailles = Enumerable.Range(0, nombre).Select(i =>
        {
            var entree = 6 + i * 16;
            return (ico[entree] == 0 ? 256 : ico[entree], ico[entree + 1] == 0 ? 256 : ico[entree + 1]);
        }).ToArray();
        Assert.Contains((16, 16), tailles);
        Assert.Contains((256, 256), tailles);
        var entree256 = Enumerable.Range(0, nombre).First(i => ico[6 + i * 16] == 0 && ico[7 + i * 16] == 0);
        var png256 = ico.AsSpan((int)BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(6 + entree256 * 16 + 12, 4)),
            (int)BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(6 + entree256 * 16 + 8, 4))).ToArray();
        var couleursPresentes = ThreadSta.ExecuterEnStaSynchrone(() =>
        {
            using var flux = new MemoryStream(png256);
            var decoder = new PngBitmapDecoder(flux, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            var image = decoder.Frames[0];
            image.Freeze();
            var pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
            image.CopyPixels(pixels, image.PixelWidth * 4, 0);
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
        Assert.True(couleursPresentes.orange, "L'icône doit contenir la chemise orange.");
        Assert.True(couleursPresentes.anthracite, "L'icône doit contenir les lettres anthracite.");
    }

    [Fact(Skip = "Outil de génération : à lancer manuellement")]
    public void GenererIconeApp()
    {
        var pngs = GenererPngsSurSta();
        var ico = IcoWriter.Ecrire(pngs);
        var destination = Path.Combine(RacineDepot.Trouver(), "Laundrypress.App", "Resources", "app.ico");
        File.WriteAllBytes(destination, ico);
        Assert.True(new FileInfo(destination).Length > 0);
    }

    private static (int Taille, byte[] Png)[] GenererPngsSurSta() => ThreadSta.ExecuterEnStaSynchrone(() =>
    {
        WpfTestResources.Initialiser();
        var orange = Application.Current!.TryFindResource("CouleurPrimaire") is Color couleurOrange ? couleurOrange : Colors.Orange;
        var anthracite = Application.Current.TryFindResource("CouleurMenuFond") is Color couleurAnthracite ? couleurAnthracite : Colors.DarkSlateGray;
        var pinceauOrange = new SolidColorBrush(orange); pinceauOrange.Freeze();
        var pinceauAnthracite = new SolidColorBrush(anthracite); pinceauAnthracite.Freeze();
        var images = new List<(int Taille, byte[] Png)>();
        foreach (var taille in Tailles)
        {
            var simplifiee = taille < 32;
            var traces = LogoLPGeometrie.Creer(simplifiee);
            var visuel = new DrawingVisual();
            using (var dessin = visuel.RenderOpen())
            {
                dessin.DrawRoundedRectangle(pinceauAnthracite, null,
                    new Rect(0, 0, taille, taille), taille * 0.2, taille * 0.2);
                dessin.PushTransform(new ScaleTransform(taille / 100d, taille / 100d));
                dessin.DrawGeometry(pinceauOrange, new Pen(pinceauAnthracite, simplifiee ? 2.8 : 2.2), traces.Chemise);
                dessin.DrawGeometry(null, new Pen(pinceauAnthracite, simplifiee ? 2.4 : 1.5), traces.Details);
                dessin.DrawGeometry(pinceauAnthracite, null, traces.Lettres);
                dessin.Pop();
            }
            var rendu = new RenderTargetBitmap(taille, taille, 96, 96, PixelFormats.Pbgra32);
            rendu.Render(visuel);
            var encodeur = new PngBitmapEncoder();
            encodeur.Frames.Add(BitmapFrame.Create(rendu));
            using var flux = new MemoryStream();
            encodeur.Save(flux);
            images.Add((taille, flux.ToArray()));
        }
        return images.ToArray();
    });
}
