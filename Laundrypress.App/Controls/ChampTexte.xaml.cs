using System.Windows;
using System.Windows.Controls;

namespace Laundrypress.App.Controls;

/// <summary>
/// Champ de saisie réutilisable avec libellé, placeholder et message d'erreur sous le champ.
/// </summary>
public partial class ChampTexte : UserControl
{
    public static readonly DependencyProperty LibelleProperty =
        DependencyProperty.Register(
            nameof(Libelle),
            typeof(string),
            typeof(ChampTexte),
            new PropertyMetadata(string.Empty, OnVisibiliteChangee));

    public static readonly DependencyProperty TexteProperty =
        DependencyProperty.Register(
            nameof(Texte),
            typeof(string),
            typeof(ChampTexte),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnVisibiliteChangee));

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(
            nameof(Placeholder),
            typeof(string),
            typeof(ChampTexte),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MessageErreurProperty =
        DependencyProperty.Register(
            nameof(MessageErreur),
            typeof(string),
            typeof(ChampTexte),
            new PropertyMetadata(string.Empty, OnMessageErreurChange));

    public static readonly DependencyProperty AUneErreurProperty =
        DependencyProperty.Register(
            nameof(AUneErreur),
            typeof(bool),
            typeof(ChampTexte),
            new PropertyMetadata(false));

    public static readonly DependencyProperty EstLectureSeuleProperty =
        DependencyProperty.Register(
            nameof(EstLectureSeule),
            typeof(bool),
            typeof(ChampTexte),
            new PropertyMetadata(false));

    public static readonly DependencyProperty PlusieursLignesProperty = DependencyProperty.Register(
        nameof(PlusieursLignes), typeof(bool), typeof(ChampTexte), new PropertyMetadata(false, OnModeLignesChange));

    public static readonly DependencyProperty LongueurMaximaleProperty = DependencyProperty.Register(
        nameof(LongueurMaximale), typeof(int), typeof(ChampTexte), new PropertyMetadata(int.MaxValue, OnLongueurChange));

    public static readonly DependencyProperty TailleTexteProperty = DependencyProperty.Register(
        nameof(TailleTexte), typeof(double), typeof(ChampTexte), new PropertyMetadata(14d));

    public ChampTexte()
    {
        InitializeComponent();
        ZoneSaisie.TextChanged += (_, _) => TexteModifie?.Invoke(this, EventArgs.Empty);
        MettreAJourVisibilites();
    }

    public event EventHandler? TexteModifie;

    /// <summary>
    /// Donne le focus clavier directement au champ de saisie interne.
    /// </summary>
    public void DonnerFocus()
    {
        ZoneSaisie.Focus();
    }

    public string Libelle
    {
        get => (string)GetValue(LibelleProperty);
        set => SetValue(LibelleProperty, value);
    }

    public string Texte
    {
        get => (string)GetValue(TexteProperty);
        set => SetValue(TexteProperty, value);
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

    public bool EstLectureSeule
    {
        get => (bool)GetValue(EstLectureSeuleProperty);
        set => SetValue(EstLectureSeuleProperty, value);
    }

    public bool PlusieursLignes { get => (bool)GetValue(PlusieursLignesProperty); set => SetValue(PlusieursLignesProperty, value); }
    public int LongueurMaximale { get => (int)GetValue(LongueurMaximaleProperty); set => SetValue(LongueurMaximaleProperty, value); }
    public double TailleTexte { get => (double)GetValue(TailleTexteProperty); set => SetValue(TailleTexteProperty, value); }

    private static void OnVisibiliteChangee(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChampTexte champ)
            champ.MettreAJourVisibilites();
    }

    private static void OnMessageErreurChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChampTexte champ)
        {
            champ.AUneErreur = !string.IsNullOrWhiteSpace(champ.MessageErreur);
            champ.MettreAJourVisibilites();
        }
    }

    private static void OnModeLignesChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ChampTexte champ || champ.ZoneSaisie is null) return;
        var plusieursLignes = (bool)e.NewValue;
        champ.ZoneSaisie.TextWrapping = plusieursLignes ? TextWrapping.Wrap : TextWrapping.NoWrap;
        champ.ZoneSaisie.VerticalScrollBarVisibility = plusieursLignes ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
        champ.ZoneSaisie.Height = plusieursLignes ? 88 : 40;
    }

    private static void OnLongueurChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ChampTexte champ && champ.ZoneSaisie is not null)
            champ.ZoneSaisie.MaxLength = Math.Max(0, (int)e.NewValue);
    }

    private void MettreAJourVisibilites()
    {
        TexteLibelle.Visibility = string.IsNullOrWhiteSpace(Libelle)
            ? Visibility.Collapsed
            : Visibility.Visible;

        TextePlaceholder.Visibility = string.IsNullOrEmpty(Texte)
            ? Visibility.Visible
            : Visibility.Collapsed;

        TexteErreur.Visibility = string.IsNullOrWhiteSpace(MessageErreur)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }
}
