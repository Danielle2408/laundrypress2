using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Laundrypress.App.Helpers;

/// <summary>
/// Fonctions utilitaires d'animation WPF natives (Storyboard et DoubleAnimation).
/// Toutes les animations restent brèves (200 à 600 ms) et ne bloquent jamais l'interface.
/// </summary>
public static class Animations
{
    /// <summary>
    /// Fait apparaître un élément en fondu progressif.
    /// </summary>
    public static void FadeIn(UIElement element, int dureeMs = 300)
    {
        ArgumentNullException.ThrowIfNull(element);

        var duree = TimeSpan.FromMilliseconds(Math.Clamp(dureeMs, 200, 600));
        element.Opacity = 0;

        var anim = new DoubleAnimation(0, 1, duree)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        // À la fin, on libère la propriété animée tout en gardant l'opacité à 1
        // pour éviter tout blocage ultérieur de la valeur.
        anim.Completed += (_, _) =>
        {
            element.BeginAnimation(UIElement.OpacityProperty, null);
            element.Opacity = 1;
        };

        element.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    /// <summary>
    /// Fait glisser un élément horizontalement vers sa position finale.
    /// </summary>
    public static void SlideIn(UIElement element, double decalage = 20, int dureeMs = 300)
    {
        ArgumentNullException.ThrowIfNull(element);

        var duree = TimeSpan.FromMilliseconds(Math.Clamp(dureeMs, 200, 600));
        var transform = ObtenirOuCreerTranslateTransform(element);
        transform.X = decalage;

        var anim = new DoubleAnimation(decalage, 0, duree)
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        anim.Completed += (_, _) =>
        {
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            transform.X = 0;
        };

        transform.BeginAnimation(TranslateTransform.XProperty, anim);
    }

    /// <summary>
    /// Applique une pulsation discrète et continue sur un élément (logo ou alerte).
    /// </summary>
    public static void Pulse(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        element.RenderTransformOrigin = new Point(0.5, 0.5);
        var scale = ObtenirOuCreerScaleTransform(element);

        var duree = TimeSpan.FromMilliseconds(550);
        var ease = new SineEase { EasingMode = EasingMode.EaseInOut };

        var animX = new DoubleAnimation(1.0, 1.06, duree)
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = ease
        };

        var animY = new DoubleAnimation(1.0, 1.06, duree)
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = ease
        };

        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animX);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animY);
    }

    private static TranslateTransform ObtenirOuCreerTranslateTransform(UIElement element)
    {
        if (element.RenderTransform is TranslateTransform existant)
            return existant;

        var nouveau = new TranslateTransform();
        element.RenderTransform = nouveau;
        return nouveau;
    }

    private static ScaleTransform ObtenirOuCreerScaleTransform(UIElement element)
    {
        if (element.RenderTransform is ScaleTransform existant)
            return existant;

        var nouveau = new ScaleTransform(1.0, 1.0);
        element.RenderTransform = nouveau;
        return nouveau;
    }
}
