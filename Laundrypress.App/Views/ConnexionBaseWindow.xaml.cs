using System.Windows;
using System.Windows.Input;
using Laundrypress.App.Helpers;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>
/// Fenêtre modale de configuration et de test du serveur PostgreSQL.
/// </summary>
public partial class ConnexionBaseWindow : Window
{
    private readonly bool _estDemarrage;

    public ConnexionBaseWindow(bool estDemarrage = false)
    {
        InitializeComponent();
        _estDemarrage = estDemarrage;

        var viewModel = new ConnexionBaseViewModel(estDemarrage);
        viewModel.FermerFenetre += resultat => DialogResult = resultat;
        DataContext = viewModel;

        Loaded += (_, _) => Animations.FadeIn(CartePrincipale, 250);
    }

    private void Fenetre_KeyDown(object sender, KeyEventArgs e)
    {
        // En mode démarrage, Échap ne doit pas quitter sans action explicite sur Quitter
        if (e.Key == Key.Escape && !_estDemarrage)
        {
            DialogResult = false;
            e.Handled = true;
        }
    }

    private void CartePrincipale_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }
}
