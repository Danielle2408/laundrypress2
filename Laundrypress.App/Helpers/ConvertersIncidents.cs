using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using Laundrypress.App.Models;

namespace Laundrypress.App.Helpers;

public sealed class TypeIncidentLibelleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is TypeIncident t ? IncidentVisuel.PourType(t).Libelle : string.Empty;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class TypeIncidentCouleurConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => Brosse(value is TypeIncident t ? IncidentVisuel.PourType(t).CleCouleur : "BrosseTexteSecondaire");
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    internal static Brush Brosse(string cle) => Application.Current?.TryFindResource(cle) as Brush ?? Brushes.Transparent;
}

public sealed class TypeIncidentIconeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => Application.Current?.TryFindResource(value is TypeIncident t ? IncidentVisuel.PourType(t).CleIcone : "IconeInfo") as Geometry ?? Geometry.Empty;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class IncidentEtatTexteConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => IncidentVisuel.PourEtat(value is true).Libelle;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class IncidentEtatCouleurConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => TypeIncidentCouleurConverter.Brosse(IncidentVisuel.PourEtat(value is true).CleCouleur);
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class IncidentEtatFondConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        TypeIncidentCouleurConverter.Brosse(value is true ? "BrosseSuccesClair" : "BrosseDangerClair");
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class TexteTronqueConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => TexteHelper.Tronquer(value as string, int.TryParse(parameter?.ToString(), out var max) ? max : 60);
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class DateHeureIncidentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is DateTime date ? $"{FormatDate.Court(date)} · {date:HH:mm}" : string.Empty;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class JoursAbandonCouleurConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not int jours || !int.TryParse(parameter?.ToString(), out var seuil)) return TypeIncidentCouleurConverter.Brosse("BrosseDangerClair");
        return TypeIncidentCouleurConverter.Brosse(jours > seuil * 2 ? "BrosseDangerClair" : "BrosseAccentClair");
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class JoursAbandonCouleurMultiConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        var jours = values.Length > 0 && values[0] is int j ? j : 0;
        var seuil = values.Length > 1 && values[1] is int s ? s : 30;
        return TypeIncidentCouleurConverter.Brosse(jours > seuil * 2 ? "BrosseDangerClair" : "BrosseAccentClair");
    }
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
}

public sealed class IncidentIdMisEnEvidenceConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length > 1 && values[0] is int id && values[1] is int cible && id == cible;
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
