using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Laundrypress.App.Helpers;

/// <summary>Convertit une photo en bitmap prêt pour le partage entre threads WPF.</summary>
public sealed class OctetsVersImageConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not byte[] octets || octets.Length == 0) return null;
        try
        {
            var largeur = int.TryParse(parameter?.ToString(), out var l) ? Math.Clamp(l, 1, 4096) : 96;
            using var flux = new MemoryStream(octets, writable: false);
            var image = new BitmapImage();
            image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = largeur;
            image.StreamSource = flux; image.EndInit(); image.Freeze();
            return image;
        }
        catch (Exception ex)
        {
            Journal.Erreur("Impossible de décoder une photo de commande", ex);
            return null;
        }
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
