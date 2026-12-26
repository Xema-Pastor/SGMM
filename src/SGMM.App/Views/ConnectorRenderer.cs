using System.Globalization;
using System.Windows;
using System.Windows.Media;
using SGMM.Core.Geometry;
using SGMM.Core.Styles;
using SGMM.Layout;

namespace SGMM.App.Views;

/// <summary>
/// Dibuja conectores según su tipo (<see cref="ConnectorType"/>) a partir del trazado que calcula
/// <see cref="ConnectorRouter"/>: la línea con su color, grosor y patrón, las terminaciones y la
/// etiqueta. Lo usan el lienzo y la vista previa del editor de tipos de conector.
/// </summary>
/// <remarks>
/// Como en los nodos, el modelo no limita los valores de los tipos: aquí se acotan a valores que se
/// pueden dibujar.
/// </remarks>
public static class ConnectorRenderer
{
    /// <summary>Separación entre el texto de la etiqueta y el borde de su fondo.</summary>
    public const double LabelPadding = 3;

    private static readonly Dictionary<ConnectorType, Pen?> Pens = [];

    /// <summary>Convierte un rectángulo de WPF en uno del modelo.</summary>
    /// <param name="rect">Rectángulo.</param>
    public static Rect2D ToRect2D(Rect rect) => new(new Point2D(rect.X, rect.Y), new Size2D(rect.Width, rect.Height));

    /// <summary>Convierte un punto del modelo en uno de WPF.</summary>
    /// <param name="point">Punto.</param>
    public static Point ToPoint(Point2D point) => new(point.X, point.Y);

    /// <summary>Grosor de la línea acotado a un valor que se puede dibujar.</summary>
    /// <param name="style">Estilo.</param>
    public static double ThicknessOf(ConnectorType style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return double.IsFinite(style.Thickness) ? Math.Clamp(style.Thickness, 0, 50) : 1.5;
    }

    /// <summary>Dibuja un conector completo: línea, terminaciones y etiqueta.</summary>
    /// <param name="dc">Contexto de dibujo.</param>
    /// <param name="route">Trazado.</param>
    /// <param name="style">Estilo efectivo.</param>
    /// <param name="label">Etiqueta; <see langword="null"/> o vacía para no dibujarla.</param>
    /// <param name="pixelsPerDip">PPP de la pantalla.</param>
    public static void Draw(DrawingContext dc, ConnectorRoute route, ConnectorType style, string? label, double pixelsPerDip)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(style);
        if (PenOf(style) is { } pen)
        {
            dc.DrawGeometry(null, pen, Geometry(route));
            DrawCap(dc, style.StartCap, route.Start, route.StartDirection, style.StartCapSize, style);
            DrawCap(dc, style.EndCap, route.End, route.EndDirection, style.EndCapSize, style);
        }

