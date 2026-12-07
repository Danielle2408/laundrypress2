using System.Windows;
using System.Windows.Input;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Views;

public partial class SaisieTexteWindow : Window
{
    private readonly bool _obligatoire;
    private readonly bool _plusieursLignes;
    private bool _validationDemarree;
    public string? TexteValide { get; private set; }

    public SaisieTexteWindow(string question, string titre, bool obligatoire, string? indication, bool plusieursLignes)
    {
        InitializeComponent();
        _obligatoire = obligatoire; _plusieursLignes = plusieursLignes;
        Titre.Text = titre; Question.Text = question; Champ.Placeholder = indication ?? string.Empty;
        Champ.PlusieursLignes = plusieursLignes;
        Champ.TexteModifie += (_, _) =>
        {
            if (_validationDemarree && !string.IsNullOrWhiteSpace(Champ.Texte)) Erreur.Visibility = Visibility.Collapsed;
        };
        Loaded += (_, _) => { Animations.FadeIn(Carte, 200); Champ.DonnerFocus(); };
    }

    private void Valider_Click(object sender, RoutedEventArgs e)
    {
        var texte = Champ.Texte?.Trim() ?? string.Empty;
        _validationDemarree = true;
        if (_obligatoire && texte.Length == 0) { Erreur.Visibility = Visibility.Visible; return; }
        TexteValide = texte; DialogResult = true;
    }
    private void Annuler_Click(object sender, RoutedEventArgs e) => DialogResult = false;
    private void Fenetre_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { DialogResult = false; e.Handled = true; }
        else if (e.Key == Key.Enter && (!_plusieursLignes || (Keyboard.Modifiers & ModifierKeys.Control) != 0))
        { Valider_Click(this, new RoutedEventArgs()); e.Handled = true; }
    }
    private void Carte_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }
}
