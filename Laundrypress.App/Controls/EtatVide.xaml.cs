using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Laundrypress.App.Controls;

/// <summary>
/// Écran vide illustré : remplace tout tableau ou zone vide par une illustration,
/// une explication claire et un éventuel bouton d'action.
/// </summary>
public partial class EtatVide : UserControl
{
    public static readonly DependencyProperty IconeProperty =
        DependencyProperty.Register(
            nameof(Icone),
            typeof(Geometry),
            typeof(EtatVide),
            new PropertyMetadata(null));

    public static readonly DependencyProperty TitreProperty =
        DependencyProperty.Register(
            nameof(Titre),
            typeof(string),
            typeof(EtatVide),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(
            nameof(Message),
            typeof(string),
            typeof(EtatVide),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TexteActionProperty =
        DependencyProperty.Register(
            nameof(TexteAction),
            typeof(string),
            typeof(EtatVide),
            new PropertyMetadata(null, OnTexteActionChange));

    public static readonly DependencyProperty CommandeActionProperty =
        DependencyProperty.Register(
            nameof(CommandeAction),
            typeof(ICommand),
            typeof(EtatVide),
            new PropertyMetadata(null));

    public EtatVide()
    {
        InitializeComponent();

        // Icône de repli par défaut si aucune géométrie n'est fournie
        if (Icone is null)
            Icone = TryFindResource("IconeBoiteVide") as Geometry;

        MettreAJourBouton();
    }

    public Geometry? Icone
    {
        get => (Geometry?)GetValue(IconeProperty);
        set => SetValue(IconeProperty, value);
    }

    public string Titre
    {
        get => (string)GetValue(TitreProperty);
        set => SetValue(TitreProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public string? TexteAction
    {
        get => (string?)GetValue(TexteActionProperty);
        set => SetValue(TexteActionProperty, value);
    }

    public ICommand? CommandeAction
    {
        get => (ICommand?)GetValue(CommandeActionProperty);
        set => SetValue(CommandeActionProperty, value);
    }

    private static void OnTexteActionChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is EtatVide controle)
            controle.MettreAJourBouton();
    }

    private void MettreAJourBouton()
    {
        BoutonAction.Visibility = string.IsNullOrWhiteSpace(TexteAction)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }
}
