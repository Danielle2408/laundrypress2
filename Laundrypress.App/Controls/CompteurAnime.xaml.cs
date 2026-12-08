using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Laundrypress.App.Helpers;

namespace Laundrypress.App.Controls;

public enum ModeCompteur { Monnaie, Entier }

public partial class CompteurAnime : UserControl
{
    public static readonly DependencyProperty ValeurProperty = DependencyProperty.Register(
        nameof(Valeur), typeof(decimal), typeof(CompteurAnime), new PropertyMetadata(0m, ValeurChangee));
    public static readonly DependencyProperty DeviseProperty = DependencyProperty.Register(
        nameof(Devise), typeof(string), typeof(CompteurAnime), new PropertyMetadata("FCFA", AffichageChange));
    public static readonly DependencyProperty TailleTexteProperty = DependencyProperty.Register(
        nameof(TailleTexte), typeof(double), typeof(CompteurAnime), new PropertyMetadata(24d));
    public static readonly DependencyProperty ModeProperty=DependencyProperty.Register(nameof(Mode),typeof(ModeCompteur),typeof(CompteurAnime),new PropertyMetadata(ModeCompteur.Monnaie,AffichageChange));
    public static readonly DependencyProperty DureeProperty=DependencyProperty.Register(nameof(Duree),typeof(int),typeof(CompteurAnime),new PropertyMetadata(800));

    private readonly DispatcherTimer _minuteur;
    private readonly Stopwatch _chronometre = new();
    private decimal _debut;
    private decimal _valeurAffichee;
    private bool _premiereApparition = true;

    public CompteurAnime()
    {
        InitializeComponent();
        Foreground = Application.Current?.TryFindResource("BrosseTexte") as Brush ?? Brushes.Black;
        _minuteur = new DispatcherTimer(DispatcherPriority.Render, Dispatcher) { Interval = TimeSpan.FromMilliseconds(16) };
        _minuteur.Tick += Minuteur_Tick;
    }

    public decimal Valeur { get => (decimal)GetValue(ValeurProperty); set => SetValue(ValeurProperty, value); }
    public string Devise { get => (string)GetValue(DeviseProperty); set => SetValue(DeviseProperty, value); }
    public double TailleTexte { get => (double)GetValue(TailleTexteProperty); set => SetValue(TailleTexteProperty, value); }
    public ModeCompteur Mode { get=>(ModeCompteur)GetValue(ModeProperty);set=>SetValue(ModeProperty,value); }
    public int Duree { get=>(int)GetValue(DureeProperty);set=>SetValue(DureeProperty,value); }

    private static void ValeurChangee(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CompteurAnime compteur) compteur.DemarrerAnimation((decimal)e.NewValue);
    }

    private static void AffichageChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CompteurAnime compteur) compteur.Afficher();
    }

    private void Controle_Loaded(object sender, RoutedEventArgs e)
    {
        if (_premiereApparition)
        {
            _valeurAffichee = 0m;
            _premiereApparition = false;
        }
        DemarrerAnimation(Valeur);
    }

    private void Controle_Unloaded(object sender, RoutedEventArgs e)
    {
        _minuteur.Stop();
        _chronometre.Stop();
    }

    private void DemarrerAnimation(decimal cible)
    {
        if (!IsLoaded) { _valeurAffichee = cible; Afficher(); return; }
        _minuteur.Stop();
        _debut = _valeurAffichee;
        if (_debut == cible) { Afficher(); return; }
        _chronometre.Restart();
        _minuteur.Start();
    }

    private void Minuteur_Tick(object? sender, EventArgs e)
    {
        var duree=Mode==ModeCompteur.Entier?Math.Max(1,Duree):600;
        var t = Math.Clamp((decimal)_chronometre.Elapsed.TotalMilliseconds / duree, 0m, 1m);
        // Une interpolation ease-out donne une arrivée douce sans ralentir l'interface.
        var deceleration = 1m - (1m - t) * (1m - t) * (1m - t);
        _valeurAffichee = Interpolation.Interpoler(_debut, Valeur, deceleration);
        Afficher();
        if (t >= 1m)
        {
            _minuteur.Stop(); _chronometre.Stop();
            _valeurAffichee = Valeur; Afficher();
        }
    }

    private void Afficher() => TexteMontant.Text = Mode==ModeCompteur.Entier?FormatEntier.Formater(_valeurAffichee):MonnaieHelper.Formater(_valeurAffichee, Devise);
}
