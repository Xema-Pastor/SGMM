namespace SGMM.Core.Geometry;

/// <summary>
/// Rectángulo alineado con los ejes, definido por su esquina superior izquierda y su tamaño.
/// </summary>
/// <param name="Location">Esquina superior izquierda.</param>
/// <param name="Size">Tamaño.</param>
public readonly record struct Rect2D(Point2D Location, Size2D Size)
{
    /// <summary>Coordenada X del borde izquierdo.</summary>
    public double Left => Location.X;

    /// <summary>Coordenada Y del borde superior.</summary>
    public double Top => Location.Y;

    /// <summary>Coordenada X del borde derecho.</summary>
    public double Right => Location.X + Size.Width;

    /// <summary>Coordenada Y del borde inferior.</summary>
    public double Bottom => Location.Y + Size.Height;

    /// <summary>Centro del rectángulo.</summary>
    public Point2D Center => new(Location.X + (Size.Width / 2), Location.Y + (Size.Height / 2));

    /// <summary>Indica si el punto está dentro del rectángulo (bordes incluidos).</summary>
    /// <param name="point">Punto que se comprueba.</param>
    public bool Contains(Point2D point) =>
        point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;
}
