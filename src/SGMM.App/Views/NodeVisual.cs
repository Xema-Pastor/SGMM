using System.Globalization;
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
    private const double BadgeRadius = 9;
    private const double BadgeGap = 3;

    private RenderKey? _key;

    public Guid NodeId { get; } = nodeId;

    /// <summary>Rectángulo del nodo en coordenadas del lienzo.</summary>
    public Rect Bounds { get; private set; }

    /// <summary>
    /// Rectángulo del indicador de rama plegada (el círculo con el número de nodos ocultos), en
    /// coordenadas del lienzo; <see langword="null"/> si la rama no está plegada.
    /// </summary>
    public Rect? BadgeBounds { get; private set; }

    /// <summary>Pone el dibujo al día.</summary>
    /// <param name="node">Nodo.</param>
    /// <param name="selected">Si está seleccionado.</param>
    /// <param name="pixelsPerDip">PPP de la pantalla.</param>
    /// <param name="foldedCount">Número de descendientes ocultos por tener la rama plegada; 0 si no está plegada.</param>
    /// <param name="badgeOnLeft">Si el indicador va a la izquierda del nodo (nodos de la mitad izquierda del mapa).</param>
    public void Update(Node node, bool selected, double pixelsPerDip, int foldedCount, bool badgeOnLeft)
    {
        var size = NodeAppearance.SizeOf(node);
        Bounds = new Rect(node.Position.X, node.Position.Y, size.Width, size.Height);
        BadgeBounds = foldedCount > 0 ? BadgeRect(Bounds, badgeOnLeft) : null;

        var key = new RenderKey(node.Text, node.Position, size, node.Kind, node.IsRoot, selected, pixelsPerDip, foldedCount, badgeOnLeft);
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

        if (BadgeBounds is Rect badge)
        {
            DrawBadge(dc, badge, foldedCount, pixelsPerDip);
        }
    }

    private static Rect BadgeRect(Rect node, bool onLeft)
    {
        var centerX = onLeft ? node.Left - BadgeGap - BadgeRadius : node.Right + BadgeGap + BadgeRadius;
        var centerY = node.Top + (node.Height / 2);
        return new Rect(centerX - BadgeRadius, centerY - BadgeRadius, 2 * BadgeRadius, 2 * BadgeRadius);
    }

    private static void DrawBadge(DrawingContext dc, Rect badge, int count, double pixelsPerDip)
    {
        var center = new Point(badge.Left + (badge.Width / 2), badge.Top + (badge.Height / 2));
        var label = count > 99 ? "99+" : count.ToString(CultureInfo.CurrentCulture);
        var text = new FormattedText(
            label,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            NodeAppearance.NormalTypeface,
            label.Length > 2 ? 8 : 10,
            NodeAppearance.FoldBadgeText,
            pixelsPerDip);
        dc.DrawEllipse(NodeAppearance.FoldBadgeFill, NodeAppearance.NodeBorder, center, BadgeRadius, BadgeRadius);
        dc.DrawText(text, new Point(center.X - (text.Width / 2), center.Y - (text.Height / 2)));
    }

    private readonly record struct RenderKey(
        string Text, Point2D Position, Size2D Size, NodeKind Kind, bool IsRoot, bool Selected, double PixelsPerDip, int FoldedCount, bool BadgeOnLeft);
}
