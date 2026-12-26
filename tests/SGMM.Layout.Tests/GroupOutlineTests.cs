using SGMM.Core.Geometry;
using SGMM.Core.Styles;

namespace SGMM.Layout.Tests;

public class GroupOutlineTests
{
    private static readonly Rect2D A = new(new Point2D(0, 0), new Size2D(100, 40));
    private static readonly Rect2D B = new(new Point2D(200, 100), new Size2D(60, 30));

    private static GroupType Tipo(string forma, double margen = 10, double radio = 8) =>
        new() { Id = "g", Name = "G", Shape = forma, Padding = margen, CornerRadius = radio };

    private static IEnumerable<Point2D> Esquinas(params Rect2D[] rects) =>
        rects.SelectMany(r => new[] { r.Location, new Point2D(r.Right, r.Top), new Point2D(r.Right, r.Bottom), new Point2D(r.Left, r.Bottom) });

    [Fact]
    public void Compute_Rectangulo_CajaDeLosMiembrosConElMargen()
    {
        var contorno = GroupOutline.Compute([A, B], Tipo(ShapeIds.Rectangle));

        Assert.Equal(ShapeIds.Rectangle, contorno.Shape);
        Assert.Equal(new Rect2D(new Point2D(-10, -10), new Size2D(280, 150)), contorno.Bounds);
        Assert.Equal(0, contorno.CornerRadius);
        Assert.Empty(contorno.Polygon);
        Assert.Equal(new Point2D(130, -10), contorno.TitleAnchor);
    }

    [Fact]
    public void Compute_Redondeado_UsaElRadioAcotadoAMediaAltura()
    {
        Assert.Equal(8, GroupOutline.Compute([A], Tipo(ShapeIds.RoundedRectangle)).CornerRadius);
        Assert.Equal(30, GroupOutline.Compute([A], Tipo(ShapeIds.RoundedRectangle, radio: 500)).CornerRadius);
    }

    [Fact]
    public void Compute_FormaDesconocida_SeTrataComoRectangulo()
    {
        var contorno = GroupOutline.Compute([A], Tipo("flujo.decision"));

        Assert.Equal(ShapeIds.Rectangle, contorno.Shape);
    }

    [Fact]
    public void Compute_Elipse_ContieneTodasLasEsquinasDeLosMiembros()
    {
        var contorno = GroupOutline.Compute([A, B], Tipo(ShapeIds.Ellipse));

        Assert.Equal(ShapeIds.Ellipse, contorno.Shape);
        Assert.All(Esquinas(A, B), p => Assert.True(contorno.Contains(p), $"{p} fuera"));
        Assert.False(contorno.Contains(contorno.Bounds.Location));
        Assert.Equal(new Point2D(130, 65), contorno.Bounds.Center);
    }

    [Fact]
    public void Compute_Envolvente_EsConvexaContieneLosMiembrosYRespetaElMargen()
    {
        var contorno = GroupOutline.Compute([A, B], Tipo(ShapeIds.Hull, margen: 12));

        Assert.Equal(ShapeIds.Hull, contorno.Shape);
        Assert.True(contorno.Polygon.Count >= 3);
        Assert.All(Esquinas(A, B), p => Assert.True(contorno.Contains(p), $"{p} fuera"));

        // Ningún vértice queda más cerca de los miembros que el margen, ni más lejos que el margen.
        Assert.All(contorno.Polygon, v => Assert.InRange(DistanciaARectangulos(v, A, B), 12 - 1e-6, 12 + 1e-6));

        // La esquina inferior izquierda de la caja queda fuera: el contorno se ajusta a la diagonal.
        Assert.False(contorno.Contains(new Point2D(0, 130)));
        Assert.Equal(new Rect2D(new Point2D(-12, -12), new Size2D(284, 154)), Redondear(contorno.Bounds));
    }

    [Fact]
    public void Compute_EnvolventeSinMargen_SonLasEsquinasExteriores()
    {
        var contorno = GroupOutline.Compute([A, B], Tipo(ShapeIds.Hull, margen: 0));

        Assert.Equal(6, contorno.Polygon.Count);
        Assert.DoesNotContain(new Point2D(100, 40), contorno.Polygon);
        Assert.True(contorno.Contains(new Point2D(100, 40)));
    }

    [Fact]
    public void ConvexHull_RecorridoHorarioEnPantalla()
    {
        var hull = GroupOutline.ConvexHull([new(0, 0), new(10, 0), new(10, 10), new(0, 10), new(5, 5)]);

        // Con el eje Y hacia abajo: derecha, abajo, izquierda.
        Assert.Equal([new(0, 0), new(10, 0), new(10, 10), new(0, 10)], hull);
    }

    [Fact]
    public void Compute_SinMiembros_Lanza()
    {
        Assert.Throws<ArgumentException>(() => GroupOutline.Compute([], Tipo(ShapeIds.Rectangle)));
    }

    private static double DistanciaARectangulos(Point2D p, params Rect2D[] rects) =>
        rects.Min(r =>
        {
            var dx = Math.Max(Math.Max(r.Left - p.X, 0), p.X - r.Right);
            var dy = Math.Max(Math.Max(r.Top - p.Y, 0), p.Y - r.Bottom);
            return Math.Sqrt((dx * dx) + (dy * dy));
        });

    private static Rect2D Redondear(Rect2D r) =>
        new(new Point2D(Math.Round(r.Left, 6), Math.Round(r.Top, 6)), new Size2D(Math.Round(r.Size.Width, 6), Math.Round(r.Size.Height, 6)));
}
