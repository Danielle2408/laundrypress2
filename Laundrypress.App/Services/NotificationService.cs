using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Services;

/// <summary>
/// Gère l'affichage des notifications non bloquantes (toasts) en haut à droite.
/// Chaque notification glisse en 300 ms et disparaît automatiquement après 3 secondes.
/// </summary>
public static class NotificationService
{
    private static readonly List<Panel> _conteneurs = [];

    /// <summary>
    /// Enregistre une zone d'affichage de notifications (par exemple dans MainWindow).
    /// </summary>
    public static void Initialiser(Panel zoneNotifications)
    {
        ArgumentNullException.ThrowIfNull(zoneNotifications);

        if (!_conteneurs.Contains(zoneNotifications))
            _conteneurs.Add(zoneNotifications);
    }

    /// <summary>
    /// Retire une zone d'affichage lorsqu'une fenêtre secondaire se ferme.
    /// </summary>
    public static void Desinscrire(Panel zoneNotifications)
    {
        _conteneurs.Remove(zoneNotifications);
    }

    public static void Succes(string message) => Afficher(message, TypeToast.Succes);
    public static void Succes(string message, string texteAction, Action action) => Afficher(message, TypeToast.Succes, texteAction, action);

    public static void Erreur(string message) => Afficher(message, TypeToast.Erreur);

    public static void Info(string message) => Afficher(message, TypeToast.Info);

    private enum TypeToast
    {
        Succes,
        Erreur,
        Info
    }

    private static void Afficher(string message, TypeToast type, string? texteAction = null, Action? action = null)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null)
            return;

        if (!dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(() => CreerEtAfficherToast(message, type, texteAction, action));
            return;
        }

        CreerEtAfficherToast(message, type, texteAction, action);
    }

    private static void CreerEtAfficherToast(string message, TypeToast type, string? texteAction = null, Action? action = null)
    {
        var conteneur = _conteneurs.LastOrDefault();
        if (conteneur is null)
            return;

        var (brosseAccent, brosseFondIcone, cleIcone) = type switch
        {
            TypeToast.Succes => ("BrosseSucces", "BrosseSuccesClair", "IconeSucces"),
            TypeToast.Erreur => ("BrosseDanger", "BrosseDangerClair", "IconeErreur"),
            _                => ("BrosseInfo",   "BrosseInfoClair",   "IconeInfo")
        };

        var app = Application.Current;
        var accent = app.TryFindResource(brosseAccent) as Brush ?? Brushes.Teal;
        var fondIcone = app.TryFindResource(brosseFondIcone) as Brush ?? Brushes.White;
        var geometrieIcone = app.TryFindResource(cleIcone) as Geometry;

        var grille = new Grid();
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grille.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        // Pastille d'icône colorée à gauche
        var pastille = new Border
        {
            Width = 32,
            Height = 32,
            CornerRadius = new CornerRadius(16),
            Background = fondIcone,
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new Path
            {
                Data = geometrieIcone,
                Width = 16,
                Height = 16,
                Stretch = Stretch.Uniform,
                Stroke = accent,
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };
        Grid.SetColumn(pastille, 0);
        grille.Children.Add(pastille);

        // Texte du toast
        var texte = new TextBlock
        {
            Text = message,
            FontFamily = app.TryFindResource("PolicePrincipale") as FontFamily ?? new FontFamily("Segoe UI"),
            FontSize = 14,
            Foreground = app.TryFindResource("BrosseTexte") as Brush ?? Brushes.Black,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center
        };
        var contenu = new StackPanel();
        contenu.Children.Add(texte);
        if (!string.IsNullOrWhiteSpace(texteAction) && action is not null)
        {
            var boutonAction = new Button { Content = texteAction, HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(0, 4, 0, 0), BorderThickness = new Thickness(0), Background = Brushes.Transparent, Foreground = accent, FontWeight = FontWeights.SemiBold };
            boutonAction.Click += (_, _) => { try { action(); } catch (Exception ex) { Journal.Erreur("Action de notification impossible", ex); } };
            contenu.Children.Add(boutonAction);
        }
        Grid.SetColumn(contenu, 1);
        grille.Children.Add(contenu);

        // Carte du toast avec barre colorée à gauche
        var carte = new Border
        {
            Width = 340,
            Margin = new Thickness(0, 0, 0, 8),
            Padding = new Thickness(14, 12, 12, 12),
            CornerRadius = new CornerRadius(10),
            Background = app.TryFindResource("BrosseCarte") as Brush ?? Brushes.White,
            BorderBrush = accent,
            BorderThickness = new Thickness(4, 1, 1, 1),
            Effect = new DropShadowEffect
            {
                BlurRadius = 14,
                ShadowDepth = 2,
                Opacity = 0.12,
                Color = Color.FromRgb(0x1F, 0x2D, 0x3D)
            },
            Child = grille
        };

        var ferme = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };

        void FermerToast()
        {
            if (ferme)
                return;
            ferme = true;
            timer.Stop();

            var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(220));
            fadeOut.Completed += (_, _) => conteneur.Children.Remove(carte);
            carte.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        // Bouton discret pour fermer manuellement avant les 3 secondes
        var boutonFermer = new Button
        {
            Style = app.TryFindResource("BoutonIconeRond") as Style,
            Width = 28,
            Height = 28,
            BorderThickness = new Thickness(0),
            Margin = new Thickness(8, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Content = new Path
            {
                Data = app.TryFindResource("IconeFermer") as Geometry,
                Width = 12,
                Height = 12,
                Stretch = Stretch.Uniform,
                Stroke = app.TryFindResource("BrosseTexteSecondaire") as Brush ?? Brushes.Gray,
                StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            }
        };
        boutonFermer.Click += (_, _) => FermerToast();
        Grid.SetColumn(boutonFermer, 2);
        grille.Children.Add(boutonFermer);

        conteneur.Children.Insert(0, carte);

        Animations.FadeIn(carte, 300);
        Animations.SlideIn(carte, 24, 300);

        timer.Tick += (_, _) => FermerToast();
        timer.Start();
    }
}
