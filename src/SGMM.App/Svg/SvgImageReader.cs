using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;

namespace SGMM.App.Svg;

/// <summary>Imagen SVG convertida en un dibujo de WPF.</summary>
/// <param name="Drawing">Dibujo, congelado, que ocupa exactamente el rectángulo (0, 0, ancho, alto).</param>
/// <param name="Width">Ancho natural, en unidades del lienzo.</param>
/// <param name="Height">Alto natural, en unidades del lienzo.</param>
/// <param name="IgnoredElements">Número de elementos que no se han podido dibujar (texto, degradados, imágenes…).</param>
public sealed record SvgImage(Drawing Drawing, double Width, double Height, int IgnoredElements);

/// <summary>
/// Lee imágenes SVG «básicas» y las convierte en dibujos de WPF, sin dependencias externas.
/// </summary>
/// <remarks>
/// <para>
/// Se dibujan: <c>path</c>, <c>rect</c> (con esquinas redondeadas), <c>circle</c>, <c>ellipse</c>,
/// <c>line</c>, <c>polyline</c>, <c>polygon</c> y los grupos <c>g</c> (también anidados en otro <c>svg</c>),
/// con <c>fill</c>, <c>stroke</c>, <c>stroke-width</c>, <c>opacity</c>, <c>fill-opacity</c>,
/// <c>stroke-opacity</c>, <c>fill-rule</c>, <c>stroke-linecap</c>, <c>stroke-linejoin</c>,
/// <c>display</c>, <c>visibility</c> y <c>transform</c>, como atributos o en <c>style</c>, y con herencia de
/// los grupos. Colores: con nombre, <c>#rgb</c>, <c>#rrggbb</c>, <c>#rrggbbaa</c>, <c>rgb()</c> y <c>rgba()</c>.
/// </para>
/// <para>
/// No se dibujan (se cuentan en <see cref="SvgImage.IgnoredElements"/>): texto, degradados y patrones (se
/// usa el color de reserva o gris), imágenes incrustadas, <c>use</c>, filtros, máscaras ni hojas de estilo.
/// </para>
/// <para>
/// El XML se lee sin DTD ni entidades externas: un archivo SVG no puede hacer que se lean otros archivos.
/// </para>
/// </remarks>
public static class SvgImageReader
{
    private const double DefaultWidth = 300;
    private const double DefaultHeight = 150;
    private const int MaxElements = 200_000;
    private static readonly XNamespace SvgNs = "http://www.w3.org/2000/svg";
    private static readonly Color Fallback = Color.FromRgb(0x80, 0x80, 0x80);

    private static readonly HashSet<string> Skipped = new(StringComparer.Ordinal)
    {
        "defs", "title", "desc", "metadata", "style", "script", "symbol", "clipPath", "mask",
        "linearGradient", "radialGradient", "pattern", "filter", "marker", "namedview",
    };

    /// <summary>Lee una imagen SVG.</summary>
    /// <param name="content">Contenido del archivo.</param>
    /// <exception cref="FormatException">Si no es un documento SVG.</exception>
    public static SvgImage Read(byte[] content)
    {
        ArgumentNullException.ThrowIfNull(content);
        XDocument document;
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Ignore,
                XmlResolver = null,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true,
            };
            using var stream = new MemoryStream(content, writable: false);
            using var reader = XmlReader.Create(stream, settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException e)
        {
            throw new FormatException($"El archivo SVG no es un XML válido: {e.Message}", e);
        }

        var root = document.Root;
        if (root is null || root.Name.LocalName != "svg")
        {
            throw new FormatException("El archivo no es una imagen SVG: falta el elemento <svg>.");
        }

        var (width, height, viewBox) = ReadSize(root);
        var state = new Context();
        var content2 = new DrawingGroup();
        DrawChildren(root, Style.Initial.Inherit(root), content2.Children, state);

