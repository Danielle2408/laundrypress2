using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Laundrypress.App.Controls;

/// <summary>
/// Carte réutilisable en forme de classeur (section 7.4 du cahier des charges) :
/// coins arrondis de 12 px, petit onglet en haut à gauche, liseré d'accent à gauche
/// lorsqu'elle est sélectionnée et résumé qui s'ouvre au survol (250 ms, hauteur + fondu).
/// Conçue pour rester fluide dans une liste virtualisée de 200+ éléments sans scintillement.
/// </summary>
public partial class FolderCard : UserControl
{
    private const int DureeAnimationMs = 250;
    private const int DelaiIntentionSurvolMs = 75;

    private readonly DispatcherTimer _timerOuverture;
    private bool _survolEnCours;
    private bool _estOuvert;

    public static readonly DependencyProperty TitreProperty =
        DependencyProperty.Register(
            nameof(Titre),
            typeof(string),
            typeof(FolderCard),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty SousTitreProperty =
        DependencyProperty.Register(
            nameof(SousTitre),
            typeof(string),
            typeof(FolderCard),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ContenuProperty =
        DependencyProperty.Register(
            nameof(Contenu),
            typeof(object),
            typeof(FolderCard),
            new PropertyMetadata(null));

    public static readonly DependencyProperty EstSelectionneProperty =
        DependencyProperty.Register(
            nameof(EstSelectionne),
            typeof(bool),
            typeof(FolderCard),
            new PropertyMetadata(false));

    public FolderCard()
    {
        InitializeComponent();

        // Légère temporisation avant ouverture pour éviter le scintillement
        // lorsque la souris traverse rapidement plusieurs cartes d'affilée.
        _timerOuverture = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(DelaiIntentionSurvolMs)
        };
        _timerOuverture.Tick += (_, _) =>
        {
            _timerOuverture.Stop();
            if (_survolEnCours)
                AnimerZoneResume(ouvrir: true);
        };

        // Réinitialise l'état replié quand la carte est recyclée par le VirtualizingStackPanel
        DataContextChanged += (_, _) => ReinitialiserImmediatement();
        Unloaded += (_, _) => ReinitialiserImmediatement();
    }

    public string Titre
    {
        get => (string)GetValue(TitreProperty);
        set => SetValue(TitreProperty, value);
    }

    public string SousTitre
    {
        get => (string)GetValue(SousTitreProperty);
        set => SetValue(SousTitreProperty, value);
    }

    public object? Contenu
    {
        get => GetValue(ContenuProperty);
        set => SetValue(ContenuProperty, value);
    }

    public bool EstSelectionne
    {
        get => (bool)GetValue(EstSelectionneProperty);
        set => SetValue(EstSelectionneProperty, value);
    }

    private void Racine_MouseEnter(object sender, MouseEventArgs e)
    {
        _survolEnCours = true;

        // Si une fermeture était en cours, on rouvre immédiatement sans attendre la temporisation
        if (_estOuvert || EchelleResume.ScaleY > 0.05)
        {
            _timerOuverture.Stop();
            AnimerZoneResume(ouvrir: true);
            return;
        }

        _timerOuverture.Stop();
        _timerOuverture.Start();
    }

    private void Racine_MouseLeave(object sender, MouseEventArgs e)
    {
        _survolEnCours = false;
        _timerOuverture.Stop();
        AnimerZoneResume(ouvrir: false);
    }

    private void AnimerZoneResume(bool ouvrir)
    {
        if (_estOuvert == ouvrir)
            return;

        _estOuvert = ouvrir;

        var cible = ouvrir ? 1.0 : 0.0;
        var duree = TimeSpan.FromMilliseconds(DureeAnimationMs);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        var animHauteur = new DoubleAnimation
        {
            To = cible,
            Duration = duree,
            EasingFunction = ease
        };
        var animOpacite = new DoubleAnimation
        {
            To = cible,
            Duration = duree,
            EasingFunction = ease
        };

        animHauteur.Completed += (_, _) =>
        {
            // Libère l'animation une fois terminée si aucun changement d'état n'a suivi
            if (_estOuvert == ouvrir)
            {
                EchelleResume.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                EchelleResume.ScaleY = cible;
            }
        };

        animOpacite.Completed += (_, _) =>
        {
            if (_estOuvert == ouvrir)
            {
                ZoneResume.BeginAnimation(OpacityProperty, null);
                ZoneResume.Opacity = cible;
            }
        };

        EchelleResume.BeginAnimation(ScaleTransform.ScaleYProperty, animHauteur, HandoffBehavior.SnapshotAndReplace);
        ZoneResume.BeginAnimation(OpacityProperty, animOpacite, HandoffBehavior.SnapshotAndReplace);
    }

    private void ReinitialiserImmediatement()
    {
        _survolEnCours = false;
        _timerOuverture.Stop();
        _estOuvert = false;

        EchelleResume.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        EchelleResume.ScaleY = 0.0;

        ZoneResume.BeginAnimation(OpacityProperty, null);
        ZoneResume.Opacity = 0.0;
    }
}
