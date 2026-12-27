using System.IO;
using System.Windows;
using System.Windows.Media;
using SGMM.App.Icons;
using SGMM.App.Views;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Layout;

namespace SGMM.App.Export;

/// <summary>
/// Dibuja el mapa en una <see cref="MapScene"/> con los mismos dibujantes que el lienzo
/// (<see cref="NodeRenderer"/>, <see cref="ConnectorRenderer"/> y <see cref="GroupRenderer"/>): grupos
/// detrás, después conectores y encima nodos, con los indicadores de rama plegada y de vínculo.
/// </summary>
/// <remarks>
/// Se exporta lo que se ve: los descendientes de las ramas plegadas no aparecen. Con
/// <c>onlyNodes</c> (exportar la selección) se dibujan esos nodos, los conectores entre ellos y los
/// grupos cuyos miembros visibles están todos incluidos.
/// </remarks>
public static class MapSceneBuilder
{
    /// <summary>Margen alrededor del dibujo, en unidades del lienzo.</summary>
    public const double DefaultMargin = 20;

    // El texto se mide y se dibuja en unidades lógicas; el resultado es vectorial.
    private const double PixelsPerDip = 1.0;

    /// <summary>Dibuja el mapa.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="media">Imágenes e iconos; <see langword="null"/> para dibujar huecos en su lugar.</param>
    /// <param name="mapFilePath">Archivo del mapa, para resolver los vínculos relativos.</param>
    /// <param name="onlyNodes">Nodos que se exportan (la selección); <see langword="null"/> para todo el mapa.</param>
    /// <param name="margin">Margen alrededor del dibujo.</param>
    /// <returns>La escena; <see langword="null"/> si no hay nada que dibujar (por ejemplo, una selección vacía).</returns>
    public static MapScene? Build(MindMap map, INodeMediaSource? media, string? mapFilePath, IReadOnlyCollection<Guid>? onlyNodes = null, double margin = DefaultMargin)
    {
        ArgumentNullException.ThrowIfNull(map);
        var hidden = new HashSet<Guid>();
        foreach (var node in map.Nodes.Where(n => n.IsCollapsed))
        {
            hidden.UnionWith(map.GetDescendants(node.Id).Select(n => n.Id));
        }

        var nodes = map.Nodes.Where(n => !hidden.Contains(n.Id) && (onlyNodes is null || onlyNodes.Contains(n.Id))).ToList();
        if (nodes.Count == 0)
        {
            return null;
        }

        var bounds = new Dictionary<Guid, Rect>();
        foreach (var node in nodes)
        {
            var size = NodeRenderer.SizeOf(map, node);
            bounds[node.Id] = new Rect(node.Position.X, node.Position.Y, size.Width, size.Height);
        }

        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            DrawGroups(dc, map, bounds, hidden);
            DrawConnectors(dc, map, bounds);
            DrawNodes(dc, map, nodes, bounds, media);
        }

        var area = drawing.Bounds;
        area.Inflate(Math.Max(0, margin), Math.Max(0, margin));
        if (drawing.CanFreeze)
        {
            drawing.Freeze();
        }

        var links = new List<SceneLink>();
        foreach (var node in nodes)
        {
            if (LinkTargets.EffectiveLink(node) is { } link
                && ExportLinkTarget.Resolve(link, mapFilePath, id => bounds.TryGetValue(id, out var b) ? b : null) is { } target)
            {
                links.Add(new SceneLink(bounds[node.Id], target));
            }
        }

        var background = map.Settings.Background;
        return new MapScene(drawing, area, background.A == 0 ? null : NodeRenderer.ToColor(background), links, map.Title);
    }

    private static void DrawGroups(DrawingContext dc, MindMap map, Dictionary<Guid, Rect> bounds, HashSet<Guid> hidden)
    {
        foreach (var group in map.Groups)
        {
            var visible = group.MemberIds.Where(id => map.ContainsNode(id) && !hidden.Contains(id)).ToList();
            if (visible.Count == 0 || !visible.All(bounds.ContainsKey))
            {
                continue;
            }

            var style = map.Palette.FindGroupType(group.GroupTypeId) ?? map.Palette.GroupTypes[0];
            var outline = GroupOutline.Compute([.. visible.Select(id => ConnectorRenderer.ToRect2D(bounds[id]))], style);
            GroupRenderer.Draw(dc, outline, style, group.Title, PixelsPerDip);
        }
    }

    private static void DrawConnectors(DrawingContext dc, MindMap map, Dictionary<Guid, Rect> bounds)
    {
        foreach (var connector in map.Connectors)
        {
            if (!bounds.TryGetValue(connector.SourceId, out var source) || !bounds.TryGetValue(connector.TargetId, out var target))
            {
                continue;
            }

            var style = map.GetEffectiveStyle(connector);
            var route = ConnectorRouter.Route(style, ConnectorRenderer.ToRect2D(source), ConnectorRenderer.ToRect2D(target), connector.ControlPoints, connector.IsHierarchical);
            ConnectorRenderer.Draw(dc, route, style, connector.Label, PixelsPerDip);
        }
    }

    private static void DrawNodes(DrawingContext dc, MindMap map, List<Node> nodes, Dictionary<Guid, Rect> bounds, INodeMediaSource? media)
    {
        var rootCenterX = map.Root.Position.X + (NodeRenderer.SizeOf(map, map.Root).Width / 2);
        foreach (var node in nodes)
        {
            var rect = bounds[node.Id];
            var style = map.GetEffectiveStyle(node.Id);
            NodeRenderer.Draw(dc, rect, node.Text, style, node.Size, PixelsPerDip, NodeMedia.Of(node), media);

            if (node.IsCollapsed && map.GetDescendants(node.Id).Count is var folded and > 0)
            {
                var onLeft = !node.IsRoot && rect.Left + (rect.Width / 2) < rootCenterX;
                NodeVisual.DrawBadge(dc, NodeVisual.BadgeRect(rect, onLeft), folded, PixelsPerDip);
            }

            if (LinkTargets.EffectiveLink(node) is not null)
            {
                NodeVisual.DrawLinkBadge(dc, NodeVisual.LinkBadgeRect(rect));
            }
        }
    }
}

/// <summary>Imágenes e iconos de un documento para dibujarlo fuera del lienzo.</summary>
/// <param name="assets">Contenido de un recurso del documento; <see langword="null"/> si no existe.</param>
/// <param name="icons">Dibujo de un icono; <see langword="null"/> si no se encuentra.</param>
public sealed class DocumentMediaSource(Func<string, byte[]?> assets, Func<string, IconDefinition?> icons) : INodeMediaSource
{
    private readonly Dictionary<string, ImageSource?> _images = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public int Version => 0;

    /// <inheritdoc />
    public ImageSource? GetImage(string assetName)
    {
        if (_images.TryGetValue(assetName, out var cached))
        {
            return cached;
        }

        ImageSource? image = null;
        if (assets(assetName) is { } content)
        {
            try
            {
                image = ImageDecoder.Decode(content, Path.GetExtension(assetName));
            }
            catch (FormatException)
            {
                // Imagen dañada: se dibuja un hueco, como en el lienzo.
            }
        }

        _images[assetName] = image;
        return image;
    }

    /// <inheritdoc />
    public IconDefinition? GetIcon(string key) => icons(key);
}
