using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Laundrypress.App.Controls;

/// <summary>
/// Voile de chargement avec cercle animé. N'empêche pas la fermeture de la fenêtre.
/// </summary>
public partial class IndicateurChargement : UserControl
{
    private Storyboard? _animationRotation;

    public static readonly DependencyProperty EstActifProperty =
        DependencyProperty.Register(
            nameof(EstActif),
            typeof(bool),
            typeof(IndicateurChargement),
            new PropertyMetadata(false, OnEstActifChange));

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(
            nameof(Message),
            typeof(string),
            typeof(IndicateurChargement),
            new PropertyMetadata("Chargement en cours..."));

    public IndicateurChargement()
    {
        InitializeComponent();
    }

    public bool EstActif
    {
        get => (bool)GetValue(EstActifProperty);
        set => SetValue(EstActifProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    private static void OnEstActifChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IndicateurChargement indicateur)
            indicateur.Basculer((bool)e.NewValue);
    }

    private void Basculer(bool actif)
    {
        if (actif)
        {
            Visibility = Visibility.Visible;
            DemarrerAnimation();
        }
        else
        {
            ArreterAnimation();
            Visibility = Visibility.Collapsed;
        }
    }

    private void DemarrerAnimation()
    {
        if (_animationRotation is null)
        {
            var anim = new DoubleAnimation(0, 360, TimeSpan.FromMilliseconds(600))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            Storyboard.SetTarget(anim, ConteneurSpinner);
            Storyboard.SetTargetProperty(
                anim,
                new PropertyPath("(UIElement.RenderTransform).(RotateTransform.Angle)"));

            _animationRotation = new Storyboard();
            _animationRotation.Children.Add(anim);
        }

        _animationRotation.Begin(this, true);
    }

    private void ArreterAnimation()
    {
        _animationRotation?.Stop(this);
    }
}
