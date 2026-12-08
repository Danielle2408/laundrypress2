using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Laundrypress.App.Helpers;

namespace Laundrypress.Tests;

public class ImageHelperTests
{
    [Theory]
    [InlineData(1600, 800, 800, 400)]
    [InlineData(400, 200, 400, 200)]
    [InlineData(800, 400, 800, 400)]
    [InlineData(600, 1200, 600, 1200)]
    [InlineData(1600, 1, 800, 1)]
    public void CalculerDimensions_ConserveRatioEtNeRedimensionneQueVersLeBas(int w, int h, int attenduW, int attenduH)
    {
        Assert.Equal((attenduW, attenduH), ImageHelper.CalculerDimensions(w, h));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(20, 0)]
    [InlineData(20, 20, 0)]
    public void CalculerDimensions_DimensionsInvalides_LeveArgumentException(int w, int h, int max = 800) =>
        Assert.Throws<ArgumentException>(() => ImageHelper.CalculerDimensions(w, h, max));

    [Theory]
    [InlineData("photo.JPG", true)]
    [InlineData("photo.jpeg", true)]
    [InlineData("photo.PNG", true)]
    [InlineData("photo.bmp", true)]
    [InlineData("photo.gif", true)]
    [InlineData("photo.webp", false)]
    [InlineData("", false)]
    public void ExtensionAcceptee_ValideLesFormatsAttendus(string extension, bool attendu) =>
        Assert.Equal(attendu, ImageHelper.ExtensionAcceptee(extension));

    [Fact]
    public void Redimensionner_EncodeJpegEtLimiteLaLargeur()
    {
        var source = ThreadSta.ExecuterEnStaSynchrone(() => CreerPng(2000, 1000, Colors.CornflowerBlue));

        var resultat = ThreadSta.ExecuterEnStaSynchrone(() => ImageHelper.Redimensionner(source));
        var dimensions = ThreadSta.ExecuterEnStaSynchrone(() => LireDimensions(resultat));

        Assert.Equal((800, 400), dimensions);
        Assert.Equal(0xFF, resultat[0]);
        Assert.Equal(0xD8, resultat[1]);
        Assert.Equal(0xFF, resultat[2]);
        Assert.True(resultat.Length < source.Length);
    }

    [Fact]
    public void Redimensionner_PngTransparent_CompositeSurUnFondBlanc()
    {
        var source = ThreadSta.ExecuterEnStaSynchrone(CreerPngTransparent);
        var resultat = ThreadSta.ExecuterEnStaSynchrone(() => ImageHelper.Redimensionner(source));
        var pixelCoin = ThreadSta.ExecuterEnStaSynchrone(() => LirePixel(resultat, 0, 0));

        Assert.InRange(pixelCoin.R, (byte)245, byte.MaxValue);
        Assert.InRange(pixelCoin.G, (byte)245, byte.MaxValue);
        Assert.InRange(pixelCoin.B, (byte)245, byte.MaxValue);
    }

    [Fact]
    public void Redimensionner_DonneesInvalides_LeveExceptionMetier()
    {
        var exception = Assert.Throws<ImageInvalideException>(() =>
            ThreadSta.ExecuterEnStaSynchrone(() => ImageHelper.Redimensionner([1, 2, 3, 4])));
        Assert.Equal("Ce fichier n'est pas une image valide", exception.Message);
    }

    private static byte[] CreerPng(int largeur, int hauteur, Color couleur)
    {
        var bitmap = new WriteableBitmap(largeur, hauteur, 96, 96, PixelFormats.Bgra32, null);
        var pixels = new byte[largeur * hauteur * 4];
        var aleatoire = new Random(42);
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)aleatoire.Next(256);
            pixels[i + 1] = (byte)aleatoire.Next(256);
            pixels[i + 2] = (byte)aleatoire.Next(256);
            pixels[i + 3] = couleur.A;
        }
        bitmap.WritePixels(new System.Windows.Int32Rect(0, 0, largeur, hauteur), pixels, largeur * 4, 0);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var flux = new MemoryStream(); encoder.Save(flux); return flux.ToArray();
    }

    private static byte[] CreerPngTransparent()
    {
        var bitmap = new WriteableBitmap(40, 40, 96, 96, PixelFormats.Bgra32, null);
        var pixels = new byte[40 * 40 * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 0; pixels[i + 1] = 0; pixels[i + 2] = 0; pixels[i + 3] = 0;
        }
        bitmap.WritePixels(new System.Windows.Int32Rect(0, 0, 40, 40), pixels, 40 * 4, 0);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var flux = new MemoryStream(); encoder.Save(flux); return flux.ToArray();
    }

    private static (byte R, byte G, byte B) LirePixel(byte[] donnees, int x, int y)
    {
        var bitmap = (BitmapSource)BitmapFrame.Create(new MemoryStream(donnees));
        var pixel = new byte[4];
        bitmap.CopyPixels(new System.Windows.Int32Rect(x, y, 1, 1), pixel, 4, 0);
        return (pixel[2], pixel[1], pixel[0]);
    }

    private static (int Largeur, int Hauteur) LireDimensions(byte[] donnees)
    {
        using var flux = new MemoryStream(donnees);
        var decoder = BitmapDecoder.Create(flux, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        return (decoder.Frames[0].PixelWidth, decoder.Frames[0].PixelHeight);
    }
}
