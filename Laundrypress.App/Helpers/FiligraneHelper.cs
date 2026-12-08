using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Laundrypress.App.Helpers;

/// <summary>Produit une image de marque discrète sur STA, mise en cache pour éviter un rendu par facture.</summary>
public static class FiligraneHelper
{
    private static readonly object Verrou = new();
    private static readonly Dictionary<int, byte[]> Cache = [];

    public static byte[] ObtenirPng(int taille = 1200)
    {
        lock (Verrou) if (Cache.TryGetValue(taille, out var png)) return png;
        var genere = ThreadSta.ExecuterEnStaSynchrone(() => Generer(taille, true));
        lock (Verrou) { Cache[taille] = genere; return genere; }
    }

    public static byte[] ObtenirLogoPetit(int taille = 128) => ThreadSta.ExecuterEnStaSynchrone(() => Generer(taille, false));

    private static byte[] Generer(int taille, bool filigrane)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            var b = Application.Current?.TryFindResource("BrossePrimaire") as Brush ?? Brushes.DarkOrange;
            var t = Application.Current?.TryFindResource("BrosseTexteSurPrimaire") as Brush ?? Brushes.DarkSlateGray;
            b = b.Clone(); t = t.Clone();
            if (filigrane) dc.PushOpacity(0.07);
            dc.PushTransform(new ScaleTransform(taille / 100d, taille / 100d));
            var logo = LogoLPGeometrie.Creer(false);
            dc.DrawGeometry(b, null, logo.Chemise);
            dc.DrawGeometry(t, null, logo.Lettres);
            dc.DrawGeometry(t, new Pen(t, 1.5), logo.Details);
            dc.Pop();
            if (filigrane) dc.Pop();
        }
        var bitmap = new RenderTargetBitmap(taille, taille, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var flux = new MemoryStream(); encoder.Save(flux); return flux.ToArray();
    }
}
