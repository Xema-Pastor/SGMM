using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Services;

/// <summary>
/// Mide los nodos tal como se dibujan (con el tipo de cada uno), para que los ViewModels puedan
/// colocar nodos nuevos sin depender del dibujo de WPF.
/// </summary>
public interface INodeMeasurer
{
    /// <summary>Tamaño con el que se dibuja un nodo del mapa.</summary>
    /// <param name="map">Mapa al que pertenece (su paleta da el tipo del nodo).</param>
    /// <param name="node">Nodo.</param>
    Size2D SizeOf(MindMap map, Node node);

    /// <summary>Tamaño que tendría un nodo nuevo con este texto y este tipo de la paleta.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="text">Texto.</param>
    /// <param name="nodeTypeId">Tipo del nodo.</param>
    Size2D SizeOfNewNode(MindMap map, string text, string nodeTypeId);

    /// <summary>Tamaño que tendría un nodo nuevo con este texto, este tipo, esta imagen y este icono.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="text">Texto.</param>
    /// <param name="nodeTypeId">Tipo del nodo.</param>
    /// <param name="image">Imagen, si tiene.</param>
    /// <param name="icon">Icono, si tiene.</param>
    Size2D SizeOfNewNode(MindMap map, string text, string nodeTypeId, NodeImage? image, IconRef? icon) =>
        SizeOfNewNode(map, text, nodeTypeId);
}
