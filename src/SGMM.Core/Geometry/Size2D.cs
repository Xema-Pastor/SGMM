namespace SGMM.Core.Geometry;

/// <summary>
/// Tamaño en unidades lógicas. Ancho y alto no pueden ser negativos ni NaN.
/// </summary>
public readonly record struct Size2D
{
    /// <summary>Crea un tamaño.</summary>
    /// <param name="width">Ancho (≥ 0).</param>
    /// <param name="height">Alto (≥ 0).</param>
    /// <exception cref="ArgumentOutOfRangeException">Si alguna dimensión es negativa o no es un número.</exception>
    public Size2D(double width, double height)
    {
        if (!(width >= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "El ancho no puede ser negativo.");
        }

        if (!(height >= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "El alto no puede ser negativo.");
        }

        Width = width;
        Height = height;
    }

    /// <summary>Tamaño nulo (0 × 0).</summary>
    public static Size2D Empty => default;

    /// <summary>Ancho.</summary>
    public double Width { get; }

    /// <summary>Alto.</summary>
    public double Height { get; }
}
