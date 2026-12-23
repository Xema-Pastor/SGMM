using System.Windows;
using System.Windows.Media;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Views;

/// <summary>
/// Dibujo de un nodo en coordenadas del lienzo. Solo se vuelve a dibujar cuando cambia algo que se ve.
/// </summary>
internal sealed class NodeVisual(Guid nodeId) : DrawingVisual
{
    private RenderKey? _key;

    public Guid NodeId { get; } = nodeId;

    /// <summary>Rectángulo del nodo en coordenadas del lienzo.</summary>
    public Rect Bounds { get; private set; }

    public void Update(Node node, bool selected, double pixelsPerDip)
    {
        var size = NodeAppearance.SizeOf(node);
        Bounds = new Rect(node.Position.X, node.Position.Y, size.Width, size.Height);

        var key = new RenderKey(node.Text, node.Position, size, node.Kind, node.IsRoot, selected, pixelsPerDip);
        if (key == _key)
        {
            return;
        }

        _key = key;
        using var dc = RenderOpen();
        var rect = Bounds;
        var radius = NodeAppearance.CornerRadiusOf(node);
        var plainText = node.Kind == NodeKind.PlainText && !node.IsRoot;

        if (selected)
        {
            var halo = rect;
            halo.Inflate(4, 4);
            dc.DrawRoundedRectangle(plainText ? NodeAppearance.PlainTextSelectionFill : null, NodeAppearance.SelectionPen, halo, radius + 4, radius + 4);
        }

        if (node.IsRoot)
        {
            dc.DrawRoundedRectangle(NodeAppearance.RootFill, null, rect, radius, radius);
        }
        else if (!plainText)
        {
            dc.DrawRoundedRectangle(NodeAppearance.NodeFill, NodeAppearance.NodeBorder, rect, radius, radius);
        }

        var padding = NodeAppearance.PaddingOf(node);
        var textWidth = Math.Max(1, rect.Width - padding.Left - padding.Right);
        var text = NodeAppearance.CreateText(node, node.IsRoot ? NodeAppearance.RootText : NodeAppearance.NodeText, pixelsPerDip, textWidth);
        var origin = new Point(rect.Left + padding.Left, rect.Top + ((rect.Height - text.Height) / 2));

        // Con tamaño fijo el texto puede no caber: se recorta al nodo.
        dc.PushClip(new RectangleGeometry(rect));
        dc.DrawText(text, origin);
        dc.Pop();
    }

    private readonly record struct RenderKey(
        string Text, Point2D Position, Size2D Size, NodeKind Kind, bool IsRoot, bool Selected, double PixelsPerDip);
}
