using System.Windows.Controls;
using Laundrypress.App.Helpers;
using Laundrypress.App.ViewModels;

namespace Laundrypress.App.Views;

/// <summary>
/// Écran Paramètres du pressing (M12).
/// Le code-behind se limite aux animations visuelles au chargement.
/// </summary>
public partial class ParametresView : UserControl
{
    public ParametresView()
    {
        InitializeComponent();
        DataContext = new ParametresViewModel();
        Loaded += (_, _) =>
        {
            Animations.FadeIn(ConteneurPrincipal);
            Animations.SlideIn(ConteneurPrincipal, 16, 300);
        };
    }
}