        var group = new DrawingGroup();
        // Fija los límites del dibujo al rectángulo de la imagen, aunque el contenido sea menor o mayor.
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, width, height))));
        content2.Transform = ViewBoxTransform(viewBox, width, height, ReadAspect(root));
        group.Children.Add(content2);
        group.ClipGeometry = new RectangleGeometry(new Rect(0, 0, width, height));
        group.Freeze();
        return new SvgImage(group, width, height, state.Ignored);
    }

    /// <summary>Tamaño natural y caja de visualización del elemento <c>svg</c> raíz.</summary>
    private static (double Width, double Height, Rect? ViewBox) ReadSize(XElement root)
    {
        var viewBox = ParseViewBox((string?)root.Attribute("viewBox"));
        var width = ParseLength((string?)root.Attribute("width"));
        var height = ParseLength((string?)root.Attribute("height"));
        if (width is null && height is null && viewBox is Rect box)
        {
            return (box.Width, box.Height, viewBox);
        }

        if (viewBox is Rect ratioBox && ratioBox.Height > 0)
        {
            var ratio = ratioBox.Width / ratioBox.Height;
            width ??= height * ratio;
            height ??= width / ratio;
        }

        return (width ?? DefaultWidth, height ?? DefaultHeight, viewBox);
    }

    private static Rect? ParseViewBox(string? text)
    {
        var numbers = ParseNumbers(text);
        return numbers.Count == 4 && numbers[2] > 0 && numbers[3] > 0 ? new Rect(numbers[0], numbers[1], numbers[2], numbers[3]) : null;
    }

    /// <summary>Longitud absoluta en unidades del lienzo (96 por pulgada); <see langword="null"/> si es relativa o no válida.</summary>
    internal static double? ParseLength(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var t = text.Trim();
        var factor = 1.0;
        foreach (var (unit, f) in new[] { ("px", 1.0), ("pt", 96.0 / 72), ("pc", 16.0), ("mm", 96 / 25.4), ("cm", 96 / 2.54), ("in", 96.0) })
        {
            if (t.EndsWith(unit, StringComparison.OrdinalIgnoreCase))
            {
                t = t[..^unit.Length];
                factor = f;
                break;
            }
        }

        if (t.EndsWith('%') || t.EndsWith("em", StringComparison.OrdinalIgnoreCase) || t.EndsWith("ex", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value > 0 && double.IsFinite(value)
            ? value * factor
            : null;
    }

    private static (bool None, AlignmentX X, AlignmentY Y, bool Slice) ReadAspect(XElement svg)
    {
        var text = ((string?)svg.Attribute("preserveAspectRatio") ?? "xMidYMid meet").Trim();
        if (text.StartsWith("none", StringComparison.Ordinal))
        {
            return (true, AlignmentX.Center, AlignmentY.Center, false);
        }

        var x = text.Contains("xMin", StringComparison.Ordinal) ? AlignmentX.Left : text.Contains("xMax", StringComparison.Ordinal) ? AlignmentX.Right : AlignmentX.Center;
        var y = text.Contains("YMin", StringComparison.Ordinal) ? AlignmentY.Top : text.Contains("YMax", StringComparison.Ordinal) ? AlignmentY.Bottom : AlignmentY.Center;
        return (false, x, y, text.Contains("slice", StringComparison.Ordinal));
    }

    private static Transform ViewBoxTransform(Rect? viewBox, double width, double height, (bool None, AlignmentX X, AlignmentY Y, bool Slice) aspect)
    {
        if (viewBox is not Rect box)
        {
            return Transform.Identity;
        }

        var sx = width / box.Width;
        var sy = height / box.Height;
        if (!aspect.None)
        {
            var s = aspect.Slice ? Math.Max(sx, sy) : Math.Min(sx, sy);
            sx = sy = s;
        }

        var extraX = width - (box.Width * sx);
        var extraY = height - (box.Height * sy);
        var dx = aspect.X switch { AlignmentX.Left => 0, AlignmentX.Right => extraX, _ => extraX / 2 };
        var dy = aspect.Y switch { AlignmentY.Top => 0, AlignmentY.Bottom => extraY, _ => extraY / 2 };
        var matrix = new Matrix(sx, 0, 0, sy, dx - (box.X * sx), dy - (box.Y * sy));
        return new MatrixTransform(matrix);
    }

    private static void DrawChildren(XElement parent, Style style, DrawingCollection output, Context state)
    {
        foreach (var element in parent.Elements())
        {
            if (++state.Count > MaxElements)
            {
                return;
            }

            var name = element.Name.LocalName;
            if (element.Name.Namespace != SvgNs && element.Name.Namespace != XNamespace.None)
            {
                // Elementos de otras aplicaciones (Inkscape, Illustrator…): no forman parte del dibujo.
                continue;
            }

            if (Skipped.Contains(name))
            {
                continue;
            }

            var own = style.Inherit(element);
            if (!own.Displayed)
            {
                continue;
            }

            var transform = ParseTransform((string?)element.Attribute("transform"));
            switch (name)
            {
                case "g" or "a" or "switch" or "svg":
                {
                    var group = new DrawingGroup { Opacity = own.Opacity };
                    if (name == "svg" && element.Parent is not null)
                    {
                        var x = ParseLength((string?)element.Attribute("x")) ?? 0;
                        var y = ParseLength((string?)element.Attribute("y")) ?? 0;
                        var (w, h, box) = ReadSize(element);
                        var nested = new TransformGroup();
                        nested.Children.Add(ViewBoxTransform(box, w, h, ReadAspect(element)));
                        nested.Children.Add(new TranslateTransform(x, y));
                        group.Transform = nested;
                    }
                    else if (transform is not null)
                    {
                        group.Transform = transform;
                    }

                    DrawChildren(element, own with { Opacity = 1 }, group.Children, state);
                    output.Add(group);
                    break;
                }

                default:
                {
                    var geometry = ShapeGeometry(element, own.FillRule);
                    if (geometry is null)
                    {
                        state.Ignored++;
                        continue;
                    }

                    if (transform is not null)
                    {
                        geometry.Transform = transform;
                    }

                    var fill = name == "line" ? null : own.FillBrush(state);
                    var drawing = new GeometryDrawing(fill, own.StrokePen(state), geometry);
                    if (own.Opacity < 1)
                    {
                        var group = new DrawingGroup { Opacity = own.Opacity };
                        group.Children.Add(drawing);
                        output.Add(group);
                    }
                    else
                    {
                        output.Add(drawing);
                    }

                    break;
                }
            }
        }
    }

    /// <summary>Geometría de una forma básica; <see langword="null"/> si el elemento no es una forma o no se puede dibujar.</summary>
    private static Geometry? ShapeGeometry(XElement e, FillRule fillRule)
    {
        double N(string attribute) => ParseLength((string?)e.Attribute(attribute)) ?? ParseSignedNumber((string?)e.Attribute(attribute)) ?? 0;

        switch (e.Name.LocalName)
        {
            case "path":
                return SvgPathParser.Parse((string?)e.Attribute("d"), fillRule).Clone();

            case "rect":
            {
                var width = N("width");
                var height = N("height");
                if (width <= 0 || height <= 0)
                {
                    return null;
                }

                var rx = e.Attribute("rx") is null ? (double?)null : N("rx");
                var ry = e.Attribute("ry") is null ? (double?)null : N("ry");
                var radiusX = Math.Min(rx ?? ry ?? 0, width / 2);
                var radiusY = Math.Min(ry ?? rx ?? 0, height / 2);
                return new RectangleGeometry(new Rect(N("x"), N("y"), width, height), radiusX, radiusY);
            }

            case "circle":
            {
                var r = N("r");
                return r > 0 ? new EllipseGeometry(new Point(N("cx"), N("cy")), r, r) : null;
            }

            case "ellipse":
            {
                var rx = N("rx");
                var ry = N("ry");
                return rx > 0 && ry > 0 ? new EllipseGeometry(new Point(N("cx"), N("cy")), rx, ry) : null;
            }

            case "line":
                return new LineGeometry(new Point(N("x1"), N("y1")), new Point(N("x2"), N("y2")));

            case "polyline" or "polygon":
            {
                var numbers = ParseNumbers((string?)e.Attribute("points"));
                if (numbers.Count < 4)
                {
                    return null;
                }

                var figure = new PathFigure
                {
                    StartPoint = new Point(numbers[0], numbers[1]),
                    IsClosed = e.Name.LocalName == "polygon",
                    IsFilled = true,
                };
                for (var i = 2; i + 1 < numbers.Count; i += 2)
                {
                    figure.Segments.Add(new LineSegment(new Point(numbers[i], numbers[i + 1]), isStroked: true));
                }

                return new PathGeometry([figure]) { FillRule = fillRule };
            }

            default:
                return null;
        }
    }

    private static double? ParseSignedNumber(string? text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : null;

    internal static List<double> ParseNumbers(string? text)
    {
        var result = new List<double>();
        if (string.IsNullOrWhiteSpace(text))
        {
            return result;
        }

        var i = 0;
        while (i < text.Length)
        {
            while (i < text.Length && (char.IsWhiteSpace(text[i]) || text[i] == ','))
            {
                i++;
            }

            var start = i;
            if (i < text.Length && text[i] is '+' or '-')
            {
                i++;
            }

            var dot = false;
            while (i < text.Length && (char.IsAsciiDigit(text[i]) || (text[i] == '.' && !dot)))
            {
                dot |= text[i] == '.';
                i++;
            }

            if (i < text.Length && text[i] is 'e' or 'E')
            {
                i++;
                if (i < text.Length && text[i] is '+' or '-')
                {
                    i++;
                }

                while (i < text.Length && char.IsAsciiDigit(text[i]))
                {
                    i++;
                }
            }

            if (i == start)
            {
                // Carácter inesperado: se para aquí.
                break;
            }

            if (!double.TryParse(text.AsSpan(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                break;
            }

            result.Add(value);
        }

        return result;
    }

    /// <summary>Lista de transformaciones de SVG; <see langword="null"/> si no hay ninguna válida.</summary>
    internal static Transform? ParseTransform(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var matrix = Matrix.Identity;
        var any = false;
        var i = 0;
        while (i < text.Length)
        {
            var open = text.IndexOf('(', i);
            var close = open < 0 ? -1 : text.IndexOf(')', open);
            if (open < 0 || close < 0)
            {
                break;
            }

            var name = text[i..open].Trim(' ', ',', '\t', '\r', '\n');
            var n = ParseNumbers(text[(open + 1)..close]);
            var m = Matrix.Identity;
            var valid = true;
            switch (name)
            {
                case "matrix" when n.Count == 6:
                    m = new Matrix(n[0], n[1], n[2], n[3], n[4], n[5]);
                    break;
                case "translate" when n.Count is 1 or 2:
                    m.Translate(n[0], n.Count == 2 ? n[1] : 0);
                    break;
                case "scale" when n.Count is 1 or 2:
                    m.Scale(n[0], n.Count == 2 ? n[1] : n[0]);
                    break;
                case "rotate" when n.Count == 1:
                    m.Rotate(n[0]);
                    break;
                case "rotate" when n.Count == 3:
                    m.RotateAt(n[0], n[1], n[2]);
                    break;
                case "skewX" when n.Count == 1:
                    m.Skew(n[0], 0);
                    break;
                case "skewY" when n.Count == 1:
                    m.Skew(0, n[0]);
                    break;
                default:
                    valid = false;
                    break;
            }

            if (valid)
            {
                // En SVG, la transformación de la derecha se aplica primero.
                matrix = m * matrix;
                any = true;
            }

            i = close + 1;
        }

        return any ? new MatrixTransform(matrix) : null;
    }

    /// <summary>Color de SVG; <see langword="null"/> si es <c>none</c>. Los colores que no se entienden dan gris.</summary>
    internal static Color? ParseColor(string text, Color currentColor, out bool understood)
    {
        understood = true;
        var t = text.Trim();
        if (t.Length == 0 || t == "none" || t == "transparent")
        {
            return null;
        }

        if (t == "currentColor")
        {
            return currentColor;
        }

        if (t.StartsWith("url(", StringComparison.Ordinal))
        {
            // Degradado o patrón: se usa el color de reserva si lo hay; si no, gris.
            understood = false;
            var end = t.IndexOf(')', StringComparison.Ordinal);
            var rest = end < 0 ? string.Empty : t[(end + 1)..].Trim();
            return rest.Length > 0 ? ParseColor(rest, currentColor, out _) : Fallback;
        }

        if (t[0] == '#')
        {
            var hex = t[1..];
            if (hex.Length is 3 or 4)
            {
                hex = string.Concat(hex.Select(c => new string(c, 2)));
            }

            if (hex.Length is 6 or 8 && uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value))
            {
                return hex.Length == 6
                    ? Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value)
                    : Color.FromArgb((byte)value, (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8));
            }
        }
        else if (t.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
        {
            var open = t.IndexOf('(', StringComparison.Ordinal);
            var close = t.LastIndexOf(')');
            if (open > 0 && close > open)
            {
                var parts = t[(open + 1)..close].Split([',', ' ', '/'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length is 3 or 4)
                {
                    byte Channel(string p) => p.EndsWith('%')
                        ? (byte)Math.Clamp(Math.Round(Parse(p[..^1]) * 2.55), 0, 255)
                        : (byte)Math.Clamp(Math.Round(Parse(p)), 0, 255);
                    var alpha = parts.Length == 4
                        ? (byte)Math.Clamp(Math.Round((parts[3].EndsWith('%') ? Parse(parts[3][..^1]) / 100 : Parse(parts[3])) * 255), 0, 255)
                        : (byte)255;
                    return Color.FromArgb(alpha, Channel(parts[0]), Channel(parts[1]), Channel(parts[2]));
                }
            }
        }
        else if (t.All(char.IsAsciiLetter))
        {
            try
            {
                // Los nombres de color de CSS coinciden con los de WPF (red, steelblue…).
                if (ColorConverter.ConvertFromString(t) is Color named)
                {
                    return named;
                }
            }
            catch (Exception e) when (e is FormatException or NotSupportedException)
            {
            }
        }

        understood = false;
        return Fallback;
    }

    private static double Parse(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : 0;

    private sealed class Context
    {
        public int Count { get; set; }

        public int Ignored { get; set; }
    }

    /// <summary>Propiedades de presentación heredables.</summary>
    private sealed record Style
    {
        public static Style Initial { get; } = new();

        public string Fill { get; init; } = "black";

        public string Stroke { get; init; } = "none";

        public double StrokeWidth { get; init; } = 1;

        public double FillOpacity { get; init; } = 1;

        public double StrokeOpacity { get; init; } = 1;

        public double Opacity { get; init; } = 1;

        public FillRule FillRule { get; init; } = FillRule.Nonzero;

        public PenLineCap LineCap { get; init; } = PenLineCap.Flat;

        public PenLineJoin LineJoin { get; init; } = PenLineJoin.Miter;

        public Color CurrentColor { get; init; } = Colors.Black;

        public bool Displayed { get; init; } = true;

        public bool Visible { get; init; } = true;

        /// <summary>Estilo de un elemento: el heredado con sus atributos y su <c>style</c> aplicados.</summary>
        public Style Inherit(XElement element)
        {
            var result = this with { Opacity = 1, Displayed = true };
            foreach (var attribute in element.Attributes())
            {
                result = result.With(attribute.Name.LocalName, attribute.Value);
            }

            if ((string?)element.Attribute("style") is { } inline)
            {
                foreach (var declaration in inline.Split(';', StringSplitOptions.RemoveEmptyEntries))
                {
                    var colon = declaration.IndexOf(':', StringComparison.Ordinal);
                    if (colon > 0)
                    {
                        result = result.With(declaration[..colon].Trim(), declaration[(colon + 1)..].Replace("!important", string.Empty, StringComparison.Ordinal).Trim());
                    }
                }
            }

            return result;
        }

        public Brush? FillBrush(Context state) => Visible ? MakeBrush(Fill, FillOpacity, state, CurrentColor) : null;

        public Pen? StrokePen(Context state)
        {
            if (!Visible || StrokeWidth <= 0 || MakeBrush(Stroke, StrokeOpacity, state, CurrentColor) is not { } brush)
            {
                return null;
            }

            var pen = new Pen(brush, StrokeWidth) { StartLineCap = LineCap, EndLineCap = LineCap, LineJoin = LineJoin };
            pen.Freeze();
            return pen;
        }

        private static Brush? MakeBrush(string value, double opacity, Context state, Color currentColor)
        {
            if (ParseColor(value, currentColor, out var understood) is not Color color)
            {
                return null;
            }

            if (!understood)
            {
                state.Ignored++;
            }

            var brush = new SolidColorBrush(color) { Opacity = Math.Clamp(opacity, 0, 1) };
            brush.Freeze();
            return brush;
        }

        private Style With(string name, string value)
        {
            var v = value.Trim();
            if (v == "inherit")
            {
                return this;
            }

            return name switch
            {
                "fill" => this with { Fill = v },
                "stroke" => this with { Stroke = v },
                "stroke-width" => SvgImageReader.ParseLength(v) is double w ? this with { StrokeWidth = w } : v == "0" ? this with { StrokeWidth = 0 } : this,
                "fill-opacity" => this with { FillOpacity = Opacity01(v) },
                "stroke-opacity" => this with { StrokeOpacity = Opacity01(v) },
                "opacity" => this with { Opacity = Opacity01(v) },
                "fill-rule" => this with { FillRule = v == "evenodd" ? FillRule.EvenOdd : FillRule.Nonzero },
                "stroke-linecap" => this with { LineCap = v switch { "round" => PenLineCap.Round, "square" => PenLineCap.Square, _ => PenLineCap.Flat } },
                "stroke-linejoin" => this with { LineJoin = v switch { "round" => PenLineJoin.Round, "bevel" => PenLineJoin.Bevel, _ => PenLineJoin.Miter } },
                "color" => ParseColor(v, CurrentColor, out _) is Color c ? this with { CurrentColor = c } : this,
                "display" => this with { Displayed = v != "none" },
                "visibility" => this with { Visible = v is not ("hidden" or "collapse") },
                _ => this,
            };
        }

        private static double Opacity01(string text) =>
            text.EndsWith('%') ? Math.Clamp(Parse(text[..^1]) / 100, 0, 1) : Math.Clamp(Parse(text), 0, 1);
    }
}
