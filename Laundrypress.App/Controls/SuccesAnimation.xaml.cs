using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Laundrypress.App.Controls;

public partial class SuccesAnimation : UserControl
{
    public static readonly DependencyProperty JouerProperty = DependencyProperty.Register(
        nameof(Jouer), typeof(bool), typeof(SuccesAnimation), new PropertyMetadata(false, JouerChange));
    private Storyboard? _animation;
    public SuccesAnimation() => InitializeComponent();
    public bool Jouer { get => (bool)GetValue(JouerProperty); set => SetValue(JouerProperty, value); }
    private static void JouerChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    { if (d is SuccesAnimation controle && (bool)e.NewValue) controle.Demarrer(); else if (d is SuccesAnimation arrete) arrete.Arreter(); }
    private void Controle_Loaded(object sender, RoutedEventArgs e) { if (Jouer) Demarrer(); }
    private void Controle_Unloaded(object sender, RoutedEventArgs e) => Arreter();
    private void Demarrer()
    {
        Arreter();
        Cercle.StrokeDashOffset = 1; Coche.StrokeDashOffset = 18; Onde.Opacity = .55; Zoom.ScaleX = Zoom.ScaleY = .75;
        _animation = new Storyboard();
        Ajouter(_animation, Cercle, Shape.StrokeDashOffsetProperty, 1, 0, 200, 0);
        Ajouter(_animation, Coche, Shape.StrokeDashOffsetProperty, 18, 0, 400, 200);
        Ajouter(_animation, Zoom, ScaleTransform.ScaleXProperty, .75, 1, 420, 0);
        Ajouter(_animation, Zoom, ScaleTransform.ScaleYProperty, .75, 1, 420, 0);
        Ajouter(_animation, Onde, UIElement.OpacityProperty, .55, 0, 500, 50);
        _animation.Begin(this, true);
    }
    private void Arreter()
    {
        _animation?.Stop(this); _animation = null;
        Cercle?.BeginAnimation(Shape.StrokeDashOffsetProperty, null); Coche?.BeginAnimation(Shape.StrokeDashOffsetProperty, null);
        Zoom?.BeginAnimation(ScaleTransform.ScaleXProperty, null); Zoom?.BeginAnimation(ScaleTransform.ScaleYProperty, null); Onde?.BeginAnimation(UIElement.OpacityProperty, null);
    }
    private static void Ajouter(Storyboard storyboard, DependencyObject cible, DependencyProperty propriete, double debut, double fin, int duree, int delai)
    {
        var animation = new DoubleAnimation(debut, fin, TimeSpan.FromMilliseconds(duree)) { BeginTime = TimeSpan.FromMilliseconds(delai), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        Storyboard.SetTarget(animation, cible); Storyboard.SetTargetProperty(animation, new PropertyPath(propriete)); storyboard.Children.Add(animation);
    }
}
