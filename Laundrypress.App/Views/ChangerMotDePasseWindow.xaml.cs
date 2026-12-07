using System.Windows;
using System.Windows.Input;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>
/// Fenêtre modale imposant le changement du mot de passe par défaut.
/// </summary>
public partial class ChangerMotDePasseWindow : Window
{
    private readonly bool _changementObligatoire;
    public ChangerMotDePasseWindow(Utilisateur utilisateur, bool changementObligatoire = true)
    {
        _changementObligatoire = changementObligatoire;
        InitializeComponent();

        var viewModel = new ChangerMotDePasseViewModel(utilisateur, changementObligatoire: changementObligatoire);
        viewModel.FermerAvecResultat += resultat => DialogResult = resultat;
        DataContext = viewModel;

        Loaded += (_, _) =>
        {
            Animations.FadeIn(CarteMotDePasse, 250);
            ChampActuel.DonnerFocus();
        };
    }

    private void Fenetre_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (_changementObligatoire) App.Auth.Deconnecter();
            DialogResult = false;
            e.Handled = true;
        }
    }

    private void CarteMotDePasse_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }
}
