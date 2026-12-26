using SGMM.App.Services;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Todos los nodos miden lo mismo: las pruebas del documento no dependen del dibujo.</summary>
internal sealed class MedidorFijo : INodeMeasurer
{
    public Size2D SizeOf(MindMap map, Node node) => new(100, 30);

    public Size2D SizeOfNewNode(MindMap map, string text, string nodeTypeId) => new(100, 30);
}
