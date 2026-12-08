using System.Windows;
using System.Windows.Controls;
using Laundrypress.App.Helpers;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

public partial class CaisseView : UserControl
{
    private readonly CaisseViewModel _viewModel;

    public CaisseView()
    {
        InitializeComponent();
        _viewModel = new CaisseViewModel();
        DataContext = _viewModel;
        Loaded += Vue_Loaded;
        Unloaded += Vue_Unloaded;
    }

    private void Vue_Loaded(object sender, RoutedEventArgs e)
    {
        Animations.FadeIn(ConteneurPrincipal);
        _viewModel.Activer();
    }

    private void Vue_Unloaded(object sender, RoutedEventArgs e) => _viewModel.Desactiver();
}
