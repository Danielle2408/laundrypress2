using System.Windows.Controls;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>
/// Vue de l'assistant de dépôt ; le code-behind ne gère que le déplacement visuel entre les étapes.
/// </summary>
public partial class DepotView : UserControl
{
    private int _derniereEtape;
    private readonly DepotViewModel _viewModel;

    public DepotView()
    {
        InitializeComponent();
        _viewModel = new DepotViewModel(ParametreNavigation.Consommer<ParametreDepotClient>());
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        Barre.EtapeDemandee += Barre_EtapeDemandee;
        Loaded += (_, _) => Animations.FadeIn(ConteneurPrincipal);
        Unloaded += (_, _) => { _viewModel.PropertyChanged -= ViewModel_PropertyChanged; _viewModel.Dispose(); };
    }

    private void Barre_EtapeDemandee(object? sender, int etape) => _viewModel.NaviguerEtape(etape);

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DepotViewModel.RevisionArticles))
        {
            TotalArticles.RenderTransformOrigin = new System.Windows.Point(.5, .5);
            var scale = new System.Windows.Media.ScaleTransform();
            TotalArticles.RenderTransform = scale;
            var pulsation = new System.Windows.Media.Animation.DoubleAnimation(1, 1.04, TimeSpan.FromMilliseconds(200)) { AutoReverse = true };
            scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, pulsation);
            scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, pulsation);
        }
        if (e.PropertyName != nameof(DepotViewModel.Etape)) return;
        var direction = _viewModel.Etape >= _derniereEtape ? 24 : -24;
        ZoneEtape.RenderTransform = new System.Windows.Media.TranslateTransform();
        Animations.SlideIn(ZoneEtape, direction, 300);
        _derniereEtape = _viewModel.Etape;
    }
}
