using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Services;

/// <summary>
/// Mide los nodos tal como se dibujan, para que los ViewModels puedan colocar nodos nuevos sin
/// depender del dibujo de WPF.
/// </summary>
public interface INodeMeasurer
{
    /// <summary>Tamaño con el que se dibuja un nodo del mapa.</summary>
    /// <param name="node">Nodo.</param>
    Size2D SizeOf(Node node);

    /// <summary>Tamaño que tendría un nodo normal (no central) con este texto.</summary>
    /// <param name="text">Texto.</param>
    Size2D SizeOfStandardNode(string text);
}
