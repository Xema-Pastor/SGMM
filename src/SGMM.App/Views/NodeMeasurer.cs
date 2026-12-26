using SGMM.App.Services;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Views;

/// <summary>Mide los nodos con su tipo, igual que <see cref="NodeRenderer"/> al dibujarlos.</summary>
public sealed class NodeMeasurer : INodeMeasurer
{
    /// <inheritdoc />
    public Size2D SizeOf(MindMap map, Node node) => NodeRenderer.SizeOf(map, node);

    /// <inheritdoc />
    public Size2D SizeOfNewNode(MindMap map, string text, string nodeTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        var style = map.Palette.FindNodeType(nodeTypeId) ?? throw new KeyNotFoundException($"La paleta no tiene el tipo de nodo «{nodeTypeId}».");
        return NodeRenderer.Measure(text, style, NodeSize.Auto);
    }

    /// <inheritdoc />
    public Size2D SizeOfNewNode(MindMap map, string text, string nodeTypeId, NodeImage? image, IconRef? icon)
    {
        ArgumentNullException.ThrowIfNull(map);
        var style = map.Palette.FindNodeType(nodeTypeId) ?? throw new KeyNotFoundException($"La paleta no tiene el tipo de nodo «{nodeTypeId}».");
        return NodeRenderer.Measure(text, style, NodeSize.Auto, new NodeMedia(image, icon));
    }
}
