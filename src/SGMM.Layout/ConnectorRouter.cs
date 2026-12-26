using SGMM.Core.Geometry;
using SGMM.Core.Styles;
using static SGMM.Layout.PlaneMath;

namespace SGMM.Layout;

/// <summary>
/// Calcula el trazado de un conector entre dos nodos según su tipo (<see cref="ConnectorType"/>) y sus
/// puntos de control, y traduce el arrastre de un punto de control en los puntos que se guardan.
/// </summary>
/// <remarks>
/// <para>Significado de los puntos de control según el recorrido:</para>
/// <list type="bullet">
///   <item><b>Recto</b>: puntos de paso; sin ninguno, la línea va recta de borde a borde.</item>
///   <item>
///     <b>Curvo</b>: los dos puntos de control de la curva de Bézier (con uno solo, la curva pasa cerca de
///     él); sin ninguno, la curva sale y llega en horizontal (o en vertical) por los lados enfrentados.
///   </item>
///   <item>
///     <b>En ángulo</b> y <b>organigrama</b>: el primer punto fija la posición del tramo central (su X si
///     el conector va de lado a lado, su Y si va de arriba abajo); sin ninguno, el tramo va a mitad de camino.
///   </item>
/// </list>
/// <para>
/// Las ramas (conectores jerárquicos) salen siempre por los lados del nodo, como en un mapa mental,
/// salvo con el recorrido de organigrama, que va de arriba abajo. Las conexiones libres eligen la
/// dirección en la que los nodos están más separados.
/// </para>
/// </remarks>
public static class ConnectorRouter
{
    /// <summary>Tamaño máximo de una terminación.</summary>
    public const double MaxCapSize = 100;

    /// <summary>Radio de esquina máximo.</summary>
    public const double MaxCornerRadius = 200;

    /// <summary>Calcula el trazado de un conector.</summary>
    /// <param name="style">Estilo efectivo del conector.</param>
    /// <param name="source">Rectángulo del nodo de origen.</param>
    /// <param name="target">Rectángulo del nodo de destino.</param>
    /// <param name="controlPoints">Puntos de control del conector.</param>
    /// <param name="isHierarchical">Si es una rama (padre-hijo).</param>
    public static ConnectorRoute Route(ConnectorType style, Rect2D source, Rect2D target, IReadOnlyList<Point2D> controlPoints, bool isHierarchical)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(controlPoints);
        var path = BuildPath(style, source, target, controlPoints, isHierarchical);
        var pieces = Pieces(path.Start, path.Segments);
        var start = path.Start;
        var end = pieces[^1].Segment.End;

        var startInset = CapInset(style.StartCap, style.StartCapSize);
        var endInset = CapInset(style.EndCap, style.EndCapSize);
        var startDirection = OutwardAtStart(pieces[0]);
        var endDirection = OutwardAtEnd(pieces[^1]);
        if (startInset > 0)
        {
            pieces[0] = TrimStart(pieces[0], startInset);
            startDirection = Normalize(Subtract(start, pieces[0].From));
        }

        if (endInset > 0)
        {
            pieces[^1] = TrimEnd(pieces[^1], endInset);
            endDirection = Normalize(Subtract(end, pieces[^1].Segment.End));
        }

