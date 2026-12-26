using System.Windows;
using System.Windows.Media;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Layout;

namespace SGMM.App.Views;

/// <summary>
/// Vista previa de un tipo de conector: dos nodos de ejemplo unidos con él, con su etiqueta, igual que
/// en el lienzo. Se vuelve a dibujar cada vez que cambia el tipo o la etiqueta.
/// </summary>
public sealed class ConnectorTypePreview : FrameworkElement
{
    /// <summary>Tipo que se muestra.</summary>
    public static readonly DependencyProperty ConnectorStyleProperty = DependencyProperty.Register(
        nameof(ConnectorStyle),
        typeof(ConnectorType),
        typeof(ConnectorTypePreview),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Aspecto de los dos nodos de ejemplo.</summary>
    public static readonly DependencyProperty NodeStyleProperty = DependencyProperty.Register(
        nameof(NodeStyle),
        typeof(NodeType),
        typeof(ConnectorTypePreview),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Etiqueta del conector.</summary>
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(ConnectorTypePreview),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Fondo (el del lienzo).</summary>
    public static readonly DependencyProperty CanvasBrushProperty = DependencyProperty.Register(
        nameof(CanvasBrush),
        typeof(Brush),
        typeof(ConnectorTypePreview),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Tipo que se muestra.</summary>
    public ConnectorType? ConnectorStyle
    {
        get => (ConnectorType?)GetValue(ConnectorStyleProperty);
        set => SetValue(ConnectorStyleProperty, value);
    }

    /// <summary>Aspecto de los dos nodos de ejemplo.</summary>
    public NodeType? NodeStyle
    {
        get => (NodeType?)GetValue(NodeStyleProperty);
        set => SetValue(NodeStyleProperty, value);
    }

    /// <summary>Etiqueta del conector.</summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Fondo.</summary>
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
        if (ConnectorStyle is not { } style || NodeStyle is not { } nodeStyle || area.Width < 1 || area.Height < 1)
        {
            return;
        }

        // Dos nodos en diagonal: así se ven las curvas, los ángulos y el organigrama.
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var size = NodeRenderer.Measure("Origen", nodeStyle, NodeSize.Auto);
        var sizeTarget = NodeRenderer.Measure("Destino", nodeStyle, NodeSize.Auto);
        var source = new Rect(0, 0, size.Width, size.Height);
        var target = new Rect(source.Right + 150, source.Bottom + 60, sizeTarget.Width, sizeTarget.Height);
        var content = Rect.Union(source, target);

        const double Margin = 16;
        var scale = Math.Min(1.4, Math.Min((area.Width - (2 * Margin)) / content.Width, (area.Height - (2 * Margin)) / content.Height));
        scale = Math.Max(scale, 0.05);
        var offset = new Vector(
            ((area.Width / scale) - content.Width) / 2,
            ((area.Height / scale) - content.Height) / 2);
        source.Offset(offset);
        target.Offset(offset);

        drawingContext.PushClip(new RectangleGeometry(area));
        drawingContext.PushTransform(new ScaleTransform(scale, scale));
        var route = ConnectorRouter.Route(style, ConnectorRenderer.ToRect2D(source), ConnectorRenderer.ToRect2D(target), [], isHierarchical: false);
        ConnectorRenderer.Draw(drawingContext, route, style, Label.Replace("\r\n", "\n", StringComparison.Ordinal), pixelsPerDip);
        NodeRenderer.Draw(drawingContext, source, "Origen", nodeStyle, NodeSize.Auto, pixelsPerDip);
        NodeRenderer.Draw(drawingContext, target, "Destino", nodeStyle, NodeSize.Auto, pixelsPerDip);
        drawingContext.Pop();
        drawingContext.Pop();
    }
}
