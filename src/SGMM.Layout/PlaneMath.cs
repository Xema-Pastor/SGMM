using SGMM.Core.Geometry;

namespace SGMM.Layout;

/// <summary>Operaciones de geometría plana que comparten los algoritmos de Layout.</summary>
internal static class PlaneMath
{
    public static Point2D Add(Point2D a, Point2D b) => new(a.X + b.X, a.Y + b.Y);

    public static Point2D Subtract(Point2D a, Point2D b) => new(a.X - b.X, a.Y - b.Y);

    public static Point2D Scale(Point2D v, double factor) => new(v.X * factor, v.Y * factor);

    public static double Length(Point2D v) => Math.Sqrt((v.X * v.X) + (v.Y * v.Y));

    public static double Distance(Point2D a, Point2D b) => Length(Subtract(b, a));

    public static Point2D Lerp(Point2D a, Point2D b, double t) => new(a.X + ((b.X - a.X) * t), a.Y + ((b.Y - a.Y) * t));

    public static Point2D Midpoint(Point2D a, Point2D b) => Lerp(a, b, 0.5);

    /// <summary>Vector unitario en la dirección de <paramref name="v"/>; (1, 0) si es nulo.</summary>
    public static Point2D Normalize(Point2D v)
    {
        var length = Length(v);
        return length < 1e-9 ? new Point2D(1, 0) : Scale(v, 1 / length);
    }

    /// <summary>Distancia de un punto a un segmento.</summary>
    public static double DistanceToSegment(Point2D p, Point2D a, Point2D b)
    {
        var ab = Subtract(b, a);
        var lengthSquared = (ab.X * ab.X) + (ab.Y * ab.Y);
        if (lengthSquared < 1e-12)
        {
            return Distance(p, a);
        }

        var t = Math.Clamp((((p.X - a.X) * ab.X) + ((p.Y - a.Y) * ab.Y)) / lengthSquared, 0, 1);
        return Distance(p, Lerp(a, b, t));
    }

    /// <summary>Punto de una curva de Bézier cúbica.</summary>
    public static Point2D Bezier(Point2D p0, Point2D c1, Point2D c2, Point2D p3, double t)
    {
        var u = 1 - t;
        var a = u * u * u;
        var b = 3 * u * u * t;
        var c = 3 * u * t * t;
        var d = t * t * t;
        return new Point2D(
            (a * p0.X) + (b * c1.X) + (c * c2.X) + (d * p3.X),
            (a * p0.Y) + (b * c1.Y) + (c * c2.Y) + (d * p3.Y));
    }

    /// <summary>Divide una curva de Bézier cúbica en <paramref name="t"/> (algoritmo de De Casteljau).</summary>
    public static ((Point2D P0, Point2D C1, Point2D C2, Point2D P3) Left, (Point2D P0, Point2D C1, Point2D C2, Point2D P3) Right) SplitBezier(
        Point2D p0, Point2D c1, Point2D c2, Point2D p3, double t)
    {
        var p01 = Lerp(p0, c1, t);
        var p12 = Lerp(c1, c2, t);
        var p23 = Lerp(c2, p3, t);
        var p012 = Lerp(p01, p12, t);
        var p123 = Lerp(p12, p23, t);
        var middle = Lerp(p012, p123, t);
        return ((p0, p01, p012, middle), (middle, p123, p23, p3));
    }

    /// <summary>
    /// Punto del borde del rectángulo en la dirección de <paramref name="toward"/>, visto desde su centro.
    /// Si <paramref name="toward"/> está dentro del rectángulo, el punto queda en <paramref name="toward"/>.
    /// </summary>
    public static Point2D BorderPoint(Rect2D rect, Point2D toward)
    {
        var center = rect.Center;
        var dx = toward.X - center.X;
        var dy = toward.Y - center.Y;
        if (dx == 0 && dy == 0)
        {
            return center;
        }

        var sx = dx == 0 ? double.PositiveInfinity : rect.Size.Width / 2 / Math.Abs(dx);
        var sy = dy == 0 ? double.PositiveInfinity : rect.Size.Height / 2 / Math.Abs(dy);
        var s = Math.Min(1, Math.Min(sx, sy));
        return new Point2D(center.X + (dx * s), center.Y + (dy * s));
    }
}
