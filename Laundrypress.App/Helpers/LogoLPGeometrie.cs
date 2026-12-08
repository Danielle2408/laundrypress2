using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Laundrypress.App.Helpers;

/// <summary>Produit les tracés vectoriels communs au logo et à l'icône.</summary>
public sealed record TracesLogoLP(Geometry Chemise, Geometry Lettres, Geometry Details)
{
    public static TracesLogoLP Creer(bool simplifiee, double pixelsParDip = 1)
    {
        var chemise = new StreamGeometry();
        using (var c = chemise.Open())
        {
            c.BeginFigure(new Point(35, 12), true, true);
            c.LineTo(new Point(43, 19), true, false);
            c.LineTo(new Point(50, 14), true, false);
            c.LineTo(new Point(57, 19), true, false);
            c.LineTo(new Point(65, 12), true, false);
            c.LineTo(new Point(79, 22), true, false);
            c.LineTo(new Point(96, 36), true, false);
            c.LineTo(new Point(87, 53), true, false);
            c.LineTo(new Point(77, 46), true, false);
            c.LineTo(new Point(77, 86), true, false);
            c.QuadraticBezierTo(new Point(50, 96), new Point(23, 86), true, false);
            c.LineTo(new Point(23, 46), true, false);
            c.LineTo(new Point(13, 53), true, false);
            c.LineTo(new Point(4, 36), true, false);
            c.LineTo(new Point(21, 22), true, false);
            c.LineTo(new Point(35, 12), true, false);
        }
        chemise.Freeze();

        var details = new GeometryGroup();
        if (!simplifiee)
        {
            var col = new StreamGeometry();
            using (var c = col.Open())
            {
                c.BeginFigure(new Point(35, 12), false, false);
                c.LineTo(new Point(43, 29), true, false);
                c.LineTo(new Point(50, 22), true, false);
                c.LineTo(new Point(57, 29), true, false);
                c.LineTo(new Point(65, 12), true, false);
                c.BeginFigure(new Point(50, 22), false, false);
                c.LineTo(new Point(50, 42), true, false);
            }
            details.Children.Add(col);
            foreach (var y in new[] { 48d, 57d, 66d })
                details.Children.Add(new EllipseGeometry(new Point(50, y), 1.2, 1.2));
        }
        details.Freeze();

        var formatted = new FormattedText(
            "LP", CultureInfo.GetCultureInfo("fr-FR"), FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Black, FontStretches.Normal),
            simplifiee ? 30 : 25, Brushes.Black, pixelsParDip);
        var lettres = formatted.BuildGeometry(new Point(0, 0));
        var bounds = lettres.Bounds;
        var cible = simplifiee ? new Rect(26, 43, 48, 29) : new Rect(28, 44, 44, 25);
        var transformation = new TransformGroup();
        transformation.Children.Add(new TranslateTransform(-bounds.X, -bounds.Y));
        transformation.Children.Add(new ScaleTransform(cible.Width / bounds.Width, cible.Height / bounds.Height));
        transformation.Children.Add(new TranslateTransform(cible.X, cible.Y));
        lettres = lettres.Clone();
        lettres.Transform = transformation;
        lettres.Freeze();
        return new TracesLogoLP(chemise, lettres, details);
    }
}

/// <summary>Point d'entrée public de la géométrie du logo partagé par les vues et l'icône.</summary>
public static class LogoLPGeometrie
{
    public static TracesLogoLP Creer(bool simplifiee, double pixelsParDip = 1) => TracesLogoLP.Creer(simplifiee, pixelsParDip);
}
