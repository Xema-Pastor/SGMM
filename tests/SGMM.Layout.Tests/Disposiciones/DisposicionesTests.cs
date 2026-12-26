using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout.Tests.Disposiciones;

/// <summary>Forma que da cada disposición al mapa (todos los nodos miden 100 × 40 salvo que se indique).</summary>
public class DisposicionesTests
{
    private const double H = LayoutSettings.DefaultHorizontalSpacing;
    private const double V = LayoutSettings.DefaultVerticalSpacing;

    private const string Cuatro = """
        Central
          A
            A1
            A2
          B
          C
            C1
          D
        """;

    [Fact]
    public void ArbolVertical_HijosDebajoCentradosYSeparados()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.VerticalTree, """
            Central
              A
              B
              C
            """);

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var central = prueba.Rect(p, prueba.Mapa.Root);
        var (a, b, c) = (prueba.Rect(p, prueba.Nodo("A")), prueba.Rect(p, prueba.Nodo("B")), prueba.Rect(p, prueba.Nodo("C")));
        Assert.All(new[] { a, b, c }, r => Assert.Equal(central.Bottom + V, r.Top, 6));
        Assert.Equal(H, b.Left - a.Right, 6);
        Assert.Equal(H, c.Left - b.Right, 6);
        Assert.Equal(central.Center.X, b.Center.X, 6);
    }

    [Fact]
    public void ArbolVertical_AlturasDistintas_CadaHijoEmpiezaDebajoDeSuPadre()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.VerticalTree, """
            Central
              Alto
                X
              Bajo
                Y
            """, new Dictionary<string, Size2D> { ["Alto"] = new(100, 120) });

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        Assert.Equal(prueba.Rect(p, prueba.Nodo("Alto")).Bottom + V, p[prueba.Nodo("X").Id].Y, 6);
        Assert.Equal(prueba.Rect(p, prueba.Nodo("Bajo")).Bottom + V, p[prueba.Nodo("Y").Id].Y, 6);
    }

    [Fact]
    public void Organigrama_AlturasDistintas_LosNivelesQuedanAlineados()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.OrgChart, """
            Central
              Alto
                X
              Bajo
                Y
            """, new Dictionary<string, Size2D> { ["Alto"] = new(100, 120) });

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        Assert.Equal(p[prueba.Nodo("Alto").Id].Y, p[prueba.Nodo("Bajo").Id].Y, 6);
        Assert.Equal(p[prueba.Nodo("X").Id].Y, p[prueba.Nodo("Y").Id].Y, 6);
        Assert.Equal(prueba.Rect(p, prueba.Nodo("Alto")).Bottom + V, p[prueba.Nodo("X").Id].Y, 6);
    }

    [Fact]
    public void ArbolVertical_SubarbolesPequenosEntreGrandes_SeRepartenEnElHueco()
    {
        // Walker: los hijos pequeños entre dos subárboles anchos no se amontonan a la izquierda.
        var prueba = MapaDePrueba.Desde(LayoutKind.VerticalTree, """
            Central
              A
                A1
                  A1a
                  A1b
                  A1c
              B
              C
              D
                D1
                  D1a
                  D1b
                  D1c
            """, new Dictionary<string, Size2D> { ["B"] = new(10, 40), ["C"] = new(10, 40) });

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var (a, b, c, d) = (prueba.Rect(p, prueba.Nodo("A")), prueba.Rect(p, prueba.Nodo("B")), prueba.Rect(p, prueba.Nodo("C")), prueba.Rect(p, prueba.Nodo("D")));
        Assert.Equal(b.Left - a.Right, d.Left - c.Right, 6);
        Assert.True(b.Left - a.Right > H);
        Assert.Empty(prueba.Solapamientos(p));
    }

    [Fact]
    public void ArbolHorizontal_CreceHaciaLaDerechaConLosHermanosApilados()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.HorizontalTree, """
            Central
              A
              B
            """);

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var central = prueba.Rect(p, prueba.Mapa.Root);
        var (a, b) = (prueba.Rect(p, prueba.Nodo("A")), prueba.Rect(p, prueba.Nodo("B")));
        Assert.Equal(central.Right + H, a.Left, 6);
        Assert.Equal(central.Right + H, b.Left, 6);
        Assert.Equal(V, b.Top - a.Bottom, 6);
        Assert.Equal(central.Center.Y, (a.Top + b.Bottom) / 2, 6);
    }

    [Fact]
    public void ArbolHorizontal_RamaALaIzquierdaDelCentral_CreceHaciaLaIzquierda()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Free, """
            Central
              A
                A1
            """);
        var a = prueba.Nodo("A");
        new MoveNodesCommand(prueba.Mapa, new Dictionary<Guid, Point2D> { [a.Id] = new(-300, 0) }).Execute();
        new SetBranchLayoutCommand(prueba.Mapa, [a.Id], LayoutKind.HorizontalTree).Execute();

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        Assert.Equal(-300 - H - 100, p[prueba.Nodo("A1").Id].X, 6);
    }

    [Fact]
    public void MapaMental_Equilibrado_LasPrimerasRamasALaDerechaYLasDemasALaIzquierda()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.MindMap, Cuatro);

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe, balance: true);

        var central = prueba.Rect(p, prueba.Mapa.Root);
        bool ALaDerecha(string texto) => prueba.Rect(p, prueba.Nodo(texto)).Left >= central.Right;
        Assert.True(ALaDerecha("A"));
        Assert.True(ALaDerecha("B"));
        Assert.False(ALaDerecha("C"));
        Assert.False(ALaDerecha("D"));
        Assert.Equal(central.Left - H - 100, p[prueba.Nodo("C").Id].X, 6);
        Assert.Equal(central.Left - H - 100 - H - 100, p[prueba.Nodo("C1").Id].X, 6);
        // En cada lado, las ramas van de arriba abajo en su orden.
        Assert.True(p[prueba.Nodo("A").Id].Y < p[prueba.Nodo("B").Id].Y);
        Assert.True(p[prueba.Nodo("C").Id].Y < p[prueba.Nodo("D").Id].Y);
    }

    [Fact]
    public void MapaMental_SinEquilibrar_CadaRamaSeQuedaEnSuLado()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.MindMap, Cuatro);
        var a = prueba.Nodo("A");
        new MoveNodesCommand(prueba.Mapa, new Dictionary<Guid, Point2D> { [a.Id] = new(-500, 0) }).Execute();

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var central = prueba.Rect(p, prueba.Mapa.Root);
        Assert.True(prueba.Rect(p, a).Right <= central.Left);
        Assert.All(new[] { "B", "C", "D" }, t => Assert.True(prueba.Rect(p, prueba.Nodo(t)).Left >= central.Right));
    }

    [Fact]
    public void MapaMental_LadoParaUnaRamaNueva_ElMenosOcupado()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.MindMap, Cuatro);
        prueba.Aplicar(MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe));

        // Todas las ramas empiezan a la derecha: la nueva va a la izquierda.
        Assert.Equal(LayoutDirection.Left, MapLayout.PreferredSideForNewChild(prueba.Mapa, prueba.Mapa.Root.Id, prueba.TamanoDe));
        Assert.Null(MapLayout.PreferredSideForNewChild(prueba.Mapa, prueba.Nodo("A").Id, prueba.TamanoDe));

        prueba.CambiarDisposicion(LayoutKind.VerticalTree);
        Assert.Null(MapLayout.PreferredSideForNewChild(prueba.Mapa, prueba.Mapa.Root.Id, prueba.TamanoDe));
    }

    [Fact]
    public void EspinaDePez_CabezaALaDerechaYCategoriasAlternandoArribaYAbajo()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Fishbone, Cuatro);

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var cabeza = prueba.Rect(p, prueba.Mapa.Root);
        var espina = cabeza.Center.Y;
        Assert.All(prueba.Mapa.Nodes.Where(n => !n.IsRoot), n => Assert.True(prueba.Rect(p, n).Right < cabeza.Left));
        Assert.True(prueba.Rect(p, prueba.Nodo("A")).Bottom < espina);
        Assert.True(prueba.Rect(p, prueba.Nodo("B")).Top > espina);
        Assert.True(prueba.Rect(p, prueba.Nodo("C")).Bottom < espina);
        Assert.True(prueba.Rect(p, prueba.Nodo("D")).Top > espina);
        // Cuanto más lejos de la cabeza, más tarde en el orden.
        Assert.True(p[prueba.Nodo("C").Id].X < p[prueba.Nodo("A").Id].X);
        // Las causas quedan entre su categoría y la espina.
        Assert.True(p[prueba.Nodo("A1").Id].Y > p[prueba.Nodo("A").Id].Y);
        Assert.Empty(prueba.Solapamientos(p));
    }

    [Fact]
    public void EspinaDePez_RamaALaDerechaDelCentral_CreceHaciaLaDerecha()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Free, Cuatro);
        var a = prueba.Nodo("A");
        new SetBranchLayoutCommand(prueba.Mapa, [a.Id], LayoutKind.Fishbone).Execute();

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var cabeza = prueba.Rect(p, a);
        Assert.True(prueba.Rect(p, prueba.Nodo("A1")).Left > cabeza.Right);
        Assert.True(prueba.Rect(p, prueba.Nodo("A2")).Left > cabeza.Right);
    }

    [Fact]
    public void Radial_LosHijosQuedanAlrededorALaMismaDistancia()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Radial, """
            Central
              A
              B
              C
              D
              E
            """);

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var centro = prueba.Rect(p, prueba.Mapa.Root).Center;
        var distancias = new[] { "A", "B", "C", "D", "E" }
            .Select(t => prueba.Rect(p, prueba.Nodo(t)).Center)
            .Select(c => Math.Sqrt(Math.Pow(c.X - centro.X, 2) + Math.Pow(c.Y - centro.Y, 2)))
            .ToList();
        Assert.All(distancias, d => Assert.Equal(distancias[0], d, 6));
        // El primero, arriba.
        var a = prueba.Rect(p, prueba.Nodo("A")).Center;
        Assert.Equal(centro.X, a.X, 6);
        Assert.True(a.Y < centro.Y);
        Assert.Empty(prueba.Solapamientos(p));
    }

    [Fact]
    public void Radial_NietosEnUnCirculoMasLejano()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Radial, Cuatro);

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var centro = prueba.Rect(p, prueba.Mapa.Root).Center;
        double Distancia(string t)
        {
            var c = prueba.Rect(p, prueba.Nodo(t)).Center;
            return Math.Sqrt(Math.Pow(c.X - centro.X, 2) + Math.Pow(c.Y - centro.Y, 2));
        }

        Assert.True(Distancia("A1") > Distancia("A") + 40);
        Assert.Equal(Distancia("A1"), Distancia("C1"), 6);
    }

    [Fact]
    public void RamaConDisposicionPropia_SeColocaComoUnBloqueSinSolaparse()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.MindMap, """
            Central
              A
                A1
                A2
                A3
              B
                B1
            """);
        var a = prueba.Nodo("A");
        new SetBranchLayoutCommand(prueba.Mapa, [a.Id], LayoutKind.OrgChart).Execute();

        var p = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe, balance: true);

        var rectA = prueba.Rect(p, a);
        Assert.All(new[] { "A1", "A2", "A3" }, t => Assert.Equal(rectA.Bottom + V, p[prueba.Nodo(t).Id].Y, 6));
        Assert.Empty(prueba.Solapamientos(p));
    }

    [Fact]
    public void Algoritmo_SePuedeUsarDirectamenteConElementos()
    {
        var hoja1 = new LayoutItem(Guid.NewGuid(), new Size2D(50, 20), default);
        var hoja2 = new LayoutItem(Guid.NewGuid(), new Size2D(50, 20), default);
        var raiz = new LayoutItem(Guid.NewGuid(), new Size2D(80, 30), new Point2D(10, 10), [hoja1, hoja2]);

        var p = new VerticalTreeLayout().Arrange(new LayoutRequest(raiz, new LayoutSpacing(20, 30)));

        Assert.Equal(new Point2D(10, 10), p[raiz.Id]);
        // Las dos hojas (50 + 20 + 50 = 120 de ancho) quedan centradas bajo la raíz (centro en x = 50).
        Assert.Equal(new Point2D(-10, 70), p[hoja1.Id]);
        Assert.Equal(new Point2D(60, 70), p[hoja2.Id]);
        Assert.Equal(new Point2D(10, 10), new FreeLayout().Arrange(new LayoutRequest(raiz, default))[raiz.Id]);
    }
}
