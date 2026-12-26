using System.Globalization;
using System.Windows;
using System.Windows.Media;
using SGMM.App.Icons;
using SGMM.App.Shapes;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Views;

/// <summary>
/// Mide y dibuja nodos según su tipo (<see cref="NodeType"/>) con las formas del <see cref="ShapeRegistry"/>.
/// Lo usan el lienzo, las vistas previas del editor de tipos y el medidor de nodos.
/// </summary>
/// <remarks>
/// <para>
/// El tamaño automático se calcula así: el texto se ajusta de línea al ancho que deja el ancho máximo
/// del tipo; se le suman los márgenes interiores; el resultado se lleva al menos al ancho y el alto
/// mínimos, y la forma lo agranda lo necesario para que el contenido quepa dentro (una elipse es más
/// grande que su contenido). Con tamaño fijo, el texto se ajusta al ancho del nodo y se recorta.
/// </para>
/// <para>
/// Si el nodo tiene imagen o icono (<see cref="NodeMedia"/>), el contenido es un bloque: la imagen arriba
/// y, debajo, el texto con el icono a su izquierda, a su derecha, encima o debajo. Un nodo sin texto
/// muestra solo la imagen o el icono.
/// </para>
/// <para>
/// El modelo no limita los valores de los tipos (un archivo editado a mano puede traer un tamaño de
/// letra negativo): aquí se acotan a valores que se pueden dibujar.
/// </para>
/// </remarks>
public static class NodeRenderer
{
    /// <summary>Puntos tipográficos a unidades del lienzo (1/96 de pulgada).</summary>
    public const double PointsToDips = 96.0 / 72.0;

    // Las medidas no dependen de los PPP de la pantalla: se calculan en unidades lógicas.
    private const double MeasurePixelsPerDip = 1.0;
    private const int MaxCacheEntries = 10_000;

    /// <summary>Separación entre la imagen, el icono y el texto.</summary>
    private const double MediaGap = 4;

