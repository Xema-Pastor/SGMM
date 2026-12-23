using System.Globalization;
using System.Windows;
using System.Windows.Media;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Views;

/// <summary>
/// Estilo único y fijo con el que se dibujan, por ahora, los nodos y los conectores.
/// Los tipos visuales de la paleta del mapa llegarán más adelante.
/// </summary>
internal static class NodeAppearance
{
    public static readonly Typeface NormalTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    public static readonly Typeface RootTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    public const double NormalFontSize = 14;
    public const double RootFontSize = 18;

    public static readonly Brush CanvasBackground = Frozen(new SolidColorBrush(Color.FromRgb(0xF6, 0xF7, 0xF9)));
    public static readonly Brush NodeFill = Brushes.White;
    public static readonly Brush NodeText = Frozen(new SolidColorBrush(Color.FromRgb(0x1F, 0x29, 0x33)));
    public static readonly Pen NodeBorder = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x4A, 0x6F, 0xA5))), 1.25));
    public static readonly Brush RootFill = Frozen(new SolidColorBrush(Color.FromRgb(0x1F, 0x4E, 0x79)));
    public static readonly Brush RootText = Brushes.White;
    public static readonly Pen SelectionPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0xF2, 0x8C, 0x28))), 2.5));
    public static readonly Brush PlainTextSelectionFill = Frozen(new SolidColorBrush(Color.FromArgb(0x22, 0xF2, 0x8C, 0x28)));
    public static readonly Pen BranchPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x7F, 0x95, 0xB8))), 1.6));
    public static readonly Pen FreeConnectorPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0x9A))), 1.4) { DashStyle = DashStyles.Dash });
    public static readonly Brush RubberBandFill = Frozen(new SolidColorBrush(Color.FromArgb(0x26, 0x33, 0x7A, 0xD6)));
    public static readonly Pen RubberBandPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x33, 0x7A, 0xD6))), 1));

    /// <summary>Resalte del nodo de destino válido (nuevo padre o destino de una conexión).</summary>
    public static readonly Pen TargetPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x2E, 0x9E, 0x5B))), 3));
    public static readonly Brush TargetFill = Frozen(new SolidColorBrush(Color.FromArgb(0x26, 0x2E, 0x9E, 0x5B)));

    /// <summary>Resalte de un destino no válido (por ejemplo, un descendiente: se crearía un ciclo).</summary>
    public static readonly Pen InvalidTargetPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0xD1, 0x34, 0x38))), 2.5) { DashStyle = DashStyles.Dash });

    /// <summary>Indicador de rama plegada: círculo con el número de nodos ocultos.</summary>
    public static readonly Brush FoldBadgeFill = Brushes.White;
    public static readonly Brush FoldBadgeText = Frozen(new SolidColorBrush(Color.FromRgb(0x1F, 0x4E, 0x79)));

    /// <summary>Línea de vista previa de la rama o la conexión que se va a crear.</summary>
    public static readonly Pen PreviewLinePen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x2E, 0x9E, 0x5B))), 2) { DashStyle = DashStyles.Dash });

    private const double NormalMaxTextWidth = 260;
    private const double RootMaxTextWidth = 320;
    private const double MinWidth = 48;

    // Las medidas no dependen de los PPP de la pantalla: se calculan en unidades lógicas.
    private const double MeasurePixelsPerDip = 1.0;

    private static readonly Dictionary<(string Text, NodeKind Kind, bool IsRoot), Size2D> _sizeCache = [];

    /// <summary>Márgenes interiores entre el borde y el texto.</summary>
    public static Thickness PaddingOf(Node node) => PaddingOf(node.Kind, node.IsRoot);

    /// <summary>Radio de las esquinas.</summary>
    public static double CornerRadiusOf(Node node) => node.IsRoot ? 10 : 6;

    public static Typeface TypefaceOf(Node node) => node.IsRoot ? RootTypeface : NormalTypeface;

    public static double FontSizeOf(Node node) => node.IsRoot ? RootFontSize : NormalFontSize;

    /// <summary>Tamaño con el que se dibuja el nodo, en unidades del lienzo.</summary>
    public static Size2D SizeOf(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Size.IsAuto ? Measure(node.Text, node.Kind, node.IsRoot) : node.Size.FixedSize;
    }

    /// <summary>Tamaño automático de un nodo con este texto, clase y papel en el mapa.</summary>
    public static Size2D Measure(string text, NodeKind kind, bool isRoot)
    {
        var key = (text, kind, isRoot);
        if (_sizeCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        if (_sizeCache.Count > 10_000)
        {
            _sizeCache.Clear();
        }

        var formatted = CreateText(text, isRoot, NodeText, MeasurePixelsPerDip, centered: false, maxWidth: null);
        var padding = PaddingOf(kind, isRoot);
        var size = new Size2D(
            Math.Ceiling(Math.Max(MinWidth, formatted.WidthIncludingTrailingWhitespace + padding.Left + padding.Right)),
            Math.Ceiling(formatted.Height + padding.Top + padding.Bottom));
        _sizeCache[key] = size;
        return size;
    }

    /// <summary>Texto del nodo preparado para dibujarlo, centrado en el ancho indicado.</summary>
    /// <param name="node">Nodo.</param>
    /// <param name="brush">Color del texto.</param>
    /// <param name="pixelsPerDip">PPP de la pantalla.</param>
    /// <param name="width">Ancho disponible para el texto.</param>
    public static FormattedText CreateText(Node node, Brush brush, double pixelsPerDip, double width) =>
        CreateText(node.Text, node.IsRoot, brush, pixelsPerDip, centered: true, maxWidth: width);

    private static Thickness PaddingOf(NodeKind kind, bool isRoot) => isRoot
        ? new Thickness(20, 12, 20, 12)
        : kind == NodeKind.PlainText ? new Thickness(4, 2, 4, 2) : new Thickness(12, 7, 12, 7);

    private static FormattedText CreateText(string content, bool isRoot, Brush brush, double pixelsPerDip, bool centered, double? maxWidth)
    {
        // Un texto vacío mediría cero de alto: se mide un espacio para que el nodo tenga una línea.
        return new FormattedText(
            content.Length == 0 ? " " : content,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            isRoot ? RootTypeface : NormalTypeface,
            isRoot ? RootFontSize : NormalFontSize,
            brush,
            pixelsPerDip)
        {
            MaxTextWidth = Math.Max(1, maxWidth ?? (isRoot ? RootMaxTextWidth : NormalMaxTextWidth)),
            TextAlignment = centered ? TextAlignment.Center : TextAlignment.Left,
            Trimming = TextTrimming.None,
        };
    }

    private static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
