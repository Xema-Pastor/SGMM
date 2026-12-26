using SGMM.Core.Geometry;
using SGMM.Core.Styles;

namespace SGMM.Layout;

/// <summary>
/// Contorno calculado de un grupo, en coordenadas del lienzo: rodea a los rectángulos de sus miembros
/// con el margen y la forma de su tipo de grupo.
/// </summary>
/// <remarks>
/// <list type="bullet">
///   <item><b>Rectángulo</b> y <b>rectángulo redondeado</b>: la caja que contiene a todos los miembros, ampliada con el margen.</item>
///   <item><b>Elipse</b>: la elipse que pasa por las esquinas de esa caja (con su misma proporción), de modo que todos los miembros quedan dentro.</item>
///   <item>
///     <b>Envolvente ajustada</b> (<see cref="ShapeIds.Hull"/>): la envolvente convexa de los miembros separada por
///     el margen, con las esquinas redondeadas (aproximadas con un polígono).
///   </item>
/// </list>
/// Una forma desconocida se trata como un rectángulo.
/// </remarks>
public sealed class GroupOutline
{
    /// <summary>Vértices con los que se aproxima cada esquina redondeada de la envolvente.</summary>
    internal const int ArcSteps = 8;

    private readonly Point2D[] _polygon;

    private GroupOutline(string shape, Rect2D bounds, double cornerRadius, Point2D[] polygon)
    {
        Shape = shape;
        Bounds = bounds;
        CornerRadius = cornerRadius;
        _polygon = polygon;
    }

    /// <summary>
    /// Forma con la que se dibuja: <see cref="ShapeIds.Rectangle"/>, <see cref="ShapeIds.RoundedRectangle"/>,
    /// <see cref="ShapeIds.Ellipse"/> o <see cref="ShapeIds.Hull"/>.
    /// </summary>
    public string Shape { get; }

    /// <summary>Caja exterior del contorno.</summary>
    public Rect2D Bounds { get; }

    /// <summary>Radio de las esquinas (solo en el rectángulo redondeado; 0 en las demás formas).</summary>
    public double CornerRadius { get; }

    /// <summary>Vértices del contorno, en el sentido de las agujas del reloj (solo en la envolvente; vacío en las demás).</summary>
    public IReadOnlyList<Point2D> Polygon => _polygon;

    /// <summary>
    /// Punto donde se apoya el título: el centro del borde superior de <see cref="Bounds"/>. El título se
    /// dibuja centrado en horizontal y justo encima de ese punto.
    /// </summary>
    public Point2D TitleAnchor => new(Bounds.Center.X, Bounds.Top);

    /// <summary>Calcula el contorno de un grupo.</summary>
    /// <param name="memberBounds">Rectángulos de los miembros (al menos uno).</param>
    /// <param name="groupType">Tipo de grupo (forma, margen y radio).</param>
    /// <exception cref="ArgumentException">Si no hay ningún miembro.</exception>
    public static GroupOutline Compute(IEnumerable<Rect2D> memberBounds, GroupType groupType)
    {
        ArgumentNullException.ThrowIfNull(memberBounds);
        ArgumentNullException.ThrowIfNull(groupType);
        var rects = memberBounds.ToArray();
        if (rects.Length == 0)
        {
            throw new ArgumentException("Un grupo necesita al menos un miembro.", nameof(memberBounds));
        }

        var padding = Math.Max(0, groupType.Padding);
        var left = rects.Min(r => r.Left) - padding;
        var top = rects.Min(r => r.Top) - padding;
        var right = rects.Max(r => r.Right) + padding;
        var bottom = rects.Max(r => r.Bottom) + padding;
        var box = new Rect2D(new Point2D(left, top), new Size2D(right - left, bottom - top));

        switch (groupType.Shape)
        {
            case ShapeIds.RoundedRectangle:
                var radius = Math.Clamp(groupType.CornerRadius, 0, Math.Min(box.Size.Width, box.Size.Height) / 2);
                return new GroupOutline(ShapeIds.RoundedRectangle, box, radius, []);

            case ShapeIds.Ellipse:
                // La elipse con la proporción de la caja que pasa por sus esquinas: semiejes × √2.
                var center = box.Center;
                var a = box.Size.Width / 2 * Math.Sqrt(2);
                var b = box.Size.Height / 2 * Math.Sqrt(2);
                return new GroupOutline(
                    ShapeIds.Ellipse,
                    new Rect2D(new Point2D(center.X - a, center.Y - b), new Size2D(2 * a, 2 * b)),
                    0,
                    []);

            case ShapeIds.Hull:
                var polygon = Hull(rects, padding);
                var hullBounds = new Rect2D(
                    new Point2D(polygon.Min(p => p.X), polygon.Min(p => p.Y)),
                    new Size2D(polygon.Max(p => p.X) - polygon.Min(p => p.X), polygon.Max(p => p.Y) - polygon.Min(p => p.Y)));
                return new GroupOutline(ShapeIds.Hull, hullBounds, 0, polygon);

            default:
                return new GroupOutline(ShapeIds.Rectangle, box, 0, []);
        }
    }

