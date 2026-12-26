using System.Windows;
using System.Windows.Media;
using SGMM.App.Svg;

namespace SGMM.App.Icons;

/// <summary>
/// Convierte los trazados de un icono en dibujos de WPF, con caché de geometrías: los trazados de cada
/// icono se interpretan una sola vez.
/// </summary>
public static class IconRenderer
{
    private const int MaxCached = 2000;
    private static readonly Dictionary<IconDefinition, Geometry[]> Geometries = new(ReferenceEqualityComparer.Instance);

    /// <summary>Dibuja un icono en un rectángulo cuadrado.</summary>
    /// <param name="dc">Contexto de dibujo.</param>
    /// <param name="icon">Icono.</param>
    /// <param name="bounds">Rectángulo (se usa el lado menor, centrado).</param>
    /// <param name="color">Color del icono.</param>
    public static void Draw(DrawingContext dc, IconDefinition icon, Rect bounds, Color color)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(icon);
        if (bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var side = Math.Min(bounds.Width, bounds.Height);
        var scale = side / icon.ViewBoxSize;
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        var pen = new Pen(brush, icon.StrokeWidth)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round,
        };
        pen.Freeze();

        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, bounds.X + ((bounds.Width - side) / 2), bounds.Y + ((bounds.Height - side) / 2)));
        var geometries = GeometriesOf(icon);
        for (var i = 0; i < geometries.Length; i++)
        {
            var shape = icon.Shapes[i];
            dc.DrawGeometry(shape.Filled ? brush : null, shape.Stroked ? pen : null, geometries[i]);
        }

        dc.Pop();
    }

    /// <summary>Dibujo de un icono en un cuadrado de lado <paramref name="size"/>, para las vistas previas.</summary>
    /// <param name="icon">Icono.</param>
    /// <param name="size">Lado.</param>
    /// <param name="color">Color.</param>
    public static DrawingImage ToImage(IconDefinition icon, double size, Color color)
    {
        var visual = new DrawingGroup();
        using (var dc = visual.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, size, size));
            Draw(dc, icon, new Rect(0, 0, size, size), color);
        }

        var image = new DrawingImage(visual);
        image.Freeze();
        return image;
    }

    private static Geometry[] GeometriesOf(IconDefinition icon)
    {
        if (Geometries.TryGetValue(icon, out var cached))
        {
            return cached;
        }

        if (Geometries.Count >= MaxCached)
        {
            Geometries.Clear();
        }

        var result = icon.Shapes.Select(s =>
        {
            var geometry = SvgPathParser.Parse(s.PathData, FillRule.Nonzero, s.Filled);
            geometry.Freeze();
            return (Geometry)geometry;
        }).ToArray();
        Geometries[icon] = result;
        return result;
    }
}
