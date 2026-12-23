using SGMM.App.Services;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Views;

/// <summary>Mide los nodos con el estilo fijo de <see cref="NodeAppearance"/>.</summary>
public sealed class NodeMeasurer : INodeMeasurer
{
    /// <inheritdoc />
    public Size2D SizeOf(Node node) => NodeAppearance.SizeOf(node);

    /// <inheritdoc />
    public Size2D SizeOfStandardNode(string text) => NodeAppearance.Measure(text, NodeKind.Standard, isRoot: false);
}
