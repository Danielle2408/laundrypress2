using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Controls;

/// <summary>Logo LaundryPress vectoriel dont la variante s'adapte à la taille.</summary>
public partial class LogoLP : UserControl
{
    public static readonly DependencyProperty TailleProperty = DependencyProperty.Register(
        nameof(Taille), typeof(double), typeof(LogoLP), new FrameworkPropertyMetadata(96d, TailleChangee));

    public LogoLP()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Actualiser();
        Actualiser();
    }

    public double Taille { get => (double)GetValue(TailleProperty); set => SetValue(TailleProperty, value); }
    public bool EstSimplifie => Math.Min(ActualWidth > 0 ? ActualWidth : Taille, ActualHeight > 0 ? ActualHeight : Taille) < 32;

    private static void TailleChangee(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is LogoLP logo)
        {
            logo.Width = logo.Taille;
            logo.Height = logo.Taille;
            logo.Actualiser();
        }
    }

    private void Actualiser()
    {
        var traces = TracesLogoLP.Creer(EstSimplifie, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        Silhouette.Data = traces.Chemise;
        Lettres.Data = traces.Lettres;
        Details.Data = traces.Details;
    }
}
