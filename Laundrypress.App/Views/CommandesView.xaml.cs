using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Laundrypress.App.Services;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>Mécanique de sélection, animations du tiroir et actualisation visible.</summary>
public partial class CommandesView : UserControl
{
    private readonly DispatcherTimer _minuteur = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly CommandesViewModel _viewModel;
    private bool _tiroirOuvert;

    public CommandesView()
    {
        InitializeComponent();
        _viewModel = new CommandesViewModel();
        DataContext = _viewModel;
        _minuteur.Tick += async (_, _) => await ActualiserEnConservantDefilementAsync();
        _viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CommandesViewModel.AfficherDetail)) MettreAJourTiroir();
            if (e.PropertyName is nameof(CommandesViewModel.AucunResultat) or nameof(CommandesViewModel.EstChargement)
                or nameof(CommandesViewModel.AucuneCommande)) MettreAJourEtatVide();
        };
    }

    private void Vue_Loaded(object sender, RoutedEventArgs e)
    {
        Animations.FadeIn(ConteneurPrincipal);
        _minuteur.Start();
        MettreAJourEtatVide();
        if (_viewModel.Selection is not null) MettreAJourTiroir();
    }

    private void Vue_Unloaded(object sender, RoutedEventArgs e)
    {
        _minuteur.Stop();
        TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
    }

    private void MettreAJourEtatVide()
    {
        var vide = _viewModel.AucunResultat;
        GrilleCommandes.Visibility = vide ? Visibility.Collapsed : Visibility.Visible;
        EtatVide.Visibility = vide ? Visibility.Visible : Visibility.Collapsed;
        if (vide)
        {
            EtatVide.Titre = _viewModel.AucuneCommande ? "Aucune commande pour le moment" : "Aucune commande ne correspond à votre recherche";
            EtatVide.Message = _viewModel.AucuneCommande ? "Les commandes déposées apparaîtront ici." : "Modifiez votre recherche ou réinitialisez les filtres.";
            EtatVide.TexteAction = _viewModel.AucuneCommande
                ? (_viewModel.NouveauDepotVisible ? "Nouveau dépôt" : string.Empty)
                : "Réinitialiser les filtres";
            EtatVide.CommandeAction = _viewModel.AucuneCommande ? _viewModel.NouveauDepotCommand : _viewModel.ReinitialiserFiltresCommand;
        }
    }

    private void MettreAJourTiroir()
    {
        var ouvert = _viewModel.AfficherDetail;
        if (ouvert == _tiroirOuvert)
        {
            if (ouvert) { AnimationOuverture(isPremiere: false); }
            return;
        }
        _tiroirOuvert = ouvert;
        if (ouvert)
        {
            VoileDetail.Visibility = Visibility.Visible;
            TiroirDetail.Visibility = Visibility.Visible;
            AnimationOuverture(isPremiere: true);
        }
        else
        {
            TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
            var animation = new DoubleAnimation(0, 440, TimeSpan.FromMilliseconds(200));
            animation.Completed += (_, _) => { TiroirDetail.Visibility = Visibility.Collapsed; VoileDetail.Visibility = Visibility.Collapsed; };
            TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, animation);
        }
    }

    private void AnimationOuverture(bool isPremiere)
    {
        TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, null);
        if (!isPremiere) return;
        TranslationTiroir.X = 440;
        TranslationTiroir.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty,
            new DoubleAnimation(440, 0, TimeSpan.FromMilliseconds(300)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    private void Voile_MouseDown(object sender, MouseButtonEventArgs e) => _viewModel.Selection = null;
    private void Vue_PreviewKeyDown(object sender, KeyEventArgs e)
    { if (e.Key == Key.Escape && _viewModel.AfficherDetail) { _viewModel.Selection = null; e.Handled = true; } }
    private void Grille_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    { if (GrilleCommandes.SelectedItem is CommandeListeItem commande) _viewModel.Selection = commande; }
    private void Photo_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.Tag is not byte[] donnees) return;
        var source = new OctetsVersImageConverter().Convert(donnees, typeof(BitmapImage), 1400, System.Globalization.CultureInfo.InvariantCulture) as BitmapImage;
        if (source is null) return;
        var fenetre = new ApercuPhotoWindow(source) { Owner = Window.GetWindow(this) };
        fenetre.ShowDialog();
    }

    private async void FactureSous_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Selection is null || !_viewModel.PeutVoirFacture) return;
        var dialogue = new SaveFileDialog { FileName = $"Facture_{_viewModel.Selection.NumeroTicket}.pdf", DefaultExt = ".pdf", Filter = "Document PDF|*.pdf", AddExtension = true };
        if (dialogue.ShowDialog(Window.GetWindow(this)) == true) await _viewModel.EnregistrerFactureAsync(dialogue.FileName);
    }

    private async void Actualiser_Click(object sender, RoutedEventArgs e) => await ActualiserEnConservantDefilementAsync();

    private async Task ActualiserEnConservantDefilementAsync()
    {
        var scroll = TrouverScrollViewer(GrilleCommandes);
        var position = scroll?.VerticalOffset ?? 0;
        await _viewModel.ActualiserAsync();
        await Dispatcher.InvokeAsync(() => scroll?.ScrollToVerticalOffset(position), DispatcherPriority.Loaded);
    }

    private static ScrollViewer? TrouverScrollViewer(DependencyObject element)
    {
        if (element is ScrollViewer scroll) return scroll;
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            var trouve = TrouverScrollViewer(VisualTreeHelper.GetChild(element, i));
            if (trouve is not null) return trouve;
        }
        return null;
    }
}
