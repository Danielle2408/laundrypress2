using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Laundrypress.App.Helpers;
using Laundrypress.App.Models;

namespace Laundrypress.App.Controls;

/// <summary>
/// Pastille arrondie affichant le libellé français d'un statut et sa couleur,
/// complétée par un badge rouge "En retard" lorsque EstEnRetard est vrai.
/// </summary>
public partial class BadgeStatut : UserControl
{
    public static readonly DependencyProperty StatutProperty =
        DependencyProperty.Register(
            nameof(Statut),
            typeof(StatutCommande),
            typeof(BadgeStatut),
            new PropertyMetadata(StatutCommande.Recu, OnProprieteChangee));

    public static readonly DependencyProperty EstEnRetardProperty =
        DependencyProperty.Register(
            nameof(EstEnRetard),
            typeof(bool),
            typeof(BadgeStatut),
            new PropertyMetadata(false, OnProprieteChangee));

    public static readonly DependencyProperty AfficherStatutProperty = DependencyProperty.Register(
        nameof(AfficherStatut), typeof(bool), typeof(BadgeStatut), new PropertyMetadata(true, OnProprieteChangee));

    public BadgeStatut()
    {
        InitializeComponent();
        Loaded += (_, _) => MettreAJourAnimationRetard();
        Unloaded += (_, _) => ArreterAnimationRetard();
        MettreAJourVisuel();
    }

    public StatutCommande Statut
    {
        get => (StatutCommande)GetValue(StatutProperty);
        set => SetValue(StatutProperty, value);
    }

    public bool EstEnRetard
    {
        get => (bool)GetValue(EstEnRetardProperty);
        set => SetValue(EstEnRetardProperty, value);
    }

    public bool AfficherStatut { get => (bool)GetValue(AfficherStatutProperty); set => SetValue(AfficherStatutProperty, value); }

    private static void OnProprieteChangee(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BadgeStatut badge)
            badge.MettreAJourVisuel();
    }

    private void MettreAJourVisuel()
    {
        var cleTexte = Statut switch
        {
            StatutCommande.Recu => "BrosseStatutRecuTexte",
            StatutCommande.EnTraitement => "BrosseStatutEnTraitementTexte",
            StatutCommande.Pret => "BrosseStatutPretTexte",
            StatutCommande.Annule => "BrosseStatutAnnuleTexte",
            _ => "BrosseStatutRetireTexte"
        };
        var cleFond = Statut switch
        {
            StatutCommande.Recu => "BrosseStatutRecuFond",
            StatutCommande.EnTraitement => "BrosseStatutEnTraitementFond",
            StatutCommande.Pret => "BrosseStatutPretFond",
            StatutCommande.Annule => "BrosseStatutAnnuleFond",
            _ => "BrosseStatutRetireFond"
        };
        var couleur = (Color)ColorConverter.ConvertFromString(CouleursStatut.PourIndicateur(Statut));
        PastilleStatut.Background = (Brush)FindResource(cleFond);
        PastilleStatut.BorderBrush = (Brush)FindResource(cleTexte);
        TexteStatut.Foreground = (Brush)FindResource(cleTexte);
        PointCouleur.Fill = new SolidColorBrush(couleur);
        TexteStatut.Text = Statut.Libelle();

        PastilleRetard.Visibility = EstEnRetard ? Visibility.Visible : Visibility.Collapsed;
        PastilleStatut.Visibility = AfficherStatut ? Visibility.Visible : Visibility.Collapsed;
        MettreAJourAnimationRetard();
    }

    private void MettreAJourAnimationRetard()
    {
        if (IsLoaded && EstEnRetard)
            Animations.Pulse(PastilleRetard);
        else
            ArreterAnimationRetard();
    }

    private void ArreterAnimationRetard()
    {
        if (PastilleRetard?.RenderTransform is ScaleTransform scale)
        {
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            scale.ScaleX = 1;
            scale.ScaleY = 1;
        }
    }
}