    /// <summary>Indica si el punto está dentro del contorno (borde incluido).</summary>
    /// <param name="point">Punto en coordenadas del lienzo.</param>
    public bool Contains(Point2D point)
    {
        switch (Shape)
        {
            case ShapeIds.Ellipse:
                var center = Bounds.Center;
                var a = Bounds.Size.Width / 2;
                var b = Bounds.Size.Height / 2;
                if (a <= 0 || b <= 0)
                {
                    return Bounds.Contains(point);
                }

                var dx = (point.X - center.X) / a;
                var dy = (point.Y - center.Y) / b;
                return (dx * dx) + (dy * dy) <= 1 + 1e-9;

            case ShapeIds.Hull:
                return ConvexContains(_polygon, point);

            default:
                return Bounds.Contains(point);
        }
    }

    /// <summary>Envolvente convexa de los rectángulos, separada <paramref name="padding"/> y con las esquinas redondeadas.</summary>
    private static Point2D[] Hull(Rect2D[] rects, double padding)
    {
        var points = new List<Point2D>(rects.Length * 4 * (ArcSteps + 1));
        foreach (var r in rects)
        {
            foreach (var corner in new[] { r.Location, new Point2D(r.Right, r.Top), new Point2D(r.Right, r.Bottom), new Point2D(r.Left, r.Bottom) })
            {
                if (padding <= 0)
                {
                    points.Add(corner);
                    continue;
                }

                for (var i = 0; i < ArcSteps * 4; i++)
                {
                    var angle = 2 * Math.PI * i / (ArcSteps * 4);
                    points.Add(new Point2D(corner.X + (padding * Math.Cos(angle)), corner.Y + (padding * Math.Sin(angle))));
                }
            }
        }

        return ConvexHull(points);
    }

    /// <summary>
    /// Envolvente convexa de un conjunto de puntos (cadena monótona de Andrew), en el sentido de las agujas
    /// del reloj en pantalla (con el eje Y hacia abajo). Con menos de tres puntos distintos, los devuelve tal cual.
    /// </summary>
    /// <param name="source">Puntos.</param>
    public static Point2D[] ConvexHull(IEnumerable<Point2D> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var points = source.Distinct().OrderBy(p => p.X).ThenBy(p => p.Y).ToArray();
        if (points.Length < 3)
        {
            return points;
        }

        var hull = new Point2D[points.Length * 2];
        var k = 0;
        foreach (var p in points)
        {
            while (k >= 2 && Cross(hull[k - 2], hull[k - 1], p) <= 0)
            {
                k--;
            }

            hull[k++] = p;
        }

        for (int i = points.Length - 2, lower = k + 1; i >= 0; i--)
        {
            var p = points[i];
            while (k >= lower && Cross(hull[k - 2], hull[k - 1], p) <= 0)
            {
                k--;
            }

            hull[k++] = p;
        }

        // Con Y hacia abajo (pantalla), el recorrido antihorario de la cadena es horario en pantalla.
        return hull[..(k - 1)];
    }

    private static double Cross(Point2D o, Point2D a, Point2D b) =>
        ((a.X - o.X) * (b.Y - o.Y)) - ((a.Y - o.Y) * (b.X - o.X));

    private static bool ConvexContains(Point2D[] polygon, Point2D point)
    {
        if (polygon.Length < 3)
        {
            return polygon.Length > 0
                && point.X >= polygon.Min(p => p.X) && point.X <= polygon.Max(p => p.X)
                && point.Y >= polygon.Min(p => p.Y) && point.Y <= polygon.Max(p => p.Y);
        }

        for (var i = 0; i < polygon.Length; i++)
        {
            if (Cross(polygon[i], polygon[(i + 1) % polygon.Length], point) < -1e-9)
            {
                return false;
            }
        }

        return true;
    }
}
