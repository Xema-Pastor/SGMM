using System.Globalization;
using System.Windows;
using System.Windows.Media;
using SGMM.Core.Geometry;
using SGMM.Core.Styles;
using SGMM.Layout;

namespace SGMM.App.Views;

/// <summary>
/// Dibuja el contorno de un grupo (calculado por <see cref="GroupOutline"/>) con su tipo: forma, fondo,
/// borde y título. Lo usan el lienzo y la vista previa del editor de tipos de grupo.
/// </summary>
internal static class GroupRenderer
{
    /// <summary>Separación entre el título y el borde superior del contorno.</summary>
    private const double TitleGap = 3;

    /// <summary>Dibuja el grupo.</summary>
    /// <param name="dc">Contexto de dibujo, en coordenadas del lienzo.</param>
    /// <param name="outline">Contorno.</param>
    /// <param name="style">Tipo de grupo.</param>
    /// <param name="title">Título; vacío si no tiene.</param>
    /// <param name="pixelsPerDip">Escala de la pantalla, para el texto.</param>
    /// <param name="highlight">Color del resalte si el grupo está seleccionado; <see langword="null"/> si no.</param>
    /// <param name="entered">Si se están editando sus miembros (doble clic): el resalte es discontinuo.</param>
    /// <returns>Rectángulo que ocupa el título, para saber si se hace clic en él; <see langword="null"/> si no tiene.</returns>
    public static Rect? Draw(DrawingContext dc, GroupOutline outline, GroupType style, string title, double pixelsPerDip, ColorRgba? highlight = null, bool entered = false)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(outline);
        ArgumentNullException.ThrowIfNull(style);
        var geometry = GeometryOf(outline);
        dc.DrawGeometry(NodeRenderer.BrushOf(style.Fill), BorderPen(style), geometry);

        if (highlight is ColorRgba color)
        {
            var (pen, _) = NodeAppearance.SelectionOf(NodeRenderer.ToColor(color));
            var outer = pen.Clone();
            outer.Thickness = NodeAppearance.SelectionThickness;
            if (entered)
            {
                outer.DashStyle = new DashStyle([3, 2], 0);
            }

            outer.Freeze();
            dc.DrawGeometry(null, outer, geometry);
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var text = TitleText(title, style, pixelsPerDip);
        var anchor = outline.TitleAnchor;
        var origin = new Point(anchor.X - (text.WidthIncludingTrailingWhitespace / 2), anchor.Y - text.Height - TitleGap);
        dc.DrawText(text, origin);
        return new Rect(origin, new Size(text.WidthIncludingTrailingWhitespace, text.Height));
    }

    /// <summary>Geometría del contorno en coordenadas del lienzo.</summary>
    /// <param name="outline">Contorno.</param>
    public static Geometry GeometryOf(GroupOutline outline)
    {
        ArgumentNullException.ThrowIfNull(outline);
        var b = ToRect(outline.Bounds);
        Geometry geometry = outline.Shape switch
        {
            ShapeIds.RoundedRectangle => new RectangleGeometry(b, outline.CornerRadius, outline.CornerRadius),
            ShapeIds.Ellipse => new EllipseGeometry(b),
            ShapeIds.Hull when outline.Polygon.Count >= 3 => Polygon(outline.Polygon),
            _ => new RectangleGeometry(b),
        };
        geometry.Freeze();
        return geometry;
    }

    private static StreamGeometry Polygon(IReadOnlyList<Point2D> points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(new Point(points[0].X, points[0].Y), isFilled: true, isClosed: true);
            context.PolyLineTo([.. points.Skip(1).Select(p => new Point(p.X, p.Y))], isStroked: true, isSmoothJoin: true);
        }

        return geometry;
    }

    private static Pen? BorderPen(GroupType style)
    {
        var thickness = double.IsFinite(style.BorderThickness) ? Math.Clamp(style.BorderThickness, 0, 50) : 1;
        if (thickness <= 0 || NodeRenderer.BrushOf(style.BorderColor) is not { } brush)
        {
            return null;
        }

        var pen = new Pen(brush, thickness) { LineJoin = PenLineJoin.Round };
        switch (style.BorderStyle)
        {
            case LineStyle.Dashed:
                pen.DashStyle = new DashStyle([4, 2], 0);
                break;
            case LineStyle.Dotted:
                pen.DashStyle = new DashStyle([0, 2], 0);
                pen.DashCap = PenLineCap.Round;
                break;
        }

        pen.Freeze();
        return pen;
    }

    private static FormattedText TitleText(string title, GroupType style, double pixelsPerDip)
    {
        var typeface = new Typeface(
            NodeRenderer.FontFamilyOf(style.TitleFontFamily),
            FontStyles.Normal,
            style.TitleIsBold ? FontWeights.Bold : FontWeights.Normal,
            FontStretches.Normal);
        var size = (double.IsFinite(style.TitleFontSize) ? Math.Clamp(style.TitleFontSize, 1, 200) : 12) * NodeRenderer.PointsToDips;
        return new FormattedText(
            title,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            NodeRenderer.BrushOf(style.TitleColor) ?? Brushes.Transparent,
            pixelsPerDip);
    }

    private static Rect ToRect(Rect2D rect) => new(rect.Left, rect.Top, Math.Max(0, rect.Size.Width), Math.Max(0, rect.Size.Height));
}
