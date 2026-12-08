using OpenCvSharp;
using System.IO;

namespace Laundrypress.App.Services.Scan;

/// <summary>Décode une facture QR depuis un fichier ou des octets sans accéder à une caméra.</summary>
public sealed class DecodeurQrImage
{
    public string? DecoderFichier(string chemin)
    {
        try { return Decoder(File.ReadAllBytes(chemin)); }
        catch { return null; }
    }

    public string? Decoder(byte[] octets)
    {
        if (octets is not { Length: > 0 }) return null;
        try
        {
            using var image = Cv2.ImDecode(octets, ImreadModes.Color);
            if (image.Empty()) return null;
            using var detecteur = new QRCodeDetector();
            using var travail = new Mat();
            foreach (var facteur in new[] { 1d, 1.5, 2d, 0.5 })
            {
                if (facteur == 1) image.CopyTo(travail);
                else Cv2.Resize(image, travail, new Size(), facteur, facteur, InterpolationFlags.Cubic);
                var resultat = detecteur.DetectAndDecode(travail, out _);
                if (!string.IsNullOrWhiteSpace(resultat)) return resultat;
                using var gris = new Mat();
                Cv2.CvtColor(travail, gris, ColorConversionCodes.BGR2GRAY);
                using var clahe = Cv2.CreateCLAHE(2.0, new Size(8, 8));
                using var renforcee = new Mat();
                clahe.Apply(gris, renforcee);
                resultat = detecteur.DetectAndDecode(renforcee, out _);
                if (!string.IsNullOrWhiteSpace(resultat)) return resultat;
            }
        }
        catch { return null; }
        return null;
    }
}
