using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Laundrypress.App.Controls;

/// <summary>
/// Barre de cintres décorative animée par balancement doux en phase décalée.
/// S'arrête proprement au déchargement pour libérer les ressources graphiques.
/// </summary>
public partial class HangerBar : UserControl
{
    private Storyboard? _storyboard;

    public HangerBar()
    {
        InitializeComponent();
        Loaded += (_, _) => DemarrerAnimation();
        Unloaded += (_, _) => ArreterAnimation();
    }

    private void DemarrerAnimation()
    {
        ArreterAnimation();

        var cintres = new (UIElement Element, double Amplitude, int DureeMs, int DecalageMs)[]
        {
            (Cintre1, 3.8, 520, 0),
            (Cintre2, -3.4, 560, 140),
            (Cintre3, 3.2, 540, 260),
            (Cintre4, -3.6, 580, 90),
            (Cintre5, 3.5, 510, 210),
            (Cintre6, -3.3, 550, 330)
        };

        var storyboard = new Storyboard();
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };

        foreach (var (element, amplitude, dureeMs, decalageMs) in cintres)
        {
            var anim = new DoubleAnimation(-amplitude, amplitude, TimeSpan.FromMilliseconds(dureeMs))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromMilliseconds(decalageMs),
                EasingFunction = ease
            };

            Storyboard.SetTarget(anim, element);
            Storyboard.SetTargetProperty(
                anim,
                new PropertyPath("(UIElement.RenderTransform).(RotateTransform.Angle)"));

            storyboard.Children.Add(anim);
        }

        _storyboard = storyboard;
        _storyboard.Begin(this, true);
    }

    private void ArreterAnimation()
    {
        if (_storyboard is null)
            return;

        _storyboard.Stop(this);
        _storyboard.Remove(this);
        _storyboard = null;
    }
}
