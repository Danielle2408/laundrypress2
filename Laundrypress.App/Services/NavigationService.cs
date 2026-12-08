using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Laundrypress.App.Helpers;
using Laundrypress.App.Views;

namespace Laundrypress.App.Services;

/// <summary>
/// Orchestre la navigation entre les écrans principaux avec transition en fondu glissant.
/// </summary>
public static class NavigationService
{
    private static readonly Dictionary<string, Func<UserControl>> _fabriques = new()
    {
        [Ecrans.Dashboard]    = () => new DashboardView(),
        [Ecrans.Depot]        = () => new DepotView(),
        [Ecrans.Commandes]    = () => new CommandesView(),
        [Ecrans.Retrait]      = () => new RetraitView(),
        [Ecrans.Caisse]       = () => new CaisseView(),
        [Ecrans.Incidents]    = () => new IncidentsView(),
        [Ecrans.Clients]      = () => new ClientsView(),
        [Ecrans.Tarifs]       = () => new TarifsView(),
        [Ecrans.Statistiques] = () => new StatistiquesView(),
        [Ecrans.Utilisateurs] = () => new UtilisateursView(),
        [Ecrans.Parametres]   = () => new ParametresView(),
        [Ecrans.Rappels]      = () => new RappelsView()
    };

    private static ContentControl? _zoneContenu;
    private static Storyboard? _animationEnCours;
    private static UserControl? _vueEnAnimation;

    /// <summary>
    /// Nom de l'écran actuellement affiché.
    /// </summary>
    public static string EcranCourant { get; private set; } = string.Empty;

    /// <summary>
    /// Déclenché à chaque navigation réussie avec le nom du nouvel écran.
    /// </summary>
    public static event EventHandler<string>? EcranChange;

    /// <summary>
    /// Lie le service au ContentControl central de la fenêtre principale.
    /// </summary>
    public static void Initialiser(ContentControl zoneContenu)
    {
        _zoneContenu = zoneContenu ?? throw new ArgumentNullException(nameof(zoneContenu));
    }

    /// <summary>
    /// Affiche l'écran demandé avec une transition de 300 ms (fondu + glissement de 20 px).
    /// Un nom inconnu affiche un message d'erreur sans faire planter l'application.
    /// </summary>
    public static void Naviguer(string nomEcran, object? parametre = null)
    {
        // Une navigation sans paramètre ou refusée ne doit jamais laisser fuiter
        // la valeur de l'écran précédent vers le suivant.
        ParametreNavigation.Effacer();
        if (string.IsNullOrWhiteSpace(nomEcran) || !_fabriques.TryGetValue(nomEcran, out var fabrique))
        {
            Journal.Erreur($"Tentative de navigation vers un écran inconnu : '{nomEcran}'");
            MessageService.Erreur($"L'écran demandé (« {nomEcran} ») est introuvable.");
            return;
        }

        if (!App.Auth.PeutAcceder(nomEcran))
        {
            Journal.Info($"Accès refusé à l'écran '{nomEcran}'.");
            NotificationService.Erreur("Accès refusé");
            return;
        }

        if (_zoneContenu is null)
        {
            Journal.Erreur($"NavigationService.Naviguer('{nomEcran}') appelé avant Initialiser().");
            return;
        }

        // Si l'utilisateur clique rapidement sur plusieurs menus, on stoppe
        // proprement la transition précédente pour éviter toute vue semi-transparente.
        ArreterTransitionEnCours();

        if (parametre is not null)
            ParametreNavigation.Deposer(parametre);

        var nouvelleVue = fabrique();
        var translation = new TranslateTransform(20, 0);
        nouvelleVue.RenderTransform = translation;
        nouvelleVue.Opacity = 0;

        _zoneContenu.Content = nouvelleVue;
        EcranCourant = nomEcran;
        EcranChange?.Invoke(null, nomEcran);

        LancerTransition(nouvelleVue, translation);
    }

    private static void LancerTransition(UserControl vue, TranslateTransform translation)
    {
        var duree = TimeSpan.FromMilliseconds(300);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        var animOpacite = new DoubleAnimation(0, 1, duree) { EasingFunction = ease };
        Storyboard.SetTarget(animOpacite, vue);
        Storyboard.SetTargetProperty(animOpacite, new PropertyPath(UIElement.OpacityProperty));

        var animGlissement = new DoubleAnimation(20, 0, duree) { EasingFunction = ease };
        Storyboard.SetTarget(animGlissement, vue);
        Storyboard.SetTargetProperty(
            animGlissement,
            new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));

        var storyboard = new Storyboard();
        storyboard.Children.Add(animOpacite);
        storyboard.Children.Add(animGlissement);

        storyboard.Completed += (_, _) =>
        {
            if (_animationEnCours != storyboard)
                return;

            storyboard.Remove(vue);
            vue.Opacity = 1;
            translation.X = 0;
            _animationEnCours = null;
            _vueEnAnimation = null;
        };

        _animationEnCours = storyboard;
        _vueEnAnimation = vue;
        storyboard.Begin(vue, true);
    }

    private static void ArreterTransitionEnCours()
    {
        if (_animationEnCours is null || _vueEnAnimation is null)
            return;

        _animationEnCours.Stop(_vueEnAnimation);
        _animationEnCours.Remove(_vueEnAnimation);
        _vueEnAnimation.Opacity = 1;
        _vueEnAnimation.RenderTransform = Transform.Identity;

        _animationEnCours = null;
        _vueEnAnimation = null;
    }
}
