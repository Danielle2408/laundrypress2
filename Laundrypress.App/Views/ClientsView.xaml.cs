using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Laundrypress.App.Helpers;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>
/// Écran Clients (M4) : liste de cartes classeurs à gauche, fiche fidélité et historique à droite.
/// Le code-behind reste strictement limité aux animations et au focus clavier.
/// </summary>
public partial class ClientsView : UserControl
{
    private const int DureeBarreFideliteMs = 300;
    private readonly ClientsViewModel _viewModel;

    public ClientsView()
    {
        InitializeComponent();

        _viewModel = new ClientsViewModel();
        _viewModel.FocusNomDemande += (_, _) => DonnerFocusAuNom();
        _viewModel.ProgressionFideliteActualisee += (_, reinitialiserAZero) =>
            AnimerBarreFidelite(reinitialiserAZero);

        DataContext = _viewModel;

        Loaded += (_, _) =>
        {
            Animations.FadeIn(ConteneurPrincipal);
            Animations.SlideIn(ConteneurPrincipal, 16, 300);
        };

        Unloaded += (_, _) => _viewModel.Dispose();
    }

    private void DonnerFocusAuNom()
    {
        // Attend que l'onglet Informations soit rendu visible avant de poser le focus clavier
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => ChampNomClient.DonnerFocus());
    }

    private void AnimerBarreFidelite(bool reinitialiserAZero)
    {
        var cible = _viewModel.PourcentageProgressionFidelite;
        var depart = reinitialiserAZero ? 0d : BarreFidelite.Value;

        if (reinitialiserAZero)
            BarreFidelite.Value = 0d;

        var anim = new DoubleAnimation(depart, cible, TimeSpan.FromMilliseconds(DureeBarreFideliteMs))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        anim.Completed += (_, _) =>
        {
            BarreFidelite.BeginAnimation(RangeBase.ValueProperty, null);
            BarreFidelite.Value = cible;
        };

        BarreFidelite.BeginAnimation(RangeBase.ValueProperty, anim, HandoffBehavior.SnapshotAndReplace);
    }
}