        if (!string.IsNullOrEmpty(label))
        {
            var text = LabelText(label, style, pixelsPerDip);
            var box = LabelBox(route, text);
            if (NodeRenderer.BrushOf(style.LabelBackground) is { } background)
            {
                dc.DrawRoundedRectangle(background, null, box, 3, 3);
            }

            dc.DrawText(text, new Point(box.Left + LabelPadding, box.Top + LabelPadding));
        }
    }

    /// <summary>Resalte de selección: el trazado completo con un trazo ancho y semitransparente.</summary>
    /// <param name="dc">Contexto de dibujo.</param>
    /// <param name="route">Trazado.</param>
    /// <param name="style">Estilo efectivo.</param>
    /// <param name="color">Color de selección.</param>
    public static void DrawSelection(DrawingContext dc, ConnectorRoute route, ConnectorType style, ColorRgba color)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(style);
        var brush = new SolidColorBrush(Color.FromArgb((byte)(0x60 * color.A / 255), color.R, color.G, color.B));
        brush.Freeze();
        var pen = new Pen(brush, ThicknessOf(style) + 7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        pen.Freeze();
        var outline = new StreamGeometry();
        using (var context = outline.Open())
        {
            context.BeginFigure(ToPoint(route.Polyline[0]), isFilled: false, isClosed: false);
            context.PolyLineTo([.. route.Polyline.Skip(1).Select(ToPoint)], isStroked: true, isSmoothJoin: true);
        }

        outline.Freeze();
        dc.DrawGeometry(null, pen, outline);
    }

    /// <summary>Rectángulo de la etiqueta (con su fondo), centrado en el punto medio del trazado.</summary>
    /// <param name="route">Trazado.</param>
    /// <param name="style">Estilo efectivo.</param>
    /// <param name="label">Etiqueta.</param>
    /// <param name="pixelsPerDip">PPP de la pantalla.</param>
    public static Rect LabelBounds(ConnectorRoute route, ConnectorType style, string label, double pixelsPerDip)
    {
        ArgumentNullException.ThrowIfNull(route);
        return LabelBox(route, LabelText(label, style, pixelsPerDip));
    }

    /// <summary>Lápiz de la línea; <see langword="null"/> si no se ve (grosor 0 o color transparente).</summary>
    /// <param name="style">Estilo efectivo.</param>
    public static Pen? PenOf(ConnectorType style)
    {
        ArgumentNullException.ThrowIfNull(style);
        if (Pens.TryGetValue(style, out var cached))
        {
            return cached;
        }

        Pen? pen = null;
        var thickness = ThicknessOf(style);
        if (thickness > 0 && NodeRenderer.BrushOf(style.Color) is { } brush)
        {
            pen = new Pen(brush, thickness) { LineJoin = PenLineJoin.Round };
            switch (style.LineStyle)
            {
                case LineStyle.Dashed:
                    pen.DashStyle = new DashStyle([4, 2.5], 0);
                    break;
                case LineStyle.Dotted:
                    // Con extremos redondos, un guion de longitud 0 se ve como un punto.
                    pen.DashStyle = new DashStyle([0, 2], 0);
                    pen.DashCap = PenLineCap.Round;
                    break;
            }

            pen.Freeze();
        }

        if (Pens.Count > 500)
        {
            Pens.Clear();
        }

        Pens[style] = pen;
        return pen;
    }

    /// <summary>Geometría de la línea que se dibuja.</summary>
    /// <param name="route">Trazado.</param>
    public static StreamGeometry Geometry(ConnectorRoute route)
    {
        ArgumentNullException.ThrowIfNull(route);
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(ToPoint(route.StrokeStart), isFilled: false, isClosed: false);
            foreach (var segment in route.Segments)
            {
                if (segment.IsCurve)
                {
                    context.BezierTo(ToPoint(segment.Control1), ToPoint(segment.Control2), ToPoint(segment.End), isStroked: true, isSmoothJoin: true);
                }
                else
                {
                    context.LineTo(ToPoint(segment.End), isStroked: true, isSmoothJoin: true);
                }
            }
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>
    /// Dibuja una terminación con la punta en <paramref name="tip"/>, orientada según <paramref name="direction"/>
    /// (vector unitario hacia fuera de la línea).
    /// </summary>
    /// <param name="dc">Contexto de dibujo.</param>
    /// <param name="cap">Terminación.</param>
    /// <param name="tip">Extremo del conector.</param>
    /// <param name="direction">Dirección hacia la que apunta.</param>
    /// <param name="size">Largo de la terminación.</param>
    /// <param name="style">Estilo (color y grosor).</param>
    public static void DrawCap(DrawingContext dc, LineCap cap, Point2D tip, Point2D direction, double size, ConnectorType style)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(style);
        var length = ConnectorRouter.ClampCapSize(size);
        if (cap == LineCap.None || length <= 0 || NodeRenderer.BrushOf(style.Color) is not { } brush)
        {
            return;
        }

        var t = ToPoint(tip);
        var d = new Vector(direction.X, direction.Y);
        var n = new Vector(-d.Y, d.X);
        var back = t - (d * length);
        var halfWidth = length * 0.45;
        switch (cap)
        {
            case LineCap.ClosedArrow:
                Polygon(dc, brush, null, t, back + (n * halfWidth), back - (n * halfWidth));
                break;

            case LineCap.OpenArrow:
            {
                var pen = new Pen(brush, Math.Max(1, ThicknessOf(style))) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                pen.Freeze();
                var geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    context.BeginFigure(back + (n * halfWidth), isFilled: false, isClosed: false);
                    context.PolyLineTo([t, back - (n * halfWidth)], isStroked: true, isSmoothJoin: true);
                }

                geometry.Freeze();
                dc.DrawGeometry(null, pen, geometry);
                break;
            }

            case LineCap.Circle:
            {
                var center = t - (d * (length / 2));
                dc.DrawEllipse(brush, null, center, length / 2, length / 2);
                break;
            }

            case LineCap.Diamond:
            {
                var middle = t - (d * (length / 2));
                var half = length * 0.35;
                Polygon(dc, brush, null, t, middle + (n * half), back, middle - (n * half));
                break;
            }

            case LineCap.Square:
            {
                var half = length / 2;
                Polygon(dc, brush, null, t + (n * half), t - (n * half), back - (n * half), back + (n * half));
                break;
            }
        }
    }

    private static void Polygon(DrawingContext dc, Brush fill, Pen? pen, params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(points[0], isFilled: true, isClosed: true);
            context.PolyLineTo(points[1..], isStroked: pen is not null, isSmoothJoin: false);
        }

        geometry.Freeze();
        dc.DrawGeometry(fill, pen, geometry);
    }

    private static FormattedText LabelText(string label, ConnectorType style, double pixelsPerDip)
    {
        var typeface = new Typeface(
            NodeRenderer.FontFamilyOf(style.LabelFontFamily),
            style.LabelIsItalic ? FontStyles.Italic : FontStyles.Normal,
            style.LabelIsBold ? FontWeights.Bold : FontWeights.Normal,
            FontStretches.Normal);
        var size = (double.IsFinite(style.LabelFontSize) ? Math.Clamp(style.LabelFontSize, 1, 200) : 9) * NodeRenderer.PointsToDips;
        return new FormattedText(
            label,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            NodeRenderer.BrushOf(style.LabelColor) ?? Brushes.Transparent,
            pixelsPerDip)
        {
            TextAlignment = TextAlignment.Left,
        };
    }

    private static Rect LabelBox(ConnectorRoute route, FormattedText text)
    {
        var width = text.WidthIncludingTrailingWhitespace + (2 * LabelPadding);
        var height = text.Height + (2 * LabelPadding);
        return new Rect(route.LabelPosition.X - (width / 2), route.LabelPosition.Y - (height / 2), width, height);
    }
}
