using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;

namespace SGMM.App.Export;

/// <summary>
/// Exporta una <see cref="MapScene"/> a SVG 1.1 recorriendo su <see cref="Drawing"/>: trazados con
/// relleno y lápiz (también degradados y discontinuos), recortes, transformaciones, texto e imágenes
/// (incrustadas en PNG). Los vínculos externos se pueden pulsar.
/// </summary>
/// <remarks>
/// El texto se escribe como texto (se puede buscar y copiar) con la posición de cada carácter que
/// calculó WPF; si el equipo que abre el SVG no tiene la fuente, la sustituye. Con
/// <c>textAsPaths</c> se escribe como trazados y se ve igual en cualquier equipo.
/// </remarks>
public static class SvgExporter
{
    private const string SvgNamespace = "http://www.w3.org/2000/svg";
    private const string XlinkNamespace = "http://www.w3.org/1999/xlink";

    /// <summary>Exporta la escena.</summary>
    /// <param name="scene">Escena.</param>
    /// <param name="transparent">Si el fondo queda transparente.</param>
    /// <param name="textAsPaths">Si el texto se convierte en trazados.</param>
    /// <param name="output">Flujo en el que se escribe (UTF-8).</param>
    public static void Export(MapScene scene, bool transparent, bool textAsPaths, Stream output)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(output);
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, CloseOutput = false };
        using var xml = XmlWriter.Create(output, settings);
        new Writer(xml, textAsPaths).Write(scene, transparent);
    }

    private sealed class Writer(XmlWriter xml, bool textAsPaths)
    {
        private int _nextId;

        public void Write(MapScene scene, bool transparent)
        {
            var b = scene.Bounds;
            xml.WriteStartDocument();
            xml.WriteStartElement("svg", SvgNamespace);
            xml.WriteAttributeString("xmlns", "xlink", null, XlinkNamespace);
            xml.WriteAttributeString("version", "1.1");
            xml.WriteAttributeString("width", F(b.Width));
            xml.WriteAttributeString("height", F(b.Height));
            xml.WriteAttributeString("viewBox", $"{F(b.X)} {F(b.Y)} {F(b.Width)} {F(b.Height)}");
            xml.WriteElementString("title", SvgNamespace, Clean(scene.Title));

            if (!transparent)
            {
                xml.WriteStartElement("rect", SvgNamespace);
                WriteRect(b);
                WritePaint("fill", scene.OpaqueBackground);
                xml.WriteEndElement();
            }

            WriteDrawing(scene.Drawing);
            WriteLinks(scene.Links);
            xml.WriteEndElement();
            xml.WriteEndDocument();
        }

        private void WriteDrawing(Drawing drawing)
        {
            switch (drawing)
            {
                case DrawingGroup group:
                    WriteGroup(group);
                    break;
                case GeometryDrawing geometry when geometry.Geometry is not null:
                    WriteGeometry(geometry.Geometry, geometry.Brush, geometry.Pen);
                    break;
                case GlyphRunDrawing text when text.GlyphRun is not null:
                    WriteText(text.GlyphRun, text.ForegroundBrush);
                    break;
                case ImageDrawing image when image.ImageSource is not null:
                    WriteImage(image.ImageSource, image.Rect);
                    break;
            }
        }

        private void WriteGroup(DrawingGroup group)
        {
            var transform = !DrawingParts.IsIdentity(group.Transform);
            var clip = group.ClipGeometry is not null;
            var opacity = group.Opacity < 1;
            if (!transform && !clip && !opacity)
            {
                foreach (var child in group.Children)
                {
                    WriteDrawing(child);
                }

                return;
            }

            string? clipId = null;
            if (clip)
            {
                clipId = NewId("recorte");
                xml.WriteStartElement("defs", SvgNamespace);
                xml.WriteStartElement("clipPath", SvgNamespace);
                xml.WriteAttributeString("id", clipId);
                xml.WriteStartElement("path", SvgNamespace);
                var path = DrawingParts.ToPath(group.ClipGeometry!);
                xml.WriteAttributeString("d", PathData(path));
                xml.WriteAttributeString("clip-rule", path.FillRule == FillRule.EvenOdd ? "evenodd" : "nonzero");
                xml.WriteEndElement();
                xml.WriteEndElement();
                xml.WriteEndElement();
            }

            xml.WriteStartElement("g", SvgNamespace);
            if (transform)
            {
                var m = group.Transform!.Value;
                xml.WriteAttributeString("transform", $"matrix({F(m.M11)} {F(m.M12)} {F(m.M21)} {F(m.M22)} {F(m.OffsetX)} {F(m.OffsetY)})");
            }

            if (clipId is not null)
            {
                xml.WriteAttributeString("clip-path", $"url(#{clipId})");
            }

            if (opacity)
            {
                xml.WriteAttributeString("opacity", F(Math.Max(0, group.Opacity)));
            }

            foreach (var child in group.Children)
            {
                WriteDrawing(child);
            }

            xml.WriteEndElement();
        }

        private void WriteGeometry(Geometry geometry, Brush? brush, Pen? pen)
        {
            var path = DrawingParts.ToPath(geometry);
            if (path.Figures.Count == 0)
            {
                return;
            }

            var fill = PaintOf(brush);
            var stroke = pen is { Thickness: > 0 } ? PaintOf(pen.Brush) : null;
            if (fill is null && stroke is null)
            {
                return;
            }

            xml.WriteStartElement("path", SvgNamespace);
            xml.WriteAttributeString("d", PathData(path));
            WritePaintAttributes("fill", fill);
            if (fill is not null && path.FillRule == FillRule.EvenOdd)
            {
                xml.WriteAttributeString("fill-rule", "evenodd");
            }

            if (stroke is not null)
            {
                WritePaintAttributes("stroke", stroke);
                WritePen(pen!);
            }

            xml.WriteEndElement();
        }

        private void WritePen(Pen pen)
        {
            xml.WriteAttributeString("stroke-width", F(pen.Thickness));
            var dashes = pen.DashStyle?.Dashes;
            var dashed = dashes is { Count: > 0 } && dashes.Sum() > 0;
            var cap = dashed ? pen.DashCap : pen.StartLineCap;
            if (cap is PenLineCap.Round or PenLineCap.Square)
            {
                xml.WriteAttributeString("stroke-linecap", cap == PenLineCap.Round ? "round" : "square");
            }

            if (pen.LineJoin != PenLineJoin.Miter)
            {
                xml.WriteAttributeString("stroke-linejoin", pen.LineJoin == PenLineJoin.Round ? "round" : "bevel");
            }
            else
            {
                xml.WriteAttributeString("stroke-miterlimit", F(Math.Max(1, pen.MiterLimit)));
            }

            if (dashed)
            {
                xml.WriteAttributeString("stroke-dasharray", string.Join(' ', dashes!.Select(d => F(Math.Max(0, d) * pen.Thickness))));
                if (pen.DashStyle!.Offset != 0)
                {
                    xml.WriteAttributeString("stroke-dashoffset", F(pen.DashStyle.Offset * pen.Thickness));
                }
            }
        }

        private void WriteText(GlyphRun run, Brush? brush)
        {
            if (textAsPaths)
            {
                WriteGeometry(run.BuildGeometry(), brush, null);
                return;
            }

            var text = DrawingParts.TextOf(run);
            var fill = PaintOf(brush);
            if (text.Text.Length == 0 || fill is null)
            {
                return;
            }

            xml.WriteStartElement("text", SvgNamespace);
            xml.WriteAttributeString("x", text.IsSimple ? string.Join(' ', text.X.Select(F)) : F(text.X[0]));
            xml.WriteAttributeString("y", F(text.BaselineY));
            xml.WriteAttributeString("font-family", $"'{text.Family.Replace("'", string.Empty, StringComparison.Ordinal)}', sans-serif");
            xml.WriteAttributeString("font-size", F(text.EmSize));
            if (text.Weight != FontWeights.Normal)
            {
                xml.WriteAttributeString("font-weight", text.Weight.ToOpenTypeWeight().ToString(CultureInfo.InvariantCulture));
            }

            if (text.IsItalic)
            {
                xml.WriteAttributeString("font-style", "italic");
            }

            WritePaintAttributes("fill", fill);
            xml.WriteAttributeString("xml", "space", null, "preserve");
            xml.WriteString(Clean(text.Text));
            xml.WriteEndElement();
        }

        private void WriteImage(ImageSource source, Rect rect)
        {
            if (rect.IsEmpty || rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            switch (source)
            {
                case DrawingImage { Drawing: { } drawing }:
                    // Imagen vectorial (SVG o icono): se escribe como dibujo, ajustado al rectángulo.
                    var b = drawing.Bounds;
                    if (b.IsEmpty || b.Width <= 0 || b.Height <= 0)
                    {
                        return;
                    }

                    var sx = rect.Width / b.Width;
                    var sy = rect.Height / b.Height;
                    xml.WriteStartElement("g", SvgNamespace);
                    xml.WriteAttributeString("transform", $"matrix({F(sx)} 0 0 {F(sy)} {F(rect.X - (b.X * sx))} {F(rect.Y - (b.Y * sy))})");
                    WriteDrawing(drawing);
                    xml.WriteEndElement();
                    break;

                case BitmapSource bitmap:
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using (var png = new MemoryStream())
                    {
                        encoder.Save(png);
                        xml.WriteStartElement("image", SvgNamespace);
                        WriteRect(rect);
                        xml.WriteAttributeString("preserveAspectRatio", "none");
                        xml.WriteAttributeString("xlink", "href", XlinkNamespace, "data:image/png;base64," + Convert.ToBase64String(png.GetBuffer(), 0, (int)png.Length));
                        xml.WriteEndElement();
                    }

                    break;
            }
        }

        private void WriteLinks(IReadOnlyList<SceneLink> links)
        {
            var external = links.Where(l => l.Target.Uri is not null).ToList();
            if (external.Count == 0)
            {
                return;
            }

            xml.WriteStartElement("g", SvgNamespace);
            xml.WriteAttributeString("id", "vinculos");
            foreach (var link in external)
            {
                xml.WriteStartElement("a", SvgNamespace);
                xml.WriteAttributeString("xlink", "href", XlinkNamespace, link.Target.Uri!);
                xml.WriteStartElement("rect", SvgNamespace);
                WriteRect(link.Area);
                xml.WriteAttributeString("fill", "#000000");
                xml.WriteAttributeString("fill-opacity", "0");
                xml.WriteEndElement();
                xml.WriteEndElement();
            }

            xml.WriteEndElement();
        }

        private void WriteRect(Rect rect)
        {
            xml.WriteAttributeString("x", F(rect.X));
            xml.WriteAttributeString("y", F(rect.Y));
            xml.WriteAttributeString("width", F(rect.Width));
            xml.WriteAttributeString("height", F(rect.Height));
        }

        private void WritePaint(string attribute, Color color) => WritePaintAttributes(attribute, new Paint(Hex(color), color.A / 255.0));

        private void WritePaintAttributes(string attribute, Paint? paint)
        {
            if (paint is null)
            {
                xml.WriteAttributeString(attribute, "none");
                return;
            }

            xml.WriteAttributeString(attribute, paint.Value);
            if (paint.Opacity < 1)
            {
                xml.WriteAttributeString(attribute + "-opacity", F(paint.Opacity));
            }
        }

        /// <summary>Pintura de un pincel; los degradados se escriben antes en un <c>defs</c>.</summary>
        private Paint? PaintOf(Brush? brush)
        {
            switch (brush)
            {
                case null:
                    return null;
                case SolidColorBrush:
                    return DrawingParts.FlatColor(brush) is { } color ? new Paint(Hex(color), color.A / 255.0) : null;
                case LinearGradientBrush linear when linear.GradientStops.Count > 0:
                    var id = NewId("degradado");
                    xml.WriteStartElement("defs", SvgNamespace);
                    xml.WriteStartElement("linearGradient", SvgNamespace);
                    xml.WriteAttributeString("id", id);
                    xml.WriteAttributeString("x1", F(linear.StartPoint.X));
                    xml.WriteAttributeString("y1", F(linear.StartPoint.Y));
                    xml.WriteAttributeString("x2", F(linear.EndPoint.X));
                    xml.WriteAttributeString("y2", F(linear.EndPoint.Y));
                    WriteStops(linear);
                    xml.WriteEndElement();
                    xml.WriteEndElement();
                    return new Paint($"url(#{id})", Math.Clamp(brush.Opacity, 0, 1));
                case RadialGradientBrush radial when radial.GradientStops.Count > 0:
                    var radialId = NewId("degradado");
                    xml.WriteStartElement("defs", SvgNamespace);
                    xml.WriteStartElement("radialGradient", SvgNamespace);
                    xml.WriteAttributeString("id", radialId);
                    xml.WriteAttributeString("cx", F(radial.Center.X));
                    xml.WriteAttributeString("cy", F(radial.Center.Y));
                    xml.WriteAttributeString("r", F(Math.Max(radial.RadiusX, radial.RadiusY)));
                    xml.WriteAttributeString("fx", F(radial.GradientOrigin.X));
                    xml.WriteAttributeString("fy", F(radial.GradientOrigin.Y));
                    WriteStops(radial);
                    xml.WriteEndElement();
                    xml.WriteEndElement();
                    return new Paint($"url(#{radialId})", Math.Clamp(brush.Opacity, 0, 1));
                default:
                    return DrawingParts.FlatColor(brush) is { } flat ? new Paint(Hex(flat), flat.A / 255.0) : null;
            }
        }

        private void WriteStops(GradientBrush gradient)
        {
            if (gradient.MappingMode == BrushMappingMode.Absolute)
            {
                xml.WriteAttributeString("gradientUnits", "userSpaceOnUse");
            }

            if (gradient.SpreadMethod != GradientSpreadMethod.Pad)
            {
                xml.WriteAttributeString("spreadMethod", gradient.SpreadMethod == GradientSpreadMethod.Reflect ? "reflect" : "repeat");
            }

            foreach (var stop in gradient.GradientStops.OrderBy(s => s.Offset))
            {
                xml.WriteStartElement("stop", SvgNamespace);
                xml.WriteAttributeString("offset", F(Math.Clamp(stop.Offset, 0, 1)));
                xml.WriteAttributeString("stop-color", Hex(stop.Color));
                if (stop.Color.A < 255)
                {
                    xml.WriteAttributeString("stop-opacity", F(stop.Color.A / 255.0));
                }

                xml.WriteEndElement();
            }
        }

        private string NewId(string prefix) => prefix + (++_nextId).ToString(CultureInfo.InvariantCulture);

        private sealed record Paint(string Value, double Opacity);
    }

    /// <summary>Datos de un trazado en la sintaxis de SVG (<c>M</c>, <c>L</c>, <c>C</c>, <c>Q</c>, <c>A</c>, <c>Z</c>).</summary>
    /// <param name="path">Trazado (con la transformación ya aplicada).</param>
    internal static string PathData(PathGeometry path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var d = new StringBuilder();
        foreach (var figure in path.Figures)
        {
            d.Append('M').Append(P(figure.StartPoint));
            foreach (var segment in figure.Segments)
            {
                switch (segment)
                {
                    case LineSegment line:
                        d.Append('L').Append(P(line.Point));
                        break;
                    case PolyLineSegment poly:
                        foreach (var point in poly.Points)
                        {
                            d.Append('L').Append(P(point));
                        }

                        break;
                    case BezierSegment bezier:
                        d.Append('C').Append(P(bezier.Point1)).Append(' ').Append(P(bezier.Point2)).Append(' ').Append(P(bezier.Point3));
                        break;
                    case PolyBezierSegment polyBezier:
                        for (var i = 0; i + 2 < polyBezier.Points.Count; i += 3)
                        {
                            d.Append('C').Append(P(polyBezier.Points[i])).Append(' ').Append(P(polyBezier.Points[i + 1])).Append(' ').Append(P(polyBezier.Points[i + 2]));
                        }

                        break;
                    case QuadraticBezierSegment quadratic:
                        d.Append('Q').Append(P(quadratic.Point1)).Append(' ').Append(P(quadratic.Point2));
                        break;
                    case PolyQuadraticBezierSegment polyQuadratic:
                        for (var i = 0; i + 1 < polyQuadratic.Points.Count; i += 2)
                        {
                            d.Append('Q').Append(P(polyQuadratic.Points[i])).Append(' ').Append(P(polyQuadratic.Points[i + 1]));
                        }

                        break;
                    case ArcSegment arc:
                        d.Append('A').Append(F(arc.Size.Width)).Append(' ').Append(F(arc.Size.Height)).Append(' ')
                            .Append(F(arc.RotationAngle)).Append(' ').Append(arc.IsLargeArc ? '1' : '0').Append(' ')
                            .Append(arc.SweepDirection == SweepDirection.Clockwise ? '1' : '0').Append(' ').Append(P(arc.Point));
                        break;
                }
            }

            if (figure.IsClosed)
            {
                d.Append('Z');
            }
        }

        return d.ToString();
    }

    /// <summary>Número con tres decimales como mucho y punto decimal.</summary>
    internal static string F(double value) =>
        double.IsFinite(value) ? Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture) : "0";

    private static string P(Point point) => F(point.X) + "," + F(point.Y);

    private static string Hex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    /// <summary>Quita los caracteres que XML no admite.</summary>
    private static string Clean(string text)
    {
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (char.IsHighSurrogate(ch) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                result.Append(ch).Append(text[++i]);
            }
            else if (!char.IsSurrogate(ch) && XmlConvert.IsXmlChar(ch))
            {
                result.Append(ch);
            }
        }

        return result.ToString();
    }
}
