using SGMM.Core.Geometry;
using SGMM.Core.Styles;

namespace SGMM.Layout.Tests;

/// <summary>
/// Pruebas del trazado de conectores. Nodos de 100 × 40: el origen en (0, 0) y el destino a su
/// derecha, en (300, 100), salvo que se indique otra cosa.
/// </summary>
public class ConnectorRouterTests
{
    private const double Tolerancia = 1e-6;

    private static readonly Rect2D Origen = new(new Point2D(0, 0), new Size2D(100, 40));
    private static readonly Rect2D Destino = new(new Point2D(300, 100), new Size2D(100, 40));

    private static ConnectorType Tipo(ConnectorRouting recorrido) => new() { Id = "c", Name = "C", Routing = recorrido, CornerRadius = 0 };

    private static ConnectorRoute Trazar(ConnectorType tipo, IReadOnlyList<Point2D>? puntos = null, bool jerarquico = true, Rect2D? destino = null) =>
        ConnectorRouter.Route(tipo, Origen, destino ?? Destino, puntos ?? [], jerarquico);

    private static void Igual(Point2D esperado, Point2D real)
    {
        Assert.Equal(esperado.X, real.X, Tolerancia);
        Assert.Equal(esperado.Y, real.Y, Tolerancia);
    }

    // ───────────────────────────── Curvo ─────────────────────────────

