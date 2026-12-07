using System.Windows;
using Laundrypress.App.Helpers;
using Laundrypress.App.Services;
using Laundrypress.App.ViewModels;
using Laundrypress.App.Data;

namespace Laundrypress.App.Views;

/// <summary>
/// Fenêtre principale de l'application avec navigation latérale et zone de contenu animée.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private SessionGardeService? _gardeSession;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();
        _viewModel.DeconnexionDemandee += (_, _) =>
        {
            EstFermeturePourDeconnexion = true;
            Close();
        };
        DataContext = _viewModel;
#if DEBUG
        GalerieDemoButton.Visibility=Visibility.Visible;
#endif

        Loaded += (_, _) =>
        {
            Animations.Pulse(LogoCintre);
            NavigationService.Initialiser(ZoneContenu);
            NotificationService.Initialiser(ZoneNotifications);
            NavigationService.Naviguer(Ecrans.Dashboard);
            _gardeSession = new SessionGardeService(new UtilisateurRepository(App.Connexions), new ContexteSessionUtilisateur(App.Auth), _ => _viewModel.DeconnecterDeForce(), Dispatcher);
            _gardeSession.Demarrer();
        };

        Closed += (_, _) =>
        {
            NotificationService.Desinscrire(ZoneNotifications);
            _gardeSession?.Dispose();
            _viewModel.Dispose();
        };
    }

    /// <summary>
    /// Indique à App.xaml.cs si la fenêtre se ferme pour revenir à l'écran de connexion
    /// ou pour quitter définitivement l'application.
    /// </summary>
    public bool EstFermeturePourDeconnexion { get; private set; }

    private void GalerieDemo_Click(object sender,RoutedEventArgs e)
    {
#if DEBUG
        var fenetre=new GalerieWindow{Owner=this};fenetre.ShowDialog();
#endif
    }
}
