using System.Windows;
using System.Windows.Media;
using SGMM.App.Svg;

namespace SGMM.App.Tests.Svg;

public sealed class SvgPathParserTests
{
    [Fact]
    public void Parse_CuadradoConHVYZ_DaUnaFiguraCerradaConSusLimites()
    {
        var geometry = SvgPathParser.Parse("M5 5h10v10h-10z");

        Assert.Single(geometry.Figures);
        Assert.True(geometry.Figures[0].IsClosed);
        Assert.Equal(new Rect(5, 5, 10, 10), geometry.Bounds);
    }

    [Fact]
    public void Parse_CoordenadasRelativasYRepeticionImplicita_SumanDesdeElPuntoActual()
    {
        // Tras «m», los pares siguientes son «l» relativos.
        var geometry = SvgPathParser.Parse("m10 10 5 0 0 5");

        Assert.Equal(new Rect(10, 10, 5, 5), geometry.Bounds);
    }

    [Fact]
    public void Parse_NumerosCompactos_SeSeparanBien()
    {
        // «.5.5» son dos números y el signo menos separa «2-3».
        var geometry = SvgPathParser.Parse("M1.5.5L2-3");

        var bounds = geometry.Bounds;
        Assert.Equal(1.5, bounds.Left, 6);
        Assert.Equal(-3, bounds.Top, 6);
        Assert.Equal(2, bounds.Right, 6);
        Assert.Equal(0.5, bounds.Bottom, 6);
    }

    [Fact]
    public void Parse_ArcoConBanderasCompactas_LlegaAlPuntoFinal()
    {
        var geometry = SvgPathParser.Parse("M0 0a5 5 0 1010 0");

        Assert.Single(geometry.Figures);
        var arc = Assert.IsType<ArcSegment>(geometry.Figures[0].Segments[0]);
        Assert.Equal(new Point(10, 0), arc.Point);
        Assert.True(arc.IsLargeArc);
        Assert.Equal(SweepDirection.Counterclockwise, arc.SweepDirection);
    }

    [Fact]
    public void Parse_ArcoDeRadioNulo_EsUnaRecta()
    {
        var geometry = SvgPathParser.Parse("M0 0A0 5 0 0 1 10 0");

        Assert.IsType<LineSegment>(geometry.Figures[0].Segments[0]);
    }

    [Fact]
    public void Parse_CurvasSuavesSyT_ReflejanElPuntoDeControl()
    {
        var cubic = SvgPathParser.Parse("M0 0C0 10 10 10 10 0S20 -10 20 0");
        var quadratic = SvgPathParser.Parse("M0 0Q5 10 10 0T20 0");

        var s = Assert.IsType<BezierSegment>(cubic.Figures[0].Segments[1]);
        Assert.Equal(new Point(10, -10), s.Point1);
        var t = Assert.IsType<QuadraticBezierSegment>(quadratic.Figures[0].Segments[1]);
        Assert.Equal(new Point(15, -10), t.Point1);
    }

    [Fact]
    public void Parse_TrasZ_ElSiguienteTramoEmpiezaUnaFiguraEnElInicio()
    {
        var geometry = SvgPathParser.Parse("M0 0L10 0L10 10ZL0 10");

        Assert.Equal(2, geometry.Figures.Count);
        Assert.Equal(new Point(0, 0), geometry.Figures[1].StartPoint);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("L10 10")]
    [InlineData("hola")]
    public void Parse_DatosVaciosONoValidos_DaUnaGeometriaVacia(string? data)
    {
        var geometry = SvgPathParser.Parse(data);

        Assert.Empty(geometry.Figures);
    }

    [Fact]
    public void Parse_ErrorAMitad_ConservaLoLeidoHastaElError()
    {
        var geometry = SvgPathParser.Parse("M0 0L10 0L10 x 20");

        Assert.Single(geometry.Figures);
        Assert.Equal(new Rect(0, 0, 10, 0), geometry.Bounds);
    }
}