    [Fact]
    public void Route_CurvoRamaSinPuntos_SaleYLlegaEnHorizontalPorLosLadosEnfrentados()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Curved));

        Igual(new Point2D(100, 20), trazado.Start);
        Igual(new Point2D(300, 120), trazado.End);
        var curva = Assert.Single(trazado.Segments);
        Assert.True(curva.IsCurve);
        Igual(new Point2D(200, 20), curva.Control1);
        Igual(new Point2D(200, 120), curva.Control2);
        Assert.Equal([curva.Control1, curva.Control2], trazado.Handles);
    }

    [Fact]
    public void Route_CurvoRamaHaciaLaIzquierda_SalePorElLadoIzquierdo()
    {
        var izquierda = new Rect2D(new Point2D(-300, -100), new Size2D(100, 40));

        var trazado = Trazar(Tipo(ConnectorRouting.Curved), destino: izquierda);

        Igual(new Point2D(0, 20), trazado.Start);
        Igual(new Point2D(-200, -80), trazado.End);
    }

    [Fact]
    public void Route_CurvoConexionLibreMasSeparadaEnVertical_SaleYLlegaEnVertical()
    {
        var abajo = new Rect2D(new Point2D(50, 300), new Size2D(100, 40));

        var trazado = Trazar(Tipo(ConnectorRouting.Curved), jerarquico: false, destino: abajo);

        Igual(new Point2D(50, 40), trazado.Start);
        Igual(new Point2D(100, 300), trazado.End);
    }

    [Fact]
    public void Route_CurvoConDosPuntos_LosUsaComoControlesDeLaCurva()
    {
        Point2D[] puntos = [new(150, -50), new(250, 200)];

        var trazado = Trazar(Tipo(ConnectorRouting.Curved), puntos, jerarquico: false);

        var curva = Assert.Single(trazado.Segments);
        Assert.Equal(puntos[0], curva.Control1);
        Assert.Equal(puntos[1], curva.Control2);
        Assert.Equal(puntos, trazado.Handles);
    }

    [Fact]
    public void Route_CurvoConUnPunto_EsUnaCurvaCuadraticaConUnSoloPuntoDeControl()
    {
        var q = new Point2D(200, -100);

        var trazado = Trazar(Tipo(ConnectorRouting.Curved), [q], jerarquico: false);

        Assert.Equal([q], trazado.Handles);
        var curva = Assert.Single(trazado.Segments);
        Igual(new Point2D(trazado.Start.X + ((q.X - trazado.Start.X) * 2 / 3), trazado.Start.Y + ((q.Y - trazado.Start.Y) * 2 / 3)), curva.Control1);
    }

    // ───────────────────────────── Recto ─────────────────────────────

    [Fact]
    public void Route_RectoSinPuntos_VaDeBordeABordeConUnPuntoEnMedio()
    {
        var derecha = new Rect2D(new Point2D(300, 0), new Size2D(100, 40));

        var trazado = Trazar(Tipo(ConnectorRouting.Straight), destino: derecha);

        Igual(new Point2D(100, 20), trazado.Start);
        Igual(new Point2D(300, 20), trazado.End);
        Assert.False(Assert.Single(trazado.Segments).IsCurve);
        Igual(new Point2D(200, 20), Assert.Single(trazado.Handles));
        Igual(new Point2D(200, 20), trazado.LabelPosition);
    }

    [Fact]
    public void Route_RectoConPuntosDePaso_PasaPorTodosEnOrden()
    {
        Point2D[] puntos = [new(150, -60), new(250, 200)];

        var trazado = Trazar(Tipo(ConnectorRouting.Straight), puntos, jerarquico: false);

        Assert.Equal([puntos[0], puntos[1], trazado.End], trazado.Segments.Select(s => s.End));
        Assert.Equal(puntos, trazado.Handles);
    }

    [Fact]
    public void Route_PuntosNoFinitos_SeIgnoran()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Straight), [new Point2D(double.NaN, 0)]);

        Assert.Single(trazado.Segments);
    }

    // ───────────────────────────── En ángulo y organigrama ─────────────────────────────

    [Fact]
    public void Route_EnAnguloSinRadio_TramosHorizontalYVerticalPorElMedio()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Orthogonal));

        Assert.All(trazado.Segments, s => Assert.False(s.IsCurve));
        Assert.Equal([new Point2D(200, 20), new Point2D(200, 120), new Point2D(300, 120)], trazado.Segments.Select(s => s.End));
        Igual(new Point2D(200, 70), Assert.Single(trazado.Handles));
    }

    [Fact]
    public void Route_EnAnguloConRadio_RedondeaLasEsquinas()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Orthogonal) with { CornerRadius = 10 });

        Assert.Equal(2, trazado.Segments.Count(s => s.IsCurve));
        Igual(new Point2D(190, 20), trazado.Segments[0].End);
        Igual(new Point2D(200, 30), trazado.Segments[1].End);
        Assert.True(trazado.DistanceTo(new Point2D(200, 20)) > 2);
    }

    [Fact]
    public void Route_EnAnguloRadioMayorQueLosTramos_SeLimitaALaMitadDelTramo()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Orthogonal) with { CornerRadius = 1000 });

        // El tramo vertical mide 100: cada esquina puede usar como mucho 50.
        Igual(new Point2D(200, 70), trazado.Segments[1].End);
    }

    [Fact]
    public void Route_EnAnguloNodosAlineados_EsUnaSolaRecta()
    {
        var alineado = new Rect2D(new Point2D(300, 0), new Size2D(100, 40));

        var trazado = Trazar(Tipo(ConnectorRouting.Orthogonal) with { CornerRadius = 10 }, destino: alineado);

        Igual(new Point2D(300, 20), Assert.Single(trazado.Segments).End);
    }

    [Fact]
    public void Route_EnAnguloConPunto_ElTramoCentralPasaPorSuX()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Orthogonal), [new Point2D(150, 999)]);

        Assert.Equal([new Point2D(150, 20), new Point2D(150, 120), new Point2D(300, 120)], trazado.Segments.Select(s => s.End));
    }

    [Fact]
    public void Route_Organigrama_BajaDelOrigenRecorreLaBarraYBajaAlDestino()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.OrgChart));

        Igual(new Point2D(50, 40), trazado.Start);
        Igual(new Point2D(350, 100), trazado.End);
        Assert.Equal([new Point2D(50, 70), new Point2D(350, 70), new Point2D(350, 100)], trazado.Segments.Select(s => s.End));
        Igual(new Point2D(200, 70), Assert.Single(trazado.Handles));
    }

    [Fact]
    public void Route_OrganigramaConPunto_LaBarraPasaPorSuY()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.OrgChart), [new Point2D(-5, 85)]);

        Assert.Equal(85, trazado.Segments[0].End.Y, Tolerancia);
        Assert.Equal(85, trazado.Segments[1].End.Y, Tolerancia);
    }

    // ───────────────────────────── Terminaciones ─────────────────────────────

    [Theory]
    [InlineData(LineCap.ClosedArrow)]
    [InlineData(LineCap.Circle)]
    [InlineData(LineCap.Diamond)]
    [InlineData(LineCap.Square)]
    public void Route_TerminacionRellena_AcortaLaLineaEnSuTamano(LineCap terminacion)
    {
        var derecha = new Rect2D(new Point2D(300, 0), new Size2D(100, 40));
        var tipo = Tipo(ConnectorRouting.Straight) with { StartCap = terminacion, StartCapSize = 8, EndCap = terminacion, EndCapSize = 12 };

        var trazado = Trazar(tipo, destino: derecha);

        Igual(new Point2D(108, 20), trazado.StrokeStart);
        Igual(new Point2D(288, 20), trazado.Segments[^1].End);
        Igual(new Point2D(300, 20), trazado.End);
        Igual(new Point2D(1, 0), trazado.EndDirection);
        Igual(new Point2D(-1, 0), trazado.StartDirection);
    }

    [Theory]
    [InlineData(LineCap.None)]
    [InlineData(LineCap.OpenArrow)]
    public void Route_TerminacionSinRelleno_NoAcortaLaLinea(LineCap terminacion)
    {
        var tipo = Tipo(ConnectorRouting.Curved) with { EndCap = terminacion, EndCapSize = 12 };

        var trazado = Trazar(tipo);

        Assert.Equal(trazado.End, trazado.Segments[^1].End);
        Igual(new Point2D(1, 0), trazado.EndDirection);
    }

    [Fact]
    public void Route_CurvaConFlechaCerrada_LaCurvaTerminaALaDistanciaDelTamano()
    {
        var tipo = Tipo(ConnectorRouting.Curved) with { EndCap = LineCap.ClosedArrow, EndCapSize = 10 };

        var trazado = Trazar(tipo);

        var finDeLinea = trazado.Segments[^1].End;
        Assert.Equal(10, Math.Sqrt(Math.Pow(trazado.End.X - finDeLinea.X, 2) + Math.Pow(trazado.End.Y - finDeLinea.Y, 2)), 1e-3);
        Assert.True(trazado.EndDirection.X > 0.9);
    }

    [Fact]
    public void Route_TerminacionMayorQueLaLinea_SeLimitaParaNoInvertirla()
    {
        var cerca = new Rect2D(new Point2D(120, 0), new Size2D(100, 40));
        var tipo = Tipo(ConnectorRouting.Straight) with { EndCap = LineCap.Square, EndCapSize = 500 };

        var trazado = Trazar(tipo, destino: cerca);

        Assert.True(trazado.Segments[^1].End.X > trazado.StrokeStart.X);
    }

    [Theory]
    [InlineData(-5, 0)]
    [InlineData(double.NaN, 0)]
    [InlineData(1000, ConnectorRouter.MaxCapSize)]
    public void CapInset_TamanoFueraDeRango_SeAcota(double tamano, double esperado)
    {
        Assert.Equal(esperado, ConnectorRouter.CapInset(LineCap.ClosedArrow, tamano));
    }

    // ───────────────────────────── Puntos de control ─────────────────────────────

    [Fact]
    public void MoveHandle_RectoSinPuntos_CreaUnPuntoDePaso()
    {
        var puntos = ConnectorRouter.MoveHandle(Tipo(ConnectorRouting.Straight), Origen, Destino, [], false, 0, new Point2D(10, 300));

        Assert.Equal([new Point2D(10, 300)], puntos);
    }

    [Fact]
    public void MoveHandle_CurvoSinPuntos_FijaLosDosControlesCambiandoSoloElArrastrado()
    {
        var tipo = Tipo(ConnectorRouting.Curved);
        var antes = Trazar(tipo, jerarquico: false);

        var puntos = ConnectorRouter.MoveHandle(tipo, Origen, Destino, [], false, 1, new Point2D(0, 0));

        Assert.Equal([antes.Handles[0], new Point2D(0, 0)], puntos);
        Assert.Equal(puntos, Trazar(tipo, puntos, jerarquico: false).Handles);
    }

    [Fact]
    public void MoveHandle_EnAngulo_GuardaUnPuntoQueMueveElTramoCentral()
    {
        var tipo = Tipo(ConnectorRouting.Orthogonal);

        var puntos = ConnectorRouter.MoveHandle(tipo, Origen, Destino, [], true, 0, new Point2D(250, 0));

        Assert.Equal(250, Trazar(tipo, puntos).Segments[0].End.X, Tolerancia);
    }

    [Fact]
    public void MoveHandle_IndiceFueraDeRango_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ConnectorRouter.MoveHandle(Tipo(ConnectorRouting.OrgChart), Origen, Destino, [], true, 1, default));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ConnectorRouter.MoveHandle(Tipo(ConnectorRouting.OrgChart), Origen, Destino, [], true, -1, default));
    }

    // ───────────────────────────── Consultas ─────────────────────────────

    [Fact]
    public void DistanceTo_PuntoSobreLaLineaYPuntoLejano()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Orthogonal));

        Assert.Equal(0, trazado.DistanceTo(new Point2D(200, 50)), Tolerancia);
        Assert.Equal(30, trazado.DistanceTo(new Point2D(170, 60)), Tolerancia);
    }

    [Fact]
    public void Polyline_EmpiezaYTerminaEnLosExtremosAunqueLaLineaSeAcorte()
    {
        var trazado = Trazar(Tipo(ConnectorRouting.Curved) with { StartCap = LineCap.Circle, EndCap = LineCap.Square });

        Assert.Equal(trazado.Start, trazado.Polyline[0]);
        Assert.Equal(trazado.End, trazado.Polyline[^1]);
    }
}
