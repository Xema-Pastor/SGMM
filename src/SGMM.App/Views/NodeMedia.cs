using System.Windows.Media;
using SGMM.App.Icons;
using SGMM.Core.Model;

namespace SGMM.App.Views;

/// <summary>Imagen e icono de un nodo, para medirlo y dibujarlo.</summary>
/// <param name="Image">Imagen, si tiene.</param>
/// <param name="Icon">Icono, si tiene.</param>
public readonly record struct NodeMedia(NodeImage? Image, IconRef? Icon)
{
    /// <summary>Si no tiene ni imagen ni icono.</summary>
    public bool IsEmpty => Image is null && Icon is null;

    /// <summary>Imagen e icono de un nodo del mapa.</summary>
    /// <param name="node">Nodo.</param>
    public static NodeMedia Of(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return new NodeMedia(node.Image, node.Icon);
    }
}

/// <summary>De dónde saca la vista las imágenes de los nodos y los dibujos de los iconos.</summary>
public interface INodeMediaSource
{
    /// <summary>
    /// Número que cambia cuando cambia lo que devuelven <see cref="GetImage"/> o <see cref="GetIcon"/>
    /// (por ejemplo, al descargar más iconos): los nodos se vuelven a dibujar.
    /// </summary>
    int Version { get; }

    /// <summary>Imagen de un recurso del documento; <see langword="null"/> si no existe o no se puede leer.</summary>
    /// <param name="assetName">Nombre del recurso (relativo a <c>assets/</c>).</param>
    ImageSource? GetImage(string assetName);

    /// <summary>Dibujo de un icono; <see langword="null"/> si no se encuentra.</summary>
    /// <param name="key">Clave del icono.</param>
    IconDefinition? GetIcon(string key);
}
