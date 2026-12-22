using SGMM.Core.Geometry;

namespace SGMM.Core.Model;

/// <summary>Modo de dimensionado de un nodo.</summary>
public enum NodeSizeMode
{
    /// <summary>El tamaño se calcula a partir del contenido (texto, icono, imagen).</summary>
    Auto = 0,

    /// <summary>El tamaño lo fija el usuario.</summary>
    Fixed = 1,
}

/// <summary>
/// Tamaño de un nodo: automático o fijo.
/// </summary>
public readonly record struct NodeSize
{
    private NodeSize(NodeSizeMode mode, Size2D fixedSize)
    {
        Mode = mode;
        FixedSize = fixedSize;
    }

    /// <summary>Tamaño automático.</summary>
    public static NodeSize Auto => default;

    /// <summary>Modo de dimensionado.</summary>
    public NodeSizeMode Mode { get; }

    /// <summary>Tamaño fijado. Solo tiene sentido si <see cref="Mode"/> es <see cref="NodeSizeMode.Fixed"/>.</summary>
    public Size2D FixedSize { get; }

    /// <summary>Indica si el tamaño es automático.</summary>
    public bool IsAuto => Mode == NodeSizeMode.Auto;

    /// <summary>Crea un tamaño fijo.</summary>
    /// <param name="size">Tamaño; ancho y alto deben ser mayores que cero.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si alguna dimensión es cero.</exception>
    public static NodeSize Fixed(Size2D size)
    {
        if (size.Width <= 0 || size.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "Un tamaño fijo debe tener ancho y alto mayores que cero.");
        }

        return new NodeSize(NodeSizeMode.Fixed, size);
    }
}
