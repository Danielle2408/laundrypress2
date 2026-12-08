using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Controls;

public partial class BarreEtapes : UserControl
{
    public static readonly DependencyProperty EtapesProperty = DependencyProperty.Register(nameof(Etapes), typeof(IReadOnlyList<string>), typeof(BarreEtapes), new PropertyMetadata(Array.Empty<string>(), Changement));
    public static readonly DependencyProperty EtapeCouranteProperty = DependencyProperty.Register(nameof(EtapeCourante), typeof(int), typeof(BarreEtapes), new PropertyMetadata(0, Changement));
    public static readonly DependencyProperty EtapeMaxAtteinteProperty = DependencyProperty.Register(nameof(EtapeMaxAtteinte), typeof(int), typeof(BarreEtapes), new PropertyMetadata(0, Changement));
    public event EventHandler<int>? EtapeDemandee;
    public IReadOnlyList<string> Etapes { get => (IReadOnlyList<string>)GetValue(EtapesProperty); set => SetValue(EtapesProperty, value); }
    public int EtapeCourante { get => (int)GetValue(EtapeCouranteProperty); set => SetValue(EtapeCouranteProperty, value); }
    public int EtapeMaxAtteinte { get => (int)GetValue(EtapeMaxAtteinteProperty); set => SetValue(EtapeMaxAtteinteProperty, value); }

    public BarreEtapes() { InitializeComponent(); Loaded += (_, _) => Reconstruire(); }

    private static void Changement(DependencyObject d, DependencyPropertyChangedEventArgs e)
    { if (d is BarreEtapes barre && barre.IsLoaded) barre.Reconstruire(); }

    private void Reconstruire()
    {
        Pastilles.Children.Clear();
        var etapes = Etapes?.Take(3).ToArray() ?? [];
        for (var index = 0; index < etapes.Length; index++)
        {
            var numero = index;
            var bouton = new Button { Style = (Style)FindResource("BoutonLien"), IsEnabled = numero < EtapeMaxAtteinte, Padding = new Thickness(0), Margin = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Top, Tag = numero };
            bouton.Click += (_, _) => EtapeDemandee?.Invoke(this, numero);
            bouton.SetValue(AutomationProperties.NameProperty, $"Étape {numero + 1} sur {etapes.Length} : {etapes[numero]}");
            var colonne = new StackPanel { Width = 96, HorizontalAlignment = HorizontalAlignment.Center };
            var pastille = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), HorizontalAlignment = HorizontalAlignment.Center, Background = (Brush)FindResource(numero <= EtapeCourante ? "BrossePrimaire" : "BrosseFondDesactive") };
            if (numero < EtapeCourante)
                pastille.Child = new System.Windows.Shapes.Path
                {
                    Data = Geometry.Parse("M 7,16 L 13,22 L 25,10"),
                    Stroke = (Brush)FindResource("BrosseTexteSurPrimaire"),
                    StrokeThickness = 2.5,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            else
                pastille.Child = new TextBlock { Text = (numero + 1).ToString(), Foreground = (Brush)FindResource(numero <= EtapeCourante ? "BrosseTexteSurPrimaire" : "BrosseTexteSecondaire"), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            colonne.Children.Add(pastille);
            colonne.Children.Add(new TextBlock { Text = etapes[numero], Style = (Style)FindResource("StyleLegende"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0), Foreground = (Brush)FindResource(numero == EtapeCourante ? "BrosseAccentSurvol" : "BrosseTexteSecondaire"), FontWeight = numero == EtapeCourante ? FontWeights.SemiBold : FontWeights.Normal });
            bouton.Content = colonne;
            Pastilles.Children.Add(bouton);
        }
        Dispatcher.BeginInvoke(RecalerLigne, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void Racine_SizeChanged(object sender, SizeChangedEventArgs e) => RecalerLigne();

    private void RecalerLigne()
    {
        var largeur = Math.Max(0, Racine.ActualWidth - 96);
        LigneFond.Width = largeur;
        var cible = largeur * (EtapesDepotFraction());
        LigneRemplie.BeginAnimation(WidthProperty, new DoubleAnimation(cible, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    private double EtapesDepotFraction() => EtapesDepot.Fraction(EtapeCourante);
}