    private static readonly Dictionary<(string Text, NodeType Style, NodeSize Size, NodeMedia Media), Size2D> SizeCache = [];
    private static readonly Brush PlaceholderFill = Frozen(new SolidColorBrush(Color.FromArgb(0x30, 0x80, 0x80, 0x80)));
    private static readonly Pen PlaceholderPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromArgb(0xA0, 0x80, 0x80, 0x80))), 1) { DashStyle = new DashStyle([3, 2], 0) });
    private static readonly Dictionary<ColorRgba, Brush> SolidBrushes = [];
    private static readonly Dictionary<string, FontFamily> FontFamilies = new(StringComparer.Ordinal);
    private static readonly Brush ShadowBrush = Frozen(new SolidColorBrush(Color.FromArgb(0x50, 0, 0, 0)));

    /// <summary>Tamaño con el que se dibuja un nodo del mapa, en unidades del lienzo.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="node">Nodo del mapa.</param>
    public static Size2D SizeOf(MindMap map, Node node)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(node);
        return Measure(node.Text, map.GetEffectiveStyle(node.Id), node.Size, NodeMedia.Of(node));
    }

    /// <summary>Tamaño de un nodo con este texto, estilo y modo de tamaño.</summary>
    /// <param name="text">Texto.</param>
    /// <param name="style">Estilo efectivo.</param>
    /// <param name="size">Tamaño automático o fijo.</param>
    /// <param name="media">Imagen e icono del nodo.</param>
    /// <param name="registry">Formas; por defecto, <see cref="ShapeRegistry.Default"/>.</param>
    public static Size2D Measure(string text, NodeType style, NodeSize size, NodeMedia media = default, ShapeRegistry? registry = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(style);
        if (!size.IsAuto)
        {
            return size.FixedSize;
        }

        registry ??= ShapeRegistry.Default;
        var useCache = ReferenceEquals(registry, ShapeRegistry.Default);
        var key = (text, style, size, media);
        if (useCache && SizeCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var metrics = new Metrics(style);
        var shape = registry.Get(style.Shape);
        var formatted = CreateText(text, metrics, Brushes.Black, MeasurePixelsPerDip, Math.Max(10, AutoWrapWidth(text, metrics, shape) - IconExtraWidth(text, media)));
        var block = media.IsEmpty
            ? new Size(TextWidth(formatted), formatted.Height)
            : Arrange(new Size(TextWidth(formatted), formatted.Height), HasText(text), media).Total;
        var content = new Size(
            Math.Max(metrics.MinWidth, block.Width + (2 * metrics.Padding)),
            Math.Max(metrics.MinHeight, block.Height + (2 * metrics.Padding)));
        var outer = shape.GetOuterSize(content);
        var result = new Size2D(Math.Ceiling(Math.Max(1, outer.Width)), Math.Ceiling(Math.Max(1, outer.Height)));

        if (useCache)
        {
            if (SizeCache.Count > MaxCacheEntries)
            {
                SizeCache.Clear();
            }

            SizeCache[key] = result;
        }

        return result;
    }

    /// <summary>Dibuja un nodo (forma, sombra y texto) en el rectángulo indicado.</summary>
    /// <param name="dc">Contexto de dibujo.</param>
    /// <param name="bounds">Rectángulo del nodo.</param>
    /// <param name="text">Texto.</param>
    /// <param name="style">Estilo efectivo.</param>
    /// <param name="size">Tamaño automático o fijo (decide el ancho al que se ajusta el texto).</param>
    /// <param name="pixelsPerDip">PPP de la pantalla.</param>
    /// <param name="registry">Formas; por defecto, <see cref="ShapeRegistry.Default"/>.</param>
    public static void Draw(DrawingContext dc, Rect bounds, string text, NodeType style, NodeSize size, double pixelsPerDip, ShapeRegistry? registry = null) =>
        Draw(dc, bounds, text, style, size, pixelsPerDip, default, null, registry);

    /// <summary>Dibuja un nodo (forma, sombra, texto, imagen e icono) en el rectángulo indicado.</summary>
    /// <param name="dc">Contexto de dibujo.</param>
    /// <param name="bounds">Rectángulo del nodo.</param>
    /// <param name="text">Texto.</param>
    /// <param name="style">Estilo efectivo.</param>
    /// <param name="size">Tamaño automático o fijo (decide el ancho al que se ajusta el texto).</param>
    /// <param name="pixelsPerDip">PPP de la pantalla.</param>
    /// <param name="media">Imagen e icono del nodo.</param>
    /// <param name="source">De dónde salen las imágenes y los iconos; si falta alguno se dibuja un hueco.</param>
    /// <param name="registry">Formas; por defecto, <see cref="ShapeRegistry.Default"/>.</param>
    public static void Draw(DrawingContext dc, Rect bounds, string text, NodeType style, NodeSize size, double pixelsPerDip, NodeMedia media, INodeMediaSource? source, ShapeRegistry? registry = null)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(style);
        var metrics = new Metrics(style);
        var shape = (registry ?? ShapeRegistry.Default).Get(style.Shape);
        shape.Draw(dc, bounds, new ShapePaint(FillBrush(style), BorderPen(style, metrics), style.HasShadow ? ShadowBrush : null, metrics.CornerRadius));

        var wrapWidth = WrapWidthWithMedia(text, metrics, shape, size, bounds, media);
        var formatted = CreateText(text, metrics, BrushOf(style.TextColor) ?? Brushes.Transparent, pixelsPerDip, wrapWidth);
        var inner = InnerBounds(bounds, metrics, shape);
        if (!media.IsEmpty)
        {
            DrawWithMedia(dc, bounds, inner, formatted, text, style, media, source);
            return;
        }

        // Si el texto no cabe en la zona del contenido (por ejemplo, en un círculo), se centra en ella.
        var textWidth = TextWidth(formatted);
        var centerX = inner.Left + (inner.Width / 2);
        var left = textWidth <= inner.Width ? inner.Left : centerX - (textWidth / 2);
        var right = textWidth <= inner.Width ? inner.Right : centerX + (textWidth / 2);
        var originX = style.TextAlignment switch
        {
            TextAlign.Left => left,
            TextAlign.Right => right - formatted.MaxTextWidth,
            _ => ((left + right) / 2) - (formatted.MaxTextWidth / 2),
        };
        var origin = new Point(originX, inner.Top + ((inner.Height - formatted.Height) / 2));

        // Con tamaño fijo el texto puede no caber: se recorta al nodo.
        dc.PushClip(new RectangleGeometry(bounds));
        dc.DrawText(formatted, origin);
        dc.Pop();
    }

    /// <summary>
    /// Rectángulo de la imagen de un nodo, en las coordenadas de <paramref name="bounds"/>; <see langword="null"/>
    /// si el nodo no tiene imagen.
    /// </summary>
    /// <param name="bounds">Rectángulo del nodo.</param>
    /// <param name="text">Texto.</param>
    /// <param name="style">Estilo efectivo.</param>
    /// <param name="size">Tamaño automático o fijo.</param>
    /// <param name="media">Imagen e icono del nodo.</param>
    public static Rect? ImageBounds(Rect bounds, string text, NodeType style, NodeSize size, NodeMedia media)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(style);
        if (media.Image is null)
        {
            return null;
        }

        var metrics = new Metrics(style);
        var shape = ShapeRegistry.Default.Get(style.Shape);
        var formatted = CreateText(text, metrics, Brushes.Black, MeasurePixelsPerDip, WrapWidthWithMedia(text, metrics, shape, size, bounds, media));
        var arrangement = Arrange(new Size(TextWidth(formatted), formatted.Height), HasText(text), media);
        var origin = BlockOrigin(InnerBounds(bounds, metrics, shape), arrangement.Total);
        var image = arrangement.Image!.Value;
        image.Offset(origin.X, origin.Y);
        return image;
    }

    /// <summary>Tipo de letra de un estilo.</summary>
    /// <param name="style">Estilo.</param>
    public static Typeface TypefaceOf(NodeType style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return new Typeface(FontFamilyOf(style.FontFamily), style.IsItalic ? FontStyles.Italic : FontStyles.Normal, style.IsBold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
    }

    /// <summary>Tamaño de letra de un estilo en unidades del lienzo.</summary>
    /// <param name="style">Estilo.</param>
    public static double FontSizeInDips(NodeType style) => new Metrics(style).FontSize;

    /// <summary>Color de WPF equivalente.</summary>
    /// <param name="color">Color del modelo.</param>
    public static Color ToColor(ColorRgba color) => Color.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>Pincel sólido (compartido y congelado); <see langword="null"/> si el color es transparente.</summary>
    /// <param name="color">Color.</param>
    public static Brush? BrushOf(ColorRgba color)
    {
        if (color.A == 0)
        {
            return null;
        }

        if (!SolidBrushes.TryGetValue(color, out var brush))
        {
            if (SolidBrushes.Count > 1000)
            {
                SolidBrushes.Clear();
            }

            brush = Frozen(new SolidColorBrush(ToColor(color)));
            SolidBrushes[color] = brush;
        }

        return brush;
    }

    private static bool HasText(string text) => !string.IsNullOrWhiteSpace(text);

    /// <summary>Ancho que el icono quita al texto cuando va a su izquierda o a su derecha.</summary>
    private static double IconExtraWidth(string text, NodeMedia media) =>
        media.Icon is { Placement: IconPlacement.Left or IconPlacement.Right } icon && HasText(text) ? icon.ClampedSize + MediaGap : 0;

    private static double WrapWidthWithMedia(string text, Metrics metrics, IShapeRenderer shape, NodeSize size, Rect bounds, NodeMedia media) =>
        Math.Max(10, (size.IsAuto ? AutoWrapWidth(text, metrics, shape) : WrapWidth(metrics, shape, bounds)) - IconExtraWidth(text, media));

    private static Rect InnerBounds(Rect bounds, Metrics metrics, IShapeRenderer shape)
    {
        var content = shape.GetContentBounds(bounds);
        return content.Width > 2 * metrics.Padding && content.Height > 2 * metrics.Padding
            ? new Rect(content.Left + metrics.Padding, content.Top + metrics.Padding, content.Width - (2 * metrics.Padding), content.Height - (2 * metrics.Padding))
            : content;
    }

    /// <summary>Esquina del bloque de contenido centrado en la zona interior.</summary>
    private static Point BlockOrigin(Rect inner, Size block) =>
        new(inner.Left + ((inner.Width - block.Width) / 2), inner.Top + ((inner.Height - block.Height) / 2));

    /// <summary>
    /// Coloca el texto, el icono y la imagen en un bloque con la esquina en (0, 0): la imagen arriba,
    /// centrada, y debajo el texto con el icono. Sin texto, solo se colocan la imagen y el icono.
    /// </summary>
    private static Arrangement Arrange(Size text, bool hasText, NodeMedia media)
    {
        var showText = hasText || media.IsEmpty;
        var textRect = showText ? new Rect(new Point(0, 0), text) : Rect.Empty;
        var row = showText ? text : new Size(0, 0);
        Rect? icon = null;
        if (media.Icon is { } reference)
        {
            var s = reference.ClampedSize;
            if (!showText)
            {
                icon = new Rect(0, 0, s, s);
                row = new Size(s, s);
            }
            else if (reference.Placement is IconPlacement.Left or IconPlacement.Right)
            {
                row = new Size(s + MediaGap + text.Width, Math.Max(s, text.Height));
                var iconX = reference.Placement == IconPlacement.Left ? 0 : text.Width + MediaGap;
                var textX = reference.Placement == IconPlacement.Left ? s + MediaGap : 0;
                icon = new Rect(iconX, (row.Height - s) / 2, s, s);
                textRect = new Rect(textX, (row.Height - text.Height) / 2, text.Width, text.Height);
            }
            else
            {
                row = new Size(Math.Max(s, text.Width), s + MediaGap + text.Height);
                var iconY = reference.Placement == IconPlacement.Top ? 0 : text.Height + MediaGap;
                var textY = reference.Placement == IconPlacement.Top ? s + MediaGap : 0;
                icon = new Rect((row.Width - s) / 2, iconY, s, s);
                textRect = new Rect((row.Width - text.Width) / 2, textY, text.Width, text.Height);
            }
        }

        if (media.Image is not { } image)
        {
            return new Arrangement(row, textRect, icon, null);
        }

        var hasRow = row.Width > 0 || row.Height > 0;
        var total = new Size(Math.Max(image.Size.Width, row.Width), image.Size.Height + (hasRow ? MediaGap + row.Height : 0));
        var dx = (total.Width - row.Width) / 2;
        var dy = image.Size.Height + MediaGap;
        if (!textRect.IsEmpty)
        {
            textRect.Offset(dx, dy);
        }

        if (icon is Rect moved)
        {
            moved.Offset(dx, dy);
            icon = moved;
        }

        return new Arrangement(total, textRect, icon, new Rect((total.Width - image.Size.Width) / 2, 0, image.Size.Width, image.Size.Height));
    }

    private static void DrawWithMedia(DrawingContext dc, Rect bounds, Rect inner, FormattedText formatted, string text, NodeType style, NodeMedia media, INodeMediaSource? source)
    {
        var arrangement = Arrange(new Size(TextWidth(formatted), formatted.Height), HasText(text), media);
        var origin = BlockOrigin(inner, arrangement.Total);
        dc.PushClip(new RectangleGeometry(bounds));
        if (arrangement.Image is Rect imageRect && media.Image is { } image)
        {
            imageRect.Offset(origin.X, origin.Y);
            if (source?.GetImage(image.AssetName) is { } picture)
            {
                dc.DrawImage(picture, imageRect);
            }
            else
            {
                DrawPlaceholder(dc, imageRect);
            }
        }

        if (arrangement.Icon is Rect iconRect && media.Icon is { } icon)
        {
            iconRect.Offset(origin.X, origin.Y);
            if (source?.GetIcon(icon.Key) is { } definition)
            {
                IconRenderer.Draw(dc, definition, iconRect, ToColor(icon.Color ?? style.TextColor));
            }
            else
            {
                DrawPlaceholder(dc, iconRect);
            }
        }

        if (!arrangement.Text.IsEmpty)
        {
            var rect = arrangement.Text;
            rect.Offset(origin.X, origin.Y);
            var originX = style.TextAlignment switch
            {
                TextAlign.Left => rect.Left,
                TextAlign.Right => rect.Right - formatted.MaxTextWidth,
                _ => ((rect.Left + rect.Right) / 2) - (formatted.MaxTextWidth / 2),
            };
            dc.DrawText(formatted, new Point(originX, rect.Top));
        }

        dc.Pop();
    }

    /// <summary>Hueco de una imagen o un icono que no se encuentra (por ejemplo, un archivo dañado).</summary>
    private static void DrawPlaceholder(DrawingContext dc, Rect rect)
    {
        dc.DrawRectangle(PlaceholderFill, PlaceholderPen, rect);
        dc.DrawLine(PlaceholderPen, rect.TopLeft, rect.BottomRight);
        dc.DrawLine(PlaceholderPen, rect.TopRight, rect.BottomLeft);
    }

    private static Brush? FillBrush(NodeType style)
    {
        if (style.FillStyle == FillStyle.Solid || style.Fill == style.FillEnd)
        {
            return BrushOf(style.Fill);
        }

        if (style.Fill.A == 0 && style.FillEnd.A == 0)
        {
            return null;
        }

        var end = style.FillStyle == FillStyle.HorizontalGradient ? new Point(1, 0) : new Point(0, 1);
        return Frozen(new LinearGradientBrush(ToColor(style.Fill), ToColor(style.FillEnd), new Point(0, 0), end));
    }

    private static Pen? BorderPen(NodeType style, Metrics metrics)
    {
        if (metrics.BorderThickness <= 0 || BrushOf(style.BorderColor) is not { } brush)
        {
            return null;
        }

        var pen = new Pen(brush, metrics.BorderThickness) { LineJoin = PenLineJoin.Round };
        switch (style.BorderStyle)
        {
            case LineStyle.Dashed:
                pen.DashStyle = new DashStyle([4, 2], 0);
                break;
            case LineStyle.Dotted:
                // Con extremos redondos, un guion de longitud 0 se ve como un punto.
                pen.DashStyle = new DashStyle([0, 2], 0);
                pen.DashCap = PenLineCap.Round;
                break;
        }

        return Frozen(pen);
    }

    /// <summary>
    /// Ancho al que se ajusta el texto de un nodo de tamaño automático: el mayor con el que la forma no
    /// pasa del ancho máximo. En formas cuyo margen lateral depende de la altura (hexágono, rombo,
    /// cápsula…), se calcula con la altura del texto y, si al ajustarlo crece, se repite una vez.
    /// </summary>
    private static double AutoWrapWidth(string text, Metrics metrics, IShapeRenderer shape)
    {
        var padding = 2 * metrics.Padding;
        var plain = Math.Max(10, metrics.MaxWidth - padding);
        var height = Math.Max(metrics.MinHeight, CreateText(text, metrics, Brushes.Black, MeasurePixelsPerDip, plain).Height + padding);
        var wrap = Math.Max(10, MaxContentWidth(shape, metrics.MaxWidth, height) - padding);
        if (wrap < plain)
        {
            var taller = Math.Max(metrics.MinHeight, CreateText(text, metrics, Brushes.Black, MeasurePixelsPerDip, wrap).Height + padding);
            if (taller > height)
            {
                wrap = Math.Max(10, MaxContentWidth(shape, metrics.MaxWidth, taller) - padding);
            }
        }

        return wrap;
    }

    /// <summary>Mayor ancho de contenido con el que la forma no pasa de <paramref name="maxOuterWidth"/>.</summary>
    private static double MaxContentWidth(IShapeRenderer shape, double maxOuterWidth, double contentHeight)
    {
        if (shape.GetOuterSize(new Size(maxOuterWidth, contentHeight)).Width <= maxOuterWidth)
        {
            return maxOuterWidth;
        }

        // Las formas crecen con el contenido: búsqueda binaria.
        double low = 0;
        var high = maxOuterWidth;
        for (var i = 0; i < 24; i++)
        {
            var middle = (low + high) / 2;
            if (shape.GetOuterSize(new Size(middle, contentHeight)).Width <= maxOuterWidth)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private static double WrapWidth(Metrics metrics, IShapeRenderer shape, Rect bounds) =>
        Math.Max(10, shape.GetContentBounds(bounds).Width - (2 * metrics.Padding));

    /// <summary>
    /// Ancho del texto. Incluye los espacios del final (el usuario los ve al escribir), pero no pasa
    /// del ancho de ajuste: al partir una línea por un espacio, ese espacio no cuenta.
    /// </summary>
    private static double TextWidth(FormattedText text) => Math.Min(text.WidthIncludingTrailingWhitespace, text.MaxTextWidth);

    private static FormattedText CreateText(string content, Metrics metrics, Brush brush, double pixelsPerDip, double maxWidth)
    {
        // Un texto vacío mediría cero de alto: se mide un espacio para que el nodo tenga una línea.
        return new FormattedText(
            content.Length == 0 ? " " : content,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            metrics.Typeface,
            metrics.FontSize,
            brush,
            pixelsPerDip)
        {
            MaxTextWidth = maxWidth,
            TextAlignment = metrics.Alignment,
            Trimming = TextTrimming.None,
        };
    }

    internal static FontFamily FontFamilyOf(string name)
    {
        var key = string.IsNullOrWhiteSpace(name) ? "Segoe UI" : name;
        if (!FontFamilies.TryGetValue(key, out var family))
        {
            family = new FontFamily(key);
            FontFamilies[key] = family;
        }

        return family;
    }

    private static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }

    /// <summary>Posición del texto, el icono y la imagen dentro del bloque de contenido.</summary>
    private readonly record struct Arrangement(Size Total, Rect Text, Rect? Icon, Rect? Image);

    /// <summary>Medidas de un estilo acotadas a valores que se pueden dibujar.</summary>
    private readonly struct Metrics
    {
        public Metrics(NodeType style)
        {
            Typeface = TypefaceOf(style);
            FontSize = Clamp(style.FontSize, 1, 400, 12) * PointsToDips;
            Padding = Clamp(style.Padding, 0, 200, 8);
            BorderThickness = Clamp(style.BorderThickness, 0, 50, 1);
            CornerRadius = Clamp(style.CornerRadius, 0, 500, 6);
            MinWidth = Clamp(style.MinWidth, 0, 5000, 0);
            MinHeight = Clamp(style.MinHeight, 0, 5000, 0);
            MaxWidth = Math.Max(Clamp(style.MaxWidth, 20, 5000, 260), MinWidth);
            Alignment = style.TextAlignment switch
            {
                TextAlign.Left => TextAlignment.Left,
                TextAlign.Right => TextAlignment.Right,
                _ => TextAlignment.Center,
            };
        }

        public Typeface Typeface { get; }

        public double FontSize { get; }

        public double Padding { get; }

        public double BorderThickness { get; }

        public double CornerRadius { get; }

        public double MinWidth { get; }

        public double MinHeight { get; }

        public double MaxWidth { get; }

        public TextAlignment Alignment { get; }

        private static double Clamp(double value, double min, double max, double fallback) =>
            double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
    }
}
