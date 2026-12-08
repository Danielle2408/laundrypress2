using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Controls;

/// <summary>Convoyeur de suivi dont le vêtement se déplace au fil du traitement.</summary>
public partial class ConveyorStatus : UserControl
{
    public static readonly DependencyProperty StatutProperty = DependencyProperty.Register(
        nameof(Statut), typeof(StatutCommande), typeof(ConveyorStatus),
        new PropertyMetadata(StatutCommande.Recu, StatutChange));
    public static readonly DependencyProperty CompactProperty = DependencyProperty.Register(
        nameof(Compact), typeof(bool), typeof(ConveyorStatus), new PropertyMetadata(false, ApparenceChange));
    public static readonly DependencyProperty AnimerProperty = DependencyProperty.Register(
        nameof(Animer), typeof(bool), typeof(ConveyorStatus), new PropertyMetadata(true));

    private readonly List<FrameworkElement> _stations = [];
    private Path? _vetement;
    private TranslateTransform? _translation;
    private bool _apparu;
    private bool _decharge;
    private double _largeurPiste;

    public ConveyorStatus() => InitializeComponent();

    public StatutCommande Statut { get => (StatutCommande)GetValue(StatutProperty); set => SetValue(StatutProperty, value); }
    public bool Compact { get => (bool)GetValue(CompactProperty); set => SetValue(CompactProperty, value); }
    public bool Animer { get => (bool)GetValue(AnimerProperty); set => SetValue(AnimerProperty, value); }
    public string AutomationNom => $"Statut : {Statut.Libelle()}";

    private static void StatutChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var controle = (ConveyorStatus)d;
        AutomationProperties.SetName(controle, controle.AutomationNom);
        if (controle.IsLoaded) controle.Dessiner(animer: controle.Animer && controle._apparu);
    }

    private static void ApparenceChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var controle = (ConveyorStatus)d;
        if (controle.IsLoaded) controle.Dessiner(false);
    }

    private void Controle_Loaded(object sender, RoutedEventArgs e)
    {
        _decharge = false;
        Dispatcher.BeginInvoke(DessinerInitial);
    }

    private void DessinerInitial()
    {
        if (_decharge || !IsLoaded) return;
        Dessiner(animer: Animer);
        _apparu = true;
    }

    private void Controle_Unloaded(object sender, RoutedEventArgs e)
    {
        _decharge = true;
        if (_translation is not null) _translation.BeginAnimation(TranslateTransform.XProperty, null);
    }

    private void Controle_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (IsLoaded && Math.Abs(e.NewSize.Width - _largeurPiste) > 0.5) Dessiner(false);
    }

    private void Dessiner(bool animer)
    {
        if (!IsLoaded || ActualWidth <= 0) return;
        _largeurPiste = ActualWidth;
        Piste.Children.Clear();
        _stations.Clear();
        _vetement = null;
        _translation = null;

        var position = ConvoyeurHelper.PositionEtape(Statut);
        AutomationProperties.SetName(this, AutomationNom);
        var annule = position < 0;
        var marge = 8d;
        var largeur = Math.Max(0, Piste.ActualWidth - 2 * marge);
        var pas = largeur / 3d;
        var y = 16d;
        var gris = (Brush)FindResource("BrosseBordureSurvol");
        Libelles.ItemsSource = ConvoyeurHelper.Etapes.Select((libelle, index) => new
        {
            Libelle = libelle,
            Pinceau = index <= position && !annule
                ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(CouleursStatut.PourTexte((StatutCommande)index)))
                : gris
        }).ToArray();

        Piste.Children.Add(new System.Windows.Shapes.Line
        {
            X1 = marge, X2 = marge + largeur, Y1 = y, Y2 = y,
            Stroke = gris, StrokeThickness = 3
        });

        for (var i = 0; i < 4; i++)
        {
            var x = marge + pas * i;
            var atteint = !annule && i <= position;
            var couleur = atteint ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(CouleursStatut.PourIndicateur((StatutCommande)i))) : gris;
            var station = new Ellipse
            {
                Width = 14, Height = 14,
                Fill = atteint && i < position ? couleur : (Brush)FindResource("BrosseCarte"),
                Stroke = couleur,
                StrokeThickness = atteint && i == position ? 3 : 2
            };
            Canvas.SetLeft(station, x - 7); Canvas.SetTop(station, y - 7);
            Piste.Children.Add(station); _stations.Add(station);
        }

        Libelles.Visibility = Compact ? Visibility.Collapsed : Visibility.Visible;
        AnnuleTexte.Visibility = annule ? Visibility.Visible : Visibility.Collapsed;
        Grid.SetRow(AnnuleTexte, Compact ? 0 : 1);
        AnnuleTexte.VerticalAlignment = Compact ? VerticalAlignment.Center : VerticalAlignment.Top;
        if (annule) return;

        _vetement = new Path
        {
            Width = 16, Height = 16,
            Data = (Geometry)FindResource("IconeCintre"),
            Fill = Brushes.Transparent,
            Stroke = (Brush)FindResource("BrosseAccentSurvol"),
            StrokeThickness = 2,
            IsHitTestVisible = false,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        var point = marge + pas * position;
        _translation = new TranslateTransform(0, -8);
        _vetement.RenderTransform = _translation;
        Canvas.SetLeft(_vetement, point - _vetement.Width / 2);
        Canvas.SetTop(_vetement, y - _vetement.Height / 2);
        Piste.Children.Add(_vetement);
        if (animer)
        {
            var duree = _apparu ? 400 : Compact ? 250 : 600;
            var depart = !_apparu && position == 0 ? -24 : -pas * position;
            _translation.X = depart;
            var animation = new DoubleAnimation(depart, 0, TimeSpan.FromMilliseconds(duree))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            _translation.BeginAnimation(TranslateTransform.XProperty, animation);
        }
    }
}
