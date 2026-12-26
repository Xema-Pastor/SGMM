using System.Windows;
using System.Windows.Media;
using SGMM.Core.Styles;

namespace SGMM.App.Shapes;

/// <summary>Formas integradas de SGMM (<see cref="ShapeIds.BuiltIn"/>).</summary>
public static class BuiltInShapes
{
    /// <summary>Todas las formas integradas, en el orden de <see cref="ShapeIds.BuiltIn"/>.</summary>
    public static IReadOnlyList<IShapeRenderer> All { get; } =
    [
        new RectangleShape(),
        new RoundedRectangleShape(),
        new EllipseShape(),
        new CircleShape(),
        new HexagonShape(),
        new DiamondShape(),
        new ParallelogramShape(),
        new CapsuleShape(),
        new UnderlineShape(),
        new NoBorderShape(),
    ];

    private static readonly double Sqrt2 = Math.Sqrt(2);

    /// <summary>Rectángulo.</summary>
    public sealed class RectangleShape() : ShapeRenderer(ShapeIds.Rectangle, "Rectángulo")
    {
        /// <inheritdoc />
        public override Geometry CreateOutline(Rect bounds, double cornerRadius) => Frozen(new RectangleGeometry(bounds));
    }

    /// <summary>Rectángulo con esquinas redondeadas.</summary>
    public sealed class RoundedRectangleShape() : ShapeRenderer(ShapeIds.RoundedRectangle, "Rectángulo redondeado")
    {
        /// <inheritdoc />
        public override Geometry CreateOutline(Rect bounds, double cornerRadius)
        {
            var radius = Math.Clamp(cornerRadius, 0, Math.Min(bounds.Width, bounds.Height) / 2);
            return Frozen(new RectangleGeometry(bounds, radius, radius));
        }
    }

    /// <summary>Elipse que rodea el contenido.</summary>
    public sealed class EllipseShape() : ShapeRenderer(ShapeIds.Ellipse, "Elipse")
    {
        /// <inheritdoc />
        public override Size GetOuterSize(Size content) => new(content.Width * Sqrt2, content.Height * Sqrt2);

        /// <inheritdoc />
        public override Rect GetContentBounds(Rect bounds) => Centered(bounds, bounds.Width / Sqrt2, bounds.Height / Sqrt2);

        /// <inheritdoc />
        public override Geometry CreateOutline(Rect bounds, double cornerRadius) =>
            Frozen(new EllipseGeometry(bounds));
    }

    /// <summary>Círculo: el nodo es cuadrado y el contenido cabe en el círculo.</summary>
    public sealed class CircleShape() : ShapeRenderer(ShapeIds.Circle, "Círculo")
    {
        /// <inheritdoc />
        public override Size GetOuterSize(Size content)
        {
            var diameter = Math.Sqrt((content.Width * content.Width) + (content.Height * content.Height));
            return new Size(diameter, diameter);
        }

        /// <inheritdoc />
        public override Rect GetContentBounds(Rect bounds)
        {
            var side = Math.Min(bounds.Width, bounds.Height) / Sqrt2;
            return Centered(bounds, side, side);
        }

        /// <inheritdoc />
        public override Geometry CreateOutline(Rect bounds, double cornerRadius)
        {
            var radius = Math.Min(bounds.Width, bounds.Height) / 2;
            var center = new Point(bounds.Left + (bounds.Width / 2), bounds.Top + (bounds.Height / 2));
            return Frozen(new EllipseGeometry(center, radius, radius));
        }
    }

    /// <summary>Hexágono con vértices a izquierda y derecha.</summary>
    public sealed class HexagonShape() : ShapeRenderer(ShapeIds.Hexagon, "Hexágono")
    {
        private const double Inset = 0.35;

        /// <inheritdoc />
        public override Size GetOuterSize(Size content) => new(content.Width + (2 * Inset * content.Height), content.Height);

        /// <inheritdoc />
        public override Rect GetContentBounds(Rect bounds) => Centered(bounds, bounds.Width - (2 * InsetOf(bounds)), bounds.Height);

        /// <inheritdoc />
        public override Geometry CreateOutline(Rect b, double cornerRadius)
        {
            var i = InsetOf(b);
            var midY = b.Top + (b.Height / 2);
            return Polygon(
                new Point(b.Left + i, b.Top),
                new Point(b.Right - i, b.Top),
                new Point(b.Right, midY),
                new Point(b.Right - i, b.Bottom),
                new Point(b.Left + i, b.Bottom),
                new Point(b.Left, midY));
        }

        private static double InsetOf(Rect b) => Math.Min(Inset * b.Height, b.Width / 3);
    }

