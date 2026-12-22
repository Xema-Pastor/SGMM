namespace SGMM.Core.Geometry;

/// <summary>
/// Punto en el plano del lienzo, en unidades lógicas. Independiente de WPF.
/// </summary>
/// <param name="X">Coordenada horizontal.</param>
/// <param name="Y">Coordenada vertical.</param>
public readonly record struct Point2D(double X, double Y)
{
    /// <summary>Origen de coordenadas (0, 0).</summary>
    public static Point2D Origin => default;

    /// <summary>Devuelve el punto desplazado en (<paramref name="dx"/>, <paramref name="dy"/>).</summary>
    /// <param name="dx">Desplazamiento horizontal.</param>
    /// <param name="dy">Desplazamiento vertical.</param>
    public Point2D Offset(double dx, double dy) => new(X + dx, Y + dy);
}
