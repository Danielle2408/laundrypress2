using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Laundrypress.App.Helpers;

/// <summary>Valide, réduit et réencode les photos avant leur enregistrement dans la base.</summary>
public static class ImageHelper
{
    private const long TailleMaxOctets = 25L * 1024 * 1024;

    public static (int Largeur, int Hauteur) CalculerDimensions(int largeur, int hauteur, int largeurMax = 800)
    {
        if (largeur <= 0) throw new ArgumentException("La largeur doit être positive.", nameof(largeur));
        if (hauteur <= 0) throw new ArgumentException("La hauteur doit être positive.", nameof(hauteur));
        if (largeurMax <= 0) throw new ArgumentException("La largeur maximale doit être positive.", nameof(largeurMax));
        if (largeur <= largeurMax) return (largeur, hauteur);
        var hauteurReduite = Math.Max(1, (int)Math.Round((double)hauteur * largeurMax / largeur, MidpointRounding.AwayFromZero));
        return (largeurMax, hauteurReduite);
    }

    public static bool ExtensionAcceptee(string cheminOuExtension)
    {
        if (string.IsNullOrWhiteSpace(cheminOuExtension)) return false;
        var extension = cheminOuExtension.StartsWith('.') && !cheminOuExtension.Contains('/') && !cheminOuExtension.Contains('\\')
            ? cheminOuExtension
            : Path.GetExtension(cheminOuExtension);
        return extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".png", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".bmp", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".gif", StringComparison.OrdinalIgnoreCase);
    }

    public static byte[] Redimensionner(byte[] source, int largeurMax = 800, int qualite = 80)
    {
        if (source is null || source.Length == 0) throw new ImageInvalideException();
        if (largeurMax <= 0) throw new ArgumentOutOfRangeException(nameof(largeurMax));
        qualite = Math.Clamp(qualite, 1, 100);

        try
        {
            var orientation = 1;
            int largeurOrigine;
            int hauteurOrigine;
            using (var metadataStream = new MemoryStream(source, writable: false))
            {
                var decoder = BitmapDecoder.Create(metadataStream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                var frame = decoder.Frames[0];
                largeurOrigine = frame.PixelWidth;
                hauteurOrigine = frame.PixelHeight;
                try
                {
                    if (frame.Metadata is BitmapMetadata metadata && metadata.ContainsQuery("/app1/ifd/{ushort=274}"))
                        orientation = Convert.ToInt32(metadata.GetQuery("/app1/ifd/{ushort=274}"));
                }
                catch
                {
                    // Les métadonnées EXIF sont facultatives ; une photo lisible reste exploitable si elles sont abîmées.
                    orientation = 1;
                }
            }

            var orientationEchangeAxes = orientation is 5 or 6 or 7 or 8;
            var largeurDecode = largeurOrigine;
            if (orientationEchangeAxes && hauteurOrigine > largeurMax)
                largeurDecode = Math.Min(largeurOrigine, Math.Max(1, (int)Math.Ceiling((double)largeurMax * largeurOrigine / hauteurOrigine)));
            else if (!orientationEchangeAxes && largeurOrigine > largeurMax)
                largeurDecode = largeurMax;

            BitmapSource image;
            using (var imageStream = new MemoryStream(source, writable: false))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = largeurDecode;
                bitmap.StreamSource = imageStream;
                bitmap.EndInit();
                bitmap.Freeze();
                image = AppliquerOrientation(bitmap, orientation);
            }

            var dimensions = CalculerDimensions(image.PixelWidth, image.PixelHeight, largeurMax);
            var visuel = new DrawingVisual();
            using (var dessin = visuel.RenderOpen())
            {
                // Le remplissage blanc préserve l'apparence des PNG transparents après encodage JPEG.
                dessin.DrawRectangle(Brushes.White, null, new Rect(0, 0, dimensions.Largeur, dimensions.Hauteur));
                dessin.DrawImage(image, new Rect(0, 0, dimensions.Largeur, dimensions.Hauteur));
            }

            var rendu = new RenderTargetBitmap(dimensions.Largeur, dimensions.Hauteur, 96, 96, PixelFormats.Pbgra32);
            rendu.Render(visuel);
            rendu.Freeze();

            using var sortie = new MemoryStream();
            var encodeur = new JpegBitmapEncoder { QualityLevel = qualite };
            encodeur.Frames.Add(BitmapFrame.Create(rendu));
            encodeur.Save(sortie);
            return sortie.ToArray();
        }
        catch (ImageInvalideException) { throw; }
        catch (Exception ex)
        {
            throw new ImageInvalideException(ex);
        }
    }

    public static async Task<byte[]> RedimensionnerFichierAsync(string chemin)
    {
        if (!ExtensionAcceptee(chemin)) throw new InvalidDataException("Format d'image non pris en charge");
        var information = new FileInfo(chemin);
        if (information.Length > TailleMaxOctets) throw new InvalidDataException("Fichier trop volumineux (25 Mo maximum)");
        var source = await File.ReadAllBytesAsync(chemin).ConfigureAwait(false);
        return await ThreadSta.ExecuterEnSta(() => Redimensionner(source)).ConfigureAwait(false);
    }

    public static BitmapImage? VersBitmapImage(byte[]? donnees)
    {
        if (donnees is null || donnees.Length == 0) return null;
        try
        {
            using var flux = new MemoryStream(donnees, writable: false);
            var image = new BitmapImage();
            image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.StreamSource = flux;
            image.EndInit(); image.Freeze();
            return image;
        }
        catch (Exception ex) { Journal.Erreur("Impossible de décoder l'image", ex); return null; }
    }

    private static BitmapSource AppliquerOrientation(BitmapSource source, int orientation)
    {
        if (orientation is < 2 or > 8) return source;
        Transform transformation = orientation switch
        {
            2 => new ScaleTransform(-1, 1),
            3 => new RotateTransform(180),
            4 => new ScaleTransform(1, -1),
            5 => CreerTransformGroup(new RotateTransform(90), new ScaleTransform(-1, 1)),
            6 => new RotateTransform(90),
            7 => CreerTransformGroup(new RotateTransform(90), new ScaleTransform(1, -1)),
            8 => new RotateTransform(270),
            _ => Transform.Identity
        };
        var resultat = new TransformedBitmap(source, transformation);
        resultat.Freeze();
        return resultat;
    }

    private static TransformGroup CreerTransformGroup(Transform premier, Transform second)
    {
        var groupe = new TransformGroup(); groupe.Children.Add(premier); groupe.Children.Add(second); groupe.Freeze(); return groupe;
    }
}
