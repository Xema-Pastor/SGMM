using System.Windows;
using System.Windows.Media;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Layout;

namespace SGMM.App.Views;

/// <summary>
/// Vista previa de un tipo de grupo: tres nodos de ejemplo rodeados por el contorno, con el título,
/// igual que en el lienzo. Se vuelve a dibujar cada vez que cambia el tipo o el título.
/// </summary>
public sealed class GroupTypePreview : FrameworkElement
{
    /// <summary>Tipo que se muestra.</summary>
    public static readonly DependencyProperty GroupStyleProperty = DependencyProperty.Register(
        nameof(GroupStyle),
        typeof(GroupType),
        typeof(GroupTypePreview),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Aspecto de los nodos de ejemplo.</summary>
    public static readonly DependencyProperty NodeStyleProperty = DependencyProperty.Register(
        nameof(NodeStyle),
        typeof(NodeType),
        typeof(GroupTypePreview),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Título del grupo.</summary>
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(GroupTypePreview),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Fondo (el del lienzo).</summary>
    public static readonly DependencyProperty CanvasBrushProperty = DependencyProperty.Register(
        nameof(CanvasBrush),
        typeof(Brush),
        typeof(GroupTypePreview),
        new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Tipo que se muestra.</summary>
    public GroupType? GroupStyle
    {
        get => (GroupType?)GetValue(GroupStyleProperty);
        set => SetValue(GroupStyleProperty, value);
    }

    /// <summary>Aspecto de los nodos de ejemplo.</summary>
    public NodeType? NodeStyle
    {
        get => (NodeType?)GetValue(NodeStyleProperty);
        set => SetValue(NodeStyleProperty, value);
    }

    /// <summary>Título del grupo.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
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
        if (GroupStyle is not { } style || NodeStyle is not { } nodeStyle || area.Width < 1 || area.Height < 1)
        {
            return;
        }

        // Tres nodos escalonados: así se ve la diferencia entre la envolvente ajustada y las demás formas.
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        string[] texts = ["Idea A", "Idea B", "Idea C"];
        var sizes = texts.Select(t => NodeRenderer.Measure(t, nodeStyle, NodeSize.Auto)).ToArray();
        Rect[] nodes =
        [
            new(0, 0, sizes[0].Width, sizes[0].Height),
            new(sizes[0].Width + 40, 30, sizes[1].Width, sizes[1].Height),
            new(30, sizes[0].Height + 40, sizes[2].Width, sizes[2].Height),
        ];

        var outline = GroupOutline.Compute(nodes.Select(ConnectorRenderer.ToRect2D), style);
        var content = new Rect(outline.Bounds.Left, outline.Bounds.Top, outline.Bounds.Size.Width, outline.Bounds.Size.Height);

        // Hueco para el título encima del contorno.
        const double TitleRoom = 26;
        content = new Rect(content.Left, content.Top - TitleRoom, content.Width, content.Height + TitleRoom);

        const double Margin = 12;
        var scale = Math.Min(1.4, Math.Min((area.Width - (2 * Margin)) / content.Width, (area.Height - (2 * Margin)) / content.Height));
        scale = Math.Max(scale, 0.05);
        var offset = new Vector(
            ((area.Width / scale) - content.Width) / 2 - content.Left,
            ((area.Height / scale) - content.Height) / 2 - content.Top);

        drawingContext.PushClip(new RectangleGeometry(area));
        drawingContext.PushTransform(new ScaleTransform(scale, scale));
        drawingContext.PushTransform(new TranslateTransform(offset.X, offset.Y));
        GroupRenderer.Draw(drawingContext, outline, style, Title.Trim(), pixelsPerDip);
        for (var i = 0; i < nodes.Length; i++)
        {
            NodeRenderer.Draw(drawingContext, nodes[i], texts[i], nodeStyle, NodeSize.Auto, pixelsPerDip);
        }

        drawingContext.Pop();
        drawingContext.Pop();
        drawingContext.Pop();
    }
}
