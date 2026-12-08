using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Controls;

public partial class Stepper : UserControl
{
    public static readonly DependencyProperty ValeurProperty = DependencyProperty.Register(nameof(Valeur), typeof(int), typeof(Stepper), new FrameworkPropertyMetadata(1, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, ValeurChangee));
    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(nameof(Minimum), typeof(int), typeof(Stepper), new PropertyMetadata(1, LimitesChangees));
    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(nameof(Maximum), typeof(int), typeof(Stepper), new PropertyMetadata(999, LimitesChangees));
    private bool _synchronisation;
    private int _derniereValeurValide = 1;
    public int Valeur { get => (int)GetValue(ValeurProperty); set => SetValue(ValeurProperty, value); }
    public int Minimum { get => (int)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public int Maximum { get => (int)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }

    public Stepper() { InitializeComponent(); Loaded += (_, _) => SynchroniserTexte(); }
    private static void ValeurChangee(DependencyObject d, DependencyPropertyChangedEventArgs e) { if (d is Stepper s && !s._synchronisation) s.SynchroniserTexte(); }
    private static void LimitesChangees(DependencyObject d, DependencyPropertyChangedEventArgs e) { if (d is Stepper s) s.Valeur = Bornes.Limiter(s.Valeur, s.Minimum, s.Maximum); }
    private void SynchroniserTexte() { _derniereValeurValide = Bornes.Limiter(Valeur, Minimum, Maximum); _synchronisation = true; ChampValeur.Text = _derniereValeurValide.ToString(); _synchronisation = false; }
    private void ChampValeur_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_synchronisation || !IsLoaded) return;
        var valeur = Bornes.TexteVersEntier(ChampValeur.Text, int.MinValue);
        if (valeur != int.MinValue && valeur >= Minimum && valeur <= Maximum)
        { _derniereValeurValide = valeur; _synchronisation = true; Valeur = valeur; _synchronisation = false; }
    }
    private void ChampValeur_LostFocus(object sender, RoutedEventArgs e)
    {
        var saisie = Bornes.TexteVersEntier(ChampValeur.Text, _derniereValeurValide);
        Valeur = Bornes.Limiter(saisie, Minimum, Maximum);
        SynchroniserTexte();
    }
    private void ChampValeur_PreviewKeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { SynchroniserTexte(); e.Handled = true; } }
    private void Diminuer_Click(object sender, RoutedEventArgs e) => Valeur = Bornes.Limiter(Valeur - 1, Minimum, Maximum);
    private void Augmenter_Click(object sender, RoutedEventArgs e) => Valeur = Bornes.Limiter(Valeur + 1, Minimum, Maximum);
}
