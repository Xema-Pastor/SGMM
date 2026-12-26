using SGMM.Core.Geometry;

namespace SGMM.Layout;

/// <summary>Tramo del trazado de un conector: una recta o una curva de Bézier cúbica.</summary>
/// <param name="IsCurve">Si es una curva de Bézier cúbica; si no, una recta.</param>
/// <param name="Control1">Primer punto de control (solo en las curvas).</param>
/// <param name="Control2">Segundo punto de control (solo en las curvas).</param>
/// <param name="End">Punto final del tramo; el inicial es el final del tramo anterior.</param>
public readonly record struct ConnectorSegment(bool IsCurve, Point2D Control1, Point2D Control2, Point2D End)
{
    /// <summary>Recta hasta <paramref name="end"/>.</summary>
    /// <param name="end">Punto final.</param>
    public static ConnectorSegment Line(Point2D end) => new(false, end, end, end);

    /// <summary>Curva de Bézier cúbica hasta <paramref name="end"/>.</summary>
    /// <param name="control1">Primer punto de control.</param>
    /// <param name="control2">Segundo punto de control.</param>
    /// <param name="end">Punto final.</param>
    public static ConnectorSegment Curve(Point2D control1, Point2D control2, Point2D end) => new(true, control1, control2, end);
}

/// <summary>
/// Trazado calculado de un conector, en coordenadas del lienzo: lo que se dibuja, dónde van las
/// terminaciones y la etiqueta, y los puntos de control que se pueden arrastrar.
/// </summary>
public sealed class ConnectorRoute
{
    private const int CurveSteps = 16;

    private readonly Point2D[] _polyline;

    internal ConnectorRoute(
        Point2D start,
        Point2D end,
        Point2D strokeStart,
        IReadOnlyList<ConnectorSegment> segments,
        Point2D startDirection,
        Point2D endDirection,
        IReadOnlyList<Point2D> handles,
        IReadOnlyList<ConnectorSegment> fullSegments)
    {
        Start = start;
        End = end;
        StrokeStart = strokeStart;
        Segments = segments;
        StartDirection = startDirection;
        EndDirection = endDirection;
        Handles = handles;
        _polyline = Flatten(start, fullSegments);
        LabelPosition = PointAtHalfLength(_polyline);
    }

    /// <summary>Extremo en el borde del nodo de origen (donde va la terminación de inicio).</summary>
    public Point2D Start { get; }

    /// <summary>Extremo en el borde del nodo de destino (donde va la terminación de fin).</summary>
    public Point2D End { get; }

    /// <summary>
    /// Punto donde empieza la línea que se dibuja. Puede estar algo separado de <see cref="Start"/>
    /// para que la línea no asome por debajo de una terminación rellena.
    /// </summary>
    public Point2D StrokeStart { get; }

    /// <summary>Tramos de la línea que se dibuja, desde <see cref="StrokeStart"/>.</summary>
    public IReadOnlyList<ConnectorSegment> Segments { get; }

    /// <summary>Dirección (vector unitario) hacia la que apunta la terminación de inicio, hacia fuera de la línea.</summary>
    public Point2D StartDirection { get; }

    /// <summary>Dirección (vector unitario) hacia la que apunta la terminación de fin, hacia fuera de la línea.</summary>
    public Point2D EndDirection { get; }

    /// <summary>
    /// Puntos de control que se pueden arrastrar para ajustar el recorrido. Su significado depende del
    /// recorrido; véase <see cref="ConnectorRouter.MoveHandle"/>.
    /// </summary>
    public IReadOnlyList<Point2D> Handles { get; }

    /// <summary>Punto medio del recorrido (a la mitad de su longitud), donde se coloca la etiqueta.</summary>
    public Point2D LabelPosition { get; }

    /// <summary>El recorrido completo, de <see cref="Start"/> a <see cref="End"/>, como una línea quebrada.</summary>
    public IReadOnlyList<Point2D> Polyline => _polyline;

    /// <summary>Distancia mínima del punto al recorrido (para saber si se ha hecho clic en él).</summary>
    /// <param name="point">Punto.</param>
    public double DistanceTo(Point2D point)
    {
        var best = PlaneMath.Distance(point, _polyline[0]);
        for (var i = 1; i < _polyline.Length; i++)
        {
            best = Math.Min(best, PlaneMath.DistanceToSegment(point, _polyline[i - 1], _polyline[i]));
        }

        return best;
    }

    private static Point2D[] Flatten(Point2D start, IReadOnlyList<ConnectorSegment> segments)
    {
        var points = new List<Point2D> { start };
        var current = start;
        foreach (var segment in segments)
        {
            if (segment.IsCurve)
            {
                for (var i = 1; i <= CurveSteps; i++)
                {
                    points.Add(PlaneMath.Bezier(current, segment.Control1, segment.Control2, segment.End, (double)i / CurveSteps));
                }
            }
            else
            {
                points.Add(segment.End);
            }

            current = segment.End;
        }

        return [.. points];
    }

    private static Point2D PointAtHalfLength(Point2D[] points)
    {
        var total = 0.0;
        for (var i = 1; i < points.Length; i++)
        {
            total += PlaneMath.Distance(points[i - 1], points[i]);
        }

        var remaining = total / 2;
        for (var i = 1; i < points.Length; i++)
        {
            var length = PlaneMath.Distance(points[i - 1], points[i]);
            if (length >= remaining && length > 0)
            {
                return PlaneMath.Lerp(points[i - 1], points[i], remaining / length);
            }

            remaining -= length;
        }

        return points[^1];
    }
}