        return new ConnectorRoute(
            start,
            end,
            pieces[0].From,
            [.. pieces.Select(p => p.Segment)],
            startDirection,
            endDirection,
            path.Handles,
            path.Segments);
    }

    /// <summary>
    /// Puntos de control que resultan de arrastrar uno de los <see cref="ConnectorRoute.Handles"/> del
    /// trazado a otra posición.
    /// </summary>
    /// <param name="style">Estilo efectivo del conector.</param>
    /// <param name="source">Rectángulo del nodo de origen.</param>
    /// <param name="target">Rectángulo del nodo de destino.</param>
    /// <param name="controlPoints">Puntos de control actuales.</param>
    /// <param name="isHierarchical">Si es una rama (padre-hijo).</param>
    /// <param name="handleIndex">Índice del punto arrastrado en <see cref="ConnectorRoute.Handles"/>.</param>
    /// <param name="position">Posición nueva del punto.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si el índice no es el de un punto del trazado.</exception>
    public static IReadOnlyList<Point2D> MoveHandle(
        ConnectorType style,
        Rect2D source,
        Rect2D target,
        IReadOnlyList<Point2D> controlPoints,
        bool isHierarchical,
        int handleIndex,
        Point2D position)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(controlPoints);
        var handles = BuildPath(style, source, target, controlPoints, isHierarchical).Handles;
        ArgumentOutOfRangeException.ThrowIfNegative(handleIndex);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(handleIndex, handles.Count);
        var points = handles.ToArray();
        points[handleIndex] = position;
        return points;
    }

    /// <summary>
    /// Distancia que se acorta la línea en un extremo para que no asome por debajo de su terminación:
    /// el tamaño de las terminaciones rellenas (flecha cerrada, círculo, rombo y cuadrado) y 0 en las demás.
    /// </summary>
    /// <param name="cap">Terminación.</param>
    /// <param name="size">Tamaño de la terminación.</param>
    public static double CapInset(LineCap cap, double size) =>
        cap is LineCap.ClosedArrow or LineCap.Circle or LineCap.Diamond or LineCap.Square ? ClampCapSize(size) : 0;

    /// <summary>Acota el tamaño de una terminación a [0, <see cref="MaxCapSize"/>].</summary>
    /// <param name="size">Tamaño.</param>
    public static double ClampCapSize(double size) => double.IsFinite(size) ? Math.Clamp(size, 0, MaxCapSize) : 0;

    // ───────────────────────────── Recorridos ─────────────────────────────

    private static RawPath BuildPath(ConnectorType style, Rect2D source, Rect2D target, IReadOnlyList<Point2D> controlPoints, bool isHierarchical)
    {
        var points = controlPoints.Where(p => double.IsFinite(p.X) && double.IsFinite(p.Y)).ToList();
        return style.Routing switch
        {
            ConnectorRouting.Straight => Straight(source, target, points),
            ConnectorRouting.Orthogonal => Elbow(source, target, points, IsHorizontal(style.Routing, source, target, isHierarchical), style.CornerRadius),
            ConnectorRouting.OrgChart => Elbow(source, target, points, horizontal: false, style.CornerRadius),
            _ => Curved(source, target, points, IsHorizontal(style.Routing, source, target, isHierarchical)),
        };
    }

    /// <summary>Indica si el conector va de lado a lado (en horizontal) o de arriba abajo.</summary>
    private static bool IsHorizontal(ConnectorRouting routing, Rect2D source, Rect2D target, bool isHierarchical)
    {
        if (routing == ConnectorRouting.OrgChart)
        {
            return false;
        }

        if (isHierarchical)
        {
            return true;
        }

        var dx = Math.Abs(target.Center.X - source.Center.X);
        var dy = Math.Abs(target.Center.Y - source.Center.Y);
        return dx >= dy;
    }

    /// <summary>Puntos de salida y de llegada por los lados enfrentados de los dos nodos.</summary>
    private static (Point2D Start, Point2D End) FacingSides(Rect2D source, Rect2D target, bool horizontal)
    {
        if (horizontal)
        {
            var toRight = target.Center.X >= source.Center.X;
            return (
                new Point2D(toRight ? source.Right : source.Left, source.Center.Y),
                new Point2D(toRight ? target.Left : target.Right, target.Center.Y));
        }

        var down = target.Center.Y >= source.Center.Y;
        return (
            new Point2D(source.Center.X, down ? source.Bottom : source.Top),
            new Point2D(target.Center.X, down ? target.Top : target.Bottom));
    }

    private static RawPath Straight(Rect2D source, Rect2D target, List<Point2D> points)
    {
        if (points.Count == 0)
        {
            var a = BorderPoint(source, target.Center);
            var b = BorderPoint(target, source.Center);
            return new RawPath(a, [ConnectorSegment.Line(b)], [Midpoint(a, b)]);
        }

        var start = BorderPoint(source, points[0]);
        var end = BorderPoint(target, points[^1]);
        return new RawPath(start, [.. points.Select(ConnectorSegment.Line), ConnectorSegment.Line(end)], points);
    }

    private static RawPath Curved(Rect2D source, Rect2D target, List<Point2D> points, bool horizontal)
    {
        switch (points.Count)
        {
            case 0:
            {
                var (a, b) = FacingSides(source, target, horizontal);
                Point2D c1, c2;
                if (horizontal)
                {
                    var midX = (a.X + b.X) / 2;
                    (c1, c2) = (new Point2D(midX, a.Y), new Point2D(midX, b.Y));
                }
                else
                {
                    var midY = (a.Y + b.Y) / 2;
                    (c1, c2) = (new Point2D(a.X, midY), new Point2D(b.X, midY));
                }

                return new RawPath(a, [ConnectorSegment.Curve(c1, c2, b)], [c1, c2]);
            }

            case 1:
            {
                // Curva cuadrática con el punto como control, expresada como cúbica.
                var q = points[0];
                var a = BorderPoint(source, q);
                var b = BorderPoint(target, q);
                var c1 = Lerp(a, q, 2.0 / 3);
                var c2 = Lerp(b, q, 2.0 / 3);
                return new RawPath(a, [ConnectorSegment.Curve(c1, c2, b)], [q]);
            }

            default:
            {
                var (c1, c2) = (points[0], points[1]);
                var a = BorderPoint(source, c1);
                var b = BorderPoint(target, c2);
                return new RawPath(a, [ConnectorSegment.Curve(c1, c2, b)], [c1, c2]);
            }
        }
    }

    private static RawPath Elbow(Rect2D source, Rect2D target, List<Point2D> points, bool horizontal, double cornerRadius)
    {
        var (a, b) = FacingSides(source, target, horizontal);
        Point2D[] corners;
        Point2D handle;
        if (horizontal)
        {
            var midX = points.Count > 0 ? points[0].X : (a.X + b.X) / 2;
            corners = [a, new Point2D(midX, a.Y), new Point2D(midX, b.Y), b];
            handle = new Point2D(midX, (a.Y + b.Y) / 2);
        }
        else
        {
            var midY = points.Count > 0 ? points[0].Y : (a.Y + b.Y) / 2;
            corners = [a, new Point2D(a.X, midY), new Point2D(b.X, midY), b];
            handle = new Point2D((a.X + b.X) / 2, midY);
        }

        var radius = double.IsFinite(cornerRadius) ? Math.Clamp(cornerRadius, 0, MaxCornerRadius) : 0;
        return new RawPath(a, RoundCorners(Simplify(corners), radius), [handle]);
    }

    /// <summary>Quita los puntos repetidos y los intermedios que están alineados con sus vecinos.</summary>
    private static List<Point2D> Simplify(Point2D[] points)
    {
        var result = new List<Point2D> { points[0] };
        for (var i = 1; i < points.Length; i++)
        {
            if (Distance(points[i], result[^1]) > 1e-9)
            {
                result.Add(points[i]);
            }
        }

        for (var i = result.Count - 2; i >= 1; i--)
        {
            var before = Subtract(result[i], result[i - 1]);
            var after = Subtract(result[i + 1], result[i]);
            var cross = (before.X * after.Y) - (before.Y * after.X);
            var dot = (before.X * after.X) + (before.Y * after.Y);
            if (Math.Abs(cross) < 1e-9 && dot > 0)
            {
                result.RemoveAt(i);
            }
        }

        if (result.Count == 1)
        {
            result.Add(result[0]);
        }

        return result;
    }

    /// <summary>Tramos rectos con las esquinas redondeadas (un arco aproximado con una curva).</summary>
    private static List<ConnectorSegment> RoundCorners(List<Point2D> points, double radius)
    {
        var segments = new List<ConnectorSegment>();
        for (var i = 1; i < points.Count - 1; i++)
        {
            var corner = points[i];
            var r = Math.Min(radius, Math.Min(Distance(points[i - 1], corner), Distance(corner, points[i + 1])) / 2);
            if (r <= 1e-9)
            {
                segments.Add(ConnectorSegment.Line(corner));
                continue;
            }

            var entry = Add(corner, Scale(Normalize(Subtract(points[i - 1], corner)), r));
            var exit = Add(corner, Scale(Normalize(Subtract(points[i + 1], corner)), r));
            segments.Add(ConnectorSegment.Line(entry));
            segments.Add(ConnectorSegment.Curve(Lerp(entry, corner, 2.0 / 3), Lerp(exit, corner, 2.0 / 3), exit));
        }

        segments.Add(ConnectorSegment.Line(points[^1]));
        return segments;
    }

    // ───────────────────────────── Extremos ─────────────────────────────

    private static List<Piece> Pieces(Point2D start, IReadOnlyList<ConnectorSegment> segments)
    {
        var pieces = new List<Piece>(segments.Count);
        var from = start;
        foreach (var segment in segments)
        {
            pieces.Add(new Piece(from, segment));
            from = segment.End;
        }

        return pieces;
    }

    /// <summary>Dirección hacia fuera de la línea en su inicio (de la línea hacia el extremo).</summary>
    private static Point2D OutwardAtStart(Piece piece)
    {
        var next = piece.Segment.IsCurve ? FirstDistinct(piece.From, piece.Segment.Control1, piece.Segment.Control2, piece.Segment.End) : piece.Segment.End;
        return Normalize(Subtract(piece.From, next));
    }

    /// <summary>Dirección hacia fuera de la línea en su final.</summary>
    private static Point2D OutwardAtEnd(Piece piece)
    {
        var s = piece.Segment;
        var previous = s.IsCurve ? FirstDistinct(s.End, s.Control2, s.Control1, piece.From) : piece.From;
        return Normalize(Subtract(s.End, previous));
    }

    private static Point2D FirstDistinct(Point2D from, params Point2D[] candidates) =>
        candidates.FirstOrDefault(p => Distance(p, from) > 1e-9, candidates[^1]);

    /// <summary>Acorta el principio del tramo en la distancia indicada (en línea recta desde su inicio).</summary>
    private static Piece TrimStart(Piece piece, double inset)
    {
        var s = piece.Segment;
        var chord = Distance(piece.From, s.End);
        var distance = Math.Min(inset, chord * 0.45);
        if (distance <= 0)
        {
            return piece;
        }

        if (!s.IsCurve)
        {
            return piece with { From = Lerp(piece.From, s.End, distance / chord) };
        }

        var t = Solve(t => Distance(piece.From, Bezier(piece.From, s.Control1, s.Control2, s.End, t)) - distance);
        var (_, right) = SplitBezier(piece.From, s.Control1, s.Control2, s.End, t);
        return new Piece(right.P0, ConnectorSegment.Curve(right.C1, right.C2, right.P3));
    }

    /// <summary>Acorta el final del tramo en la distancia indicada (en línea recta desde su final).</summary>
    private static Piece TrimEnd(Piece piece, double inset)
    {
        var s = piece.Segment;
        var chord = Distance(piece.From, s.End);
        var distance = Math.Min(inset, chord * 0.45);
        if (distance <= 0)
        {
            return piece;
        }

        if (!s.IsCurve)
        {
            return piece with { Segment = ConnectorSegment.Line(Lerp(s.End, piece.From, distance / chord)) };
        }

        var t = Solve(t => distance - Distance(s.End, Bezier(piece.From, s.Control1, s.Control2, s.End, t)));
        var (left, _) = SplitBezier(piece.From, s.Control1, s.Control2, s.End, t);
        return piece with { Segment = ConnectorSegment.Curve(left.C1, left.C2, left.P3) };
    }

    /// <summary>
    /// Raíz de una función creciente en [0, 1] por bisección: negativa en 0 y positiva en 1.
    /// </summary>
    private static double Solve(Func<double, double> f)
    {
        double low = 0, high = 1;
        for (var i = 0; i < 40; i++)
        {
            var middle = (low + high) / 2;
            if (f(middle) < 0)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return (low + high) / 2;
    }

    private sealed record RawPath(Point2D Start, IReadOnlyList<ConnectorSegment> Segments, IReadOnlyList<Point2D> Handles);

    private readonly record struct Piece(Point2D From, ConnectorSegment Segment);
}
