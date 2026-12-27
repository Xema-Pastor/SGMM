using System.Globalization;
using System.Windows;
using System.Windows.Media;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Views;

/// <summary>
/// Dibujo de un nodo en coordenadas del lienzo. Solo se vuelve a dibujar cuando cambia algo que se ve
/// (texto, posición, tamaño, estilo efectivo, selección…).
/// </summary>
internal sealed class NodeVisual(Guid nodeId) : DrawingVisual
{
    private const double BadgeRadius = 9;
    private const double BadgeGap = 3;
    private const double HaloGap = 4;
    private const double LinkBadgeRadius = 8;
    private const double LinkGlyphSize = 11;

    private RenderKey? _key;

    public Guid NodeId { get; } = nodeId;

    /// <summary>Rectángulo del nodo en coordenadas del lienzo.</summary>
    public Rect Bounds { get; private set; }

    /// <summary>
    /// Rectángulo del indicador de rama plegada (el círculo con el número de nodos ocultos), en
    /// coordenadas del lienzo; <see langword="null"/> si la rama no está plegada.
    /// </summary>
    public Rect? BadgeBounds { get; private set; }

    /// <summary>
    /// Rectángulo del indicador de vínculo (el eslabón de la esquina superior derecha), en coordenadas
    /// del lienzo; <see langword="null"/> si el nodo no tiene vínculo.
    /// </summary>
    public Rect? LinkBadgeBounds { get; private set; }

    /// <summary>Rectángulo de la imagen del nodo, en coordenadas del lienzo; <see langword="null"/> si no tiene.</summary>
    public Rect? ImageBounds { get; private set; }

    /// <summary>Pone el dibujo al día.</summary>
    /// <param name="node">Nodo.</param>
    /// <param name="style">Estilo efectivo del nodo (tipo con sus cambios locales).</param>
    /// <param name="selection">Color de selección, si está seleccionado; <see langword="null"/> si no.</param>
    /// <param name="pixelsPerDip">PPP de la pantalla.</param>
    /// <param name="foldedCount">Número de descendientes ocultos por tener la rama plegada; 0 si no está plegada.</param>
    /// <param name="badgeOnLeft">Si el indicador va a la izquierda del nodo (nodos de la mitad izquierda del mapa).</param>
    /// <param name="media">De dónde salen las imágenes y los iconos.</param>
    /// <param name="hasLink">Si el nodo tiene un vínculo (se dibuja el indicador).</param>
    public void Update(Node node, NodeType style, ColorRgba? selection, double pixelsPerDip, int foldedCount, bool badgeOnLeft, INodeMediaSource? media = null, bool hasLink = false)
    {
        var nodeMedia = NodeMedia.Of(node);
        var size = NodeRenderer.Measure(node.Text, style, node.Size, nodeMedia);
        Bounds = new Rect(node.Position.X, node.Position.Y, size.Width, size.Height);
        BadgeBounds = foldedCount > 0 ? BadgeRect(Bounds, badgeOnLeft) : null;
        ImageBounds = NodeRenderer.ImageBounds(Bounds, node.Text, style, node.Size, nodeMedia);
        LinkBadgeBounds = hasLink ? LinkBadgeRect(Bounds) : null;

        var key = new RenderKey(node.Text, node.Position, size, node.Size, style, selection, pixelsPerDip, foldedCount, badgeOnLeft, nodeMedia, media, media?.Version ?? 0, hasLink);
        if (key == _key)
        {
            return;
        }

        _key = key;
        using var dc = RenderOpen();
        var rect = Bounds;

        if (selection is { } color)
        {
            var (pen, fill) = NodeAppearance.SelectionOf(NodeRenderer.ToColor(color));
            var halo = rect;
            halo.Inflate(HaloGap, HaloGap);
            var radius = Math.Min(style.CornerRadius, Math.Min(rect.Width, rect.Height) / 2) + HaloGap;
            dc.DrawRoundedRectangle(fill, pen, halo, radius, radius);
        }

        NodeRenderer.Draw(dc, rect, node.Text, style, node.Size, pixelsPerDip, nodeMedia, media);

        if (BadgeBounds is Rect badge)
        {
            DrawBadge(dc, badge, foldedCount, pixelsPerDip);
        }

        if (LinkBadgeBounds is Rect linkBadge)
        {
            DrawLinkBadge(dc, linkBadge);
        }
    }

    // Sobre la esquina superior derecha, medio fuera del nodo: no tapa el texto y no cambia su tamaño
    // (las disposiciones automáticas no lo tienen en cuenta).
    internal static Rect LinkBadgeRect(Rect node)
    {
        var center = new Point(node.Right - (LinkBadgeRadius / 2), node.Top + (LinkBadgeRadius / 2));
        return new Rect(center.X - LinkBadgeRadius, center.Y - LinkBadgeRadius, 2 * LinkBadgeRadius, 2 * LinkBadgeRadius);
    }

    internal static void DrawLinkBadge(DrawingContext dc, Rect badge)
    {
        var center = new Point(badge.Left + (badge.Width / 2), badge.Top + (badge.Height / 2));
        dc.DrawEllipse(NodeAppearance.LinkBadgeFill, NodeAppearance.LinkBadgeBorder, center, LinkBadgeRadius, LinkBadgeRadius);
        var scale = LinkGlyphSize / 24;
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, center.X - (LinkGlyphSize / 2), center.Y - (LinkGlyphSize / 2)));
        dc.DrawGeometry(null, NodeAppearance.LinkGlyphPen, NodeAppearance.LinkGlyph);
        dc.Pop();
    }

    internal static Rect BadgeRect(Rect node, bool onLeft)
    {
        var centerX = onLeft ? node.Left - BadgeGap - BadgeRadius : node.Right + BadgeGap + BadgeRadius;
        var centerY = node.Top + (node.Height / 2);
        return new Rect(centerX - BadgeRadius, centerY - BadgeRadius, 2 * BadgeRadius, 2 * BadgeRadius);
    }

    internal static void DrawBadge(DrawingContext dc, Rect badge, int count, double pixelsPerDip)
    {
        var center = new Point(badge.Left + (badge.Width / 2), badge.Top + (badge.Height / 2));
        var label = count > 99 ? "99+" : count.ToString(CultureInfo.CurrentCulture);
        var text = new FormattedText(
            label,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            NodeAppearance.UiTypeface,
            label.Length > 2 ? 8 : 10,
            NodeAppearance.FoldBadgeText,
            pixelsPerDip);
        dc.DrawEllipse(NodeAppearance.FoldBadgeFill, NodeAppearance.FoldBadgeBorder, center, BadgeRadius, BadgeRadius);
        dc.DrawText(text, new Point(center.X - (text.Width / 2), center.Y - (text.Height / 2)));
    }

    private readonly record struct RenderKey(
        string Text,
        Point2D Position,
        Size2D Size,
        NodeSize SizeMode,
        NodeType Style,
        ColorRgba? Selection,
        double PixelsPerDip,
        int FoldedCount,
        bool BadgeOnLeft,
        NodeMedia Media,
        INodeMediaSource? Source,
        int MediaVersion,
        bool HasLink);
}
