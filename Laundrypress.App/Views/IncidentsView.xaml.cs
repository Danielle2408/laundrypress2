using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Laundrypress.App.Helpers;
using Laundrypress.App.Services;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>Relie les interactions WPF du tableau incidents à son ViewModel.</summary>
public partial class IncidentsView : UserControl
{
    private readonly IncidentsViewModel _viewModel;
    private readonly DispatcherTimer _minuteur = new() { Interval = TimeSpan.FromSeconds(30) };
    private bool _tiroirOuvert;

    public IncidentsView()
    {
        InitializeComponent();
        _viewModel = new IncidentsViewModel();
        DataContext = _viewModel;
        _minuteur.Tick += async (_, _) => await _viewModel.ActualiserAsync();
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IncidentsViewModel.AfficherTiroir)) MettreAJourTiroir();
            if (e.PropertyName is nameof(IncidentsViewModel.Incidents) or nameof(IncidentsViewModel.AucunIncident)
                or nameof(IncidentsViewModel.ChargementInitial) or nameof(IncidentsViewModel.Onglet)) MettreAJourEtatsVides();
        };
    }

    private void Vue_Loaded(object sender, RoutedEventArgs e)
    {
        Animations.FadeIn(ConteneurPrincipal);
        _minuteur.Start();
        MettreAJourEtatsVides();
        if (_viewModel.AfficherTiroir) MettreAJourTiroir();
    }

    private void Vue_Unloaded(object sender, RoutedEventArgs e)
    {
        _minuteur.Stop();
        _viewModel.Desactiver();
        TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
    }

    private void MettreAJourEtatsVides()
    {
        var incidentVide = _viewModel.AucunIncident && _viewModel.Onglet == 0;
        GrilleIncidents.Visibility = incidentVide ? Visibility.Collapsed : Visibility.Visible;
        EtatVideIncidents.Visibility = incidentVide ? Visibility.Visible : Visibility.Collapsed;
        var abandonVide = _viewModel.CommandesAbandonnees.Count == 0 && _viewModel.Onglet == 1 && !_viewModel.ChargementInitial;
        GrilleAbandonnees.Visibility = abandonVide ? Visibility.Collapsed : Visibility.Visible;
        EtatVideAbandonnees.Visibility = abandonVide ? Visibility.Visible : Visibility.Collapsed;
    }

    private void MettreAJourTiroir()
    {
        var ouvert = _viewModel.AfficherTiroir;
        if (ouvert == _tiroirOuvert) return;
        _tiroirOuvert = ouvert;
        if (ouvert)
        {
            VoileTiroir.Visibility = Visibility.Visible;
            Tiroir.Visibility = Visibility.Visible;
            TranslationTiroir.X = 440;
            TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty,
                new DoubleAnimation(440, 0, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }
        else
        {
            var animation = new DoubleAnimation(0, 440, TimeSpan.FromMilliseconds(240));
            animation.Completed += (_, _) =>
            {
                if (_viewModel.AfficherTiroir) return;
                Tiroir.Visibility = Visibility.Collapsed;
                VoileTiroir.Visibility = Visibility.Collapsed;
            };
            TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, animation);
        }
    }

    private void Voile_MouseDown(object sender, MouseButtonEventArgs e) => _viewModel.FermerTiroirCommand.Execute(null);
    private void Fermer_Click(object sender, RoutedEventArgs e) => _viewModel.FermerTiroirCommand.Execute(null);
    private void Vue_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _viewModel.AfficherTiroir) { _viewModel.FermerTiroirCommand.Execute(null); e.Handled = true; }
        if (e.Key == Key.Enter && _viewModel.TiroirDeclaration && ChampTicket.IsKeyboardFocusWithin)
        { _viewModel.RechercherTicketCommand.Execute(null); e.Handled = true; }
    }

    private void Ticket_LostFocus(object sender, RoutedEventArgs e) => _viewModel.RechercherTicketCommand.Execute(null);
    private void Ticket_PreviewKeyDown(object sender, KeyEventArgs e)
    { if (e.Key == Key.Enter) { _viewModel.RechercherTicketCommand.Execute(null); e.Handled = true; } }
    private void Reessayer_MouseDown(object sender, MouseButtonEventArgs e) => _viewModel.ActualiserCommand.Execute(null);
    private void Copier_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not string telephone || string.IsNullOrWhiteSpace(telephone)) return;
        try { Clipboard.SetText(telephone); NotificationService.Info("Numéro copié"); }
        catch (Exception ex) { Journal.Erreur("Impossible de copier le numéro de téléphone", ex); NotificationService.Erreur("Impossible de copier le numéro"); }
    }
}
