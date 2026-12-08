using System.Windows;
using System.Windows.Controls;

namespace Laundrypress.App.Controls;

/// <summary>
/// Variante sécurisée de ChampTexte pour la saisie de mot de passe,
/// avec synchronisation bidirectionnelle contrôlée sur PasswordBox.
/// </summary>
public partial class ChampMotDePasse : UserControl
{
    private bool _enMiseAJour;

    public static readonly DependencyProperty LibelleProperty =
        DependencyProperty.Register(
            nameof(Libelle),
            typeof(string),
            typeof(ChampMotDePasse),
            new PropertyMetadata(string.Empty, OnLibelleChange));

    public static readonly DependencyProperty MotDePasseProperty =
        DependencyProperty.Register(
            nameof(MotDePasse),
            typeof(string),
            typeof(ChampMotDePasse),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnMotDePasseChange));

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(ChampMotDePasse),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MessageErreurProperty =
        DependencyProperty.Register(
            nameof(MessageErreur),
            typeof(string),
            typeof(ChampMotDePasse),
            new PropertyMetadata(string.Empty, OnMessageErreurChange));

    public static readonly DependencyProperty AUneErreurProperty =
        DependencyProperty.Register(
            nameof(AUneErreur),
            typeof(bool),
            typeof(ChampMotDePasse),
            new PropertyMetadata(false));

    public static readonly DependencyProperty AfficherMotDePasseProperty = DependencyProperty.Register(
        nameof(AfficherMotDePasse), typeof(bool), typeof(ChampMotDePasse), new PropertyMetadata(false, OnAffichageChange));

    public ChampMotDePasse()
    {
        InitializeComponent();
        MettreAJourVisibilites();
    }

    /// <summary>
    /// Donne le focus clavier directement à la boîte de mot de passe interne.
    /// </summary>
    public void DonnerFocus()
    {
        if (AfficherMotDePasse) TexteMotDePasse.Focus();
        else BoiteMotDePasse.Focus();
    }

    public string Libelle
    {
        get => (string)GetValue(LibelleProperty);
        set => SetValue(LibelleProperty, value);
    }

    public string MotDePasse
    {
        get => (string)GetValue(MotDePasseProperty);
        set => SetValue(MotDePasseProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public string MessageErreur
    {
        get => (string)GetValue(MessageErreurProperty);
        set => SetValue(MessageErreurProperty, value);
    }

    public bool AUneErreur
    {
        get => (bool)GetValue(AUneErreurProperty);
        private set => SetValue(AUneErreurProperty, value);
    }

    public bool AfficherMotDePasse { get => (bool)GetValue(AfficherMotDePasseProperty); set => SetValue(AfficherMotDePasseProperty, value); }

    private static void OnLibelleChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChampMotDePasse champ)
            champ.MettreAJourVisibilites();
    }

    private static void OnMotDePasseChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ChampMotDePasse champ || champ._enMiseAJour)
            return;

        champ._enMiseAJour = true;
        champ.BoiteMotDePasse.Password = e.NewValue as string ?? string.Empty;
        champ._enMiseAJour = false;
        champ.MettreAJourVisibilites();
    }

    private static void OnMessageErreurChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChampMotDePasse champ)
        {
            champ.AUneErreur = !string.IsNullOrWhiteSpace(champ.MessageErreur);
            champ.MettreAJourVisibilites();
        }
    }

    private void BoiteMotDePasse_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_enMiseAJour)
            return;

        _enMiseAJour = true;
        MotDePasse = BoiteMotDePasse.Password;
        TexteMotDePasse.Text = MotDePasse;
        _enMiseAJour = false;
        MettreAJourVisibilites();
    }

    private static void OnAffichageChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChampMotDePasse champ) champ.MettreAJourVisibilites();
    }

    private void MettreAJourVisibilites()
    {
        TexteLibelle.Visibility = string.IsNullOrWhiteSpace(Libelle)
            ? Visibility.Collapsed
            : Visibility.Visible;

        BoiteMotDePasse.Visibility = AfficherMotDePasse ? Visibility.Collapsed : Visibility.Visible;
        TexteMotDePasse.Visibility = AfficherMotDePasse ? Visibility.Visible : Visibility.Collapsed;
        TextePlaceholder.Visibility = string.IsNullOrEmpty(MotDePasse)
            ? Visibility.Visible
            : Visibility.Collapsed;

        TexteErreur.Visibility = string.IsNullOrWhiteSpace(MessageErreur)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }
}
