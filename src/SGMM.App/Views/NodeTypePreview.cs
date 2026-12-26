using System.Windows;
using System.Windows.Media;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Views;

/// <summary>
/// Vista previa de un tipo de nodo: dibuja un nodo con el texto indicado, centrado, igual que en el
/// lienzo. Se vuelve a dibujar cada vez que cambia el tipo o el texto.
/// </summary>
public sealed class NodeTypePreview : FrameworkElement
{
    /// <summary>Tipo que se muestra.</summary>
    public static readonly DependencyProperty NodeStyleProperty = DependencyProperty.Register(
        nameof(NodeStyle),
        typeof(NodeType),
        typeof(NodeTypePreview),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Texto del nodo.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(NodeTypePreview),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Fondo detrás del nodo (el del lienzo).</summary>
    public static readonly DependencyProperty CanvasBrushProperty = DependencyProperty.Register(
        nameof(CanvasBrush),
        typeof(Brush),
        typeof(NodeTypePreview),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Tipo que se muestra.</summary>
    public NodeType? NodeStyle
    {
        get => (NodeType?)GetValue(NodeStyleProperty);
        set => SetValue(NodeStyleProperty, value);
    }

    /// <summary>Texto del nodo.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Fondo detrás del nodo.</summary>
    public Brush CanvasBrush
    {
        get => (Brush)GetValue(CanvasBrushProperty);
        set => SetValue(CanvasBrushProperty, value);
    }

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        var area = new Rect(RenderSize);
        drawingContext.DrawRectangle(CanvasBrush, null, area);
        if (NodeStyle is not { } style || area.Width < 1 || area.Height < 1)
        {
            return;
        }

        var text = Text.Replace("\r\n", "\n", StringComparison.Ordinal);
        var size = NodeRenderer.Measure(text, style, NodeSize.Auto);

        // Si el nodo no cabe, se reduce la vista previa para verlo entero.
        const double Margin = 12;
        var scale = Math.Min(1, Math.Min((area.Width - (2 * Margin)) / size.Width, (area.Height - (2 * Margin)) / size.Height));
        scale = Math.Max(scale, 0.05);
        var bounds = new Rect(
            (area.Width - (size.Width * scale)) / 2 / scale,
            (area.Height - (size.Height * scale)) / 2 / scale,
            size.Width,
            size.Height);

        drawingContext.PushClip(new RectangleGeometry(area));
        drawingContext.PushTransform(new ScaleTransform(scale, scale));
        NodeRenderer.Draw(drawingContext, bounds, text, style, NodeSize.Auto, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        drawingContext.Pop();
        drawingContext.Pop();
    }
}