    /// <summary>Rombo.</summary>
    public sealed class DiamondShape() : ShapeRenderer(ShapeIds.Diamond, "Rombo")
    {
        // El contenido (w × h) cabe en un rombo W × H si w/W + h/H ≤ 1: con W = 1,6·w, H = h / (1 − 1/1,6).
        private const double WidthFactor = 1.6;
        private const double HeightFactor = 1 / (1 - (1 / WidthFactor));

        /// <inheritdoc />
        public override Size GetOuterSize(Size content) => new(content.Width * WidthFactor, content.Height * HeightFactor);

        /// <inheritdoc />
        public override Rect GetContentBounds(Rect bounds) => Centered(bounds, bounds.Width / WidthFactor, bounds.Height / HeightFactor);

        /// <inheritdoc />
        public override Geometry CreateOutline(Rect b, double cornerRadius)
        {
            var midX = b.Left + (b.Width / 2);
            var midY = b.Top + (b.Height / 2);
            return Polygon(new Point(midX, b.Top), new Point(b.Right, midY), new Point(midX, b.Bottom), new Point(b.Left, midY));
        }
    }

    /// <summary>Paralelogramo inclinado hacia la derecha.</summary>
    public sealed class ParallelogramShape() : ShapeRenderer(ShapeIds.Parallelogram, "Paralelogramo")
    {
        private const double Slant = 0.4;

        /// <inheritdoc />
        public override Size GetOuterSize(Size content) => new(content.Width + (2 * Slant * content.Height), content.Height);

        /// <inheritdoc />
        public override Rect GetContentBounds(Rect bounds) => Centered(bounds, bounds.Width - (2 * SlantOf(bounds)), bounds.Height);

        /// <inheritdoc />
        public override Geometry CreateOutline(Rect b, double cornerRadius)
        {
            var s = SlantOf(b);
            return Polygon(new Point(b.Left + s, b.Top), new Point(b.Right, b.Top), new Point(b.Right - s, b.Bottom), new Point(b.Left, b.Bottom));
        }

        private static double SlantOf(Rect b) => Math.Min(Slant * b.Height, b.Width / 3);
    }

    /// <summary>Cápsula: extremos semicirculares.</summary>
    public sealed class CapsuleShape() : ShapeRenderer(ShapeIds.Capsule, "Cápsula")
    {
        private const double Inset = 0.3;

        /// <inheritdoc />
        public override Size GetOuterSize(Size content) => new(content.Width + (2 * Inset * content.Height), content.Height);

        /// <inheritdoc />
        public override Rect GetContentBounds(Rect bounds) =>
            Centered(bounds, bounds.Width - (2 * Math.Min(Inset * bounds.Height, bounds.Width / 3)), bounds.Height);

        /// <inheritdoc />
        public override Geometry CreateOutline(Rect bounds, double cornerRadius)
        {
            var radius = Math.Min(bounds.Width, bounds.Height) / 2;
            return Frozen(new RectangleGeometry(bounds, radius, radius));
        }
    }

    /// <summary>Solo una línea bajo el texto, con el color y el trazo del borde; el fondo se pinta si no es transparente.</summary>
    public sealed class UnderlineShape() : ShapeRenderer(ShapeIds.Underline, "Subrayado")
    {
        /// <inheritdoc />
        public override Geometry CreateOutline(Rect bounds, double cornerRadius) => Frozen(new RectangleGeometry(bounds));

        /// <inheritdoc />
        public override void Draw(DrawingContext dc, Rect bounds, ShapePaint paint)
        {
            ArgumentNullException.ThrowIfNull(dc);
            ArgumentNullException.ThrowIfNull(paint);
            var start = new Point(bounds.Left, bounds.Bottom);
            var end = new Point(bounds.Right, bounds.Bottom);
            if (paint.Shadow is { } shadow && paint.Border is { } border)
            {
                var offset = new Vector(ShadowOffset, ShadowOffset);
                dc.DrawLine(new Pen(shadow, border.Thickness), start + offset, end + offset);
            }

            if (paint.Fill is { } fill)
            {
                dc.DrawRectangle(fill, null, bounds);
            }

            if (paint.Border is { } pen)
            {
                dc.DrawLine(pen, start, end);
            }
        }
    }

    /// <summary>Sin borde: solo el fondo (si no es transparente) y el texto.</summary>
    public sealed class NoBorderShape() : ShapeRenderer(ShapeIds.None, "Sin borde")
    {
        /// <inheritdoc />
        public override Geometry CreateOutline(Rect bounds, double cornerRadius) => Frozen(new RectangleGeometry(bounds));

        /// <inheritdoc />
        public override void Draw(DrawingContext dc, Rect bounds, ShapePaint paint) =>
            base.Draw(dc, bounds, paint with { Border = null });
    }

    private static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
