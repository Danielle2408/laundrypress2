using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Laundrypress.App.Helpers;

public sealed class InverseBoolVisibiliteConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is bool b && b ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class ZeroVersVisibiliteConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is int i && i == 0 ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class NullInverseVisibiliteConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is null ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class TextePresentVersVisibiliteConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is string texte && !string.IsNullOrWhiteSpace(texte) ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class NullVersVisibiliteConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is null ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class ModePaiementLibelleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is Laundrypress.App.Models.ModePaiement mode ? mode.Libelle() : string.Empty;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class EnumEgalConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => Equals(value, parameter);
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value is true ? parameter : Binding.DoNothing;
}

public sealed class SoldeVersPinceauConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        Application.Current?.TryFindResource(value is true ? "BrosseSucces" : "BrosseDanger") ?? System.Windows.Media.Brushes.Black;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class ModePaiementPinceauConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var cle = value is Laundrypress.App.Models.ModePaiement mode ? mode switch
        {
            Laundrypress.App.Models.ModePaiement.Especes => "BrosseSuccesClair",
            Laundrypress.App.Models.ModePaiement.MobileMoney => "BrosseInfoClair",
            Laundrypress.App.Models.ModePaiement.Carte => "BrosseAccentClair",
            _ => "BrosseFondApp"
        } : "BrosseFondApp";
        return Application.Current?.TryFindResource(cle) ?? System.Windows.Media.Brushes.Transparent;
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class ModePaiementIconeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var cle = value is Laundrypress.App.Models.ModePaiement mode ? mode switch
        {
            Laundrypress.App.Models.ModePaiement.Especes => "IconeCaisse",
            Laundrypress.App.Models.ModePaiement.MobileMoney => "IconeTelephone",
            Laundrypress.App.Models.ModePaiement.Carte => "IconeCarteBancaire",
            _ => "IconeInfo"
        } : "IconeInfo";
        return Application.Current?.TryFindResource(cle) ?? Geometry.Empty;
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class RetardVersPinceauConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        Application.Current?.TryFindResource(value is true ? "BrosseDanger" : "BrosseTexte") ?? System.Windows.Media.Brushes.Black;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}
