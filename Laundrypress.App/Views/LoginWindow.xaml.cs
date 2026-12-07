using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Laundrypress.App.Helpers;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>Fenêtre d'authentification personnalisée, sans chrome Windows.</summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;

    public LoginWindow(LoginViewModel? viewModel = null)
    {
        InitializeComponent();
        _viewModel = viewModel ?? new LoginViewModel();
        _viewModel.ObtenirFenetreParente = () => this;
        _viewModel.FermerAvecResultat += resultat => DialogResult = resultat;
        _viewModel.ConnexionEchouee += SecouerFormulaire;
        DataContext = _viewModel;
        Loaded += Fenetre_Chargee;
    }

    private void Fenetre_Chargee(object sender, RoutedEventArgs e)
    {
        Animations.FadeIn(PanneauPresentation, 400);
        Animations.FadeIn(Formulaire, 400);
        Animations.SlideIn(PanneauConnexion, 400);
        Dispatcher.BeginInvoke(() =>
        {
            if (string.IsNullOrWhiteSpace(_viewModel.Identifiant)) ChampIdentifiant.DonnerFocus();
            else ChampMotDePasse.DonnerFocus();
            ActualiserCapsLock();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void Fenetre_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            e.Handled = true;
        }
        ActualiserCapsLock();
    }

    private void Fenetre_PreviewKeyUp(object sender, KeyEventArgs e) => ActualiserCapsLock();
    private void Fenetre_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => ActualiserCapsLock();

    private void ActualiserCapsLock() => _viewModel.CapsLockActif = Keyboard.IsKeyToggled(Key.CapsLock);

    private void Reduire_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void PanneauPresentation_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void SecouerFormulaire()
    {
        var translation = Formulaire.RenderTransform as TranslateTransform;
        if (translation is null)
        {
            translation = new TranslateTransform();
            Formulaire.RenderTransform = translation;
        }
        var animation = new DoubleAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromMilliseconds(350),
            FillBehavior = FillBehavior.Stop
        };
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(0, KeyTime.FromPercent(0)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(6, KeyTime.FromPercent(.18)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(-6, KeyTime.FromPercent(.38)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(4, KeyTime.FromPercent(.58)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(-3, KeyTime.FromPercent(.78)));
        animation.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1)));
        animation.Completed += (_, _) => translation.BeginAnimation(TranslateTransform.XProperty, null);
        translation.BeginAnimation(TranslateTransform.XProperty, animation);
    }
}
