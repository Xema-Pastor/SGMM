using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout.Tests.Disposiciones;

/// <summary>
/// Propiedades que deben cumplir todas las disposiciones con cualquier mapa: ningún nodo se solapa con
/// otro, el central no se mueve y el resultado es siempre el mismo para el mismo mapa.
/// </summary>
public class MapLayoutTests
{
    private static readonly LayoutKind[] Automaticas =
    [
        LayoutKind.MindMap, LayoutKind.VerticalTree, LayoutKind.HorizontalTree,
        LayoutKind.OrgChart, LayoutKind.Fishbone, LayoutKind.Radial,
    ];

    public static TheoryData<LayoutKind, int> DisposicionesYSemillas()
    {
        var datos = new TheoryData<LayoutKind, int>();
        foreach (var disposicion in Automaticas)
        {
            for (var semilla = 1; semilla <= 12; semilla++)
            {
                datos.Add(disposicion, semilla);
            }
        }

        return datos;
    }

    public static TheoryData<LayoutKind> Disposiciones() => [.. Automaticas];

    [Theory]
    [MemberData(nameof(DisposicionesYSemillas))]
    public void Arrange_MapaAleatorioConTamanosDistintos_NingunNodoSeSolapa(LayoutKind disposicion, int semilla)
    {
        var prueba = MapaDePrueba.Aleatorio(semilla, disposicion);

        var posiciones = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        Assert.Empty(prueba.Solapamientos(posiciones));
    }

    [Theory]
    [MemberData(nameof(DisposicionesYSemillas))]
    public void Arrange_MapaAleatorioEquilibrado_NingunNodoSeSolapa(LayoutKind disposicion, int semilla)
    {
        var prueba = MapaDePrueba.Aleatorio(semilla + 100, disposicion, nodos: 90);

        var posiciones = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe, balance: true);

        Assert.Empty(prueba.Solapamientos(posiciones));
    }

    [Theory]
    [MemberData(nameof(DisposicionesYSemillas))]
    public void Arrange_RamasConDisposicionPropia_NingunNodoSeSolapa(LayoutKind disposicion, int semilla)
    {
        var prueba = MapaDePrueba.Aleatorio(semilla + 200, disposicion, nodos: 80, conRamasPropias: true);
        // Las ramas libres conservan las posiciones (aleatorias) del archivo: pueden solaparse a propósito.
        var libres = prueba.Mapa.Nodes.Where(n => n.BranchLayout == LayoutKind.Free).Select(n => n.Id).ToList();
        if (libres.Count > 0)
        {
            new SetBranchLayoutCommand(prueba.Mapa, libres, null).Execute();
        }

        var posiciones = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe, balance: semilla % 2 == 0);

        Assert.Empty(prueba.Solapamientos(posiciones));
    }

    [Theory]
    [MemberData(nameof(Disposiciones))]
    public void Arrange_MismoMapa_DaSiempreElMismoResultado(LayoutKind disposicion)
    {
        var prueba = MapaDePrueba.Aleatorio(7, disposicion, nodos: 80, conRamasPropias: true);
        var copia = MindMap.Restore(prueba.Mapa.ToSnapshot());

        var primera = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);
        var segunda = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);
        var deLaCopia = MapLayout.Arrange(copia, prueba.TamanoDe);

        Assert.Equal(primera.OrderBy(p => p.Key), segunda.OrderBy(p => p.Key));
        Assert.Equal(primera.OrderBy(p => p.Key), deLaCopia.OrderBy(p => p.Key));
    }

    [Theory]
    [MemberData(nameof(Disposiciones))]
    public void Arrange_AplicadoDosVeces_NoCambiaNadaLaSegunda(LayoutKind disposicion)
    {
        var prueba = MapaDePrueba.Aleatorio(11, disposicion, nodos: 70, conRamasPropias: true);

        prueba.Aplicar(MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe, balance: true));
        var despues = prueba.Mapa.Nodes.ToDictionary(n => n.Id, n => n.Position);
        var otraVez = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        foreach (var (id, posicion) in otraVez)
        {
            Assert.Equal(despues[id].X, posicion.X, 6);
            Assert.Equal(despues[id].Y, posicion.Y, 6);
        }
    }

    [Theory]
    [MemberData(nameof(Disposiciones))]
    public void Arrange_ElNodoCentralNoSeMueveYTodosLosNodosTienenPosicion(LayoutKind disposicion)
    {
        var prueba = MapaDePrueba.Aleatorio(3, disposicion);
        var central = prueba.Mapa.Root.Position;

        var posiciones = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        Assert.Equal(central, posiciones[prueba.Mapa.Root.Id]);
        Assert.Equal(prueba.Mapa.Nodes.Count, posiciones.Count);
    }

    [Fact]
    public void Arrange_Libre_NoMueveNingunNodo()
    {
        var prueba = MapaDePrueba.Aleatorio(5, LayoutKind.Free);

        var posiciones = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe, balance: true);

        Assert.All(prueba.Mapa.Nodes, n => Assert.Equal(n.Position, posiciones[n.Id]));
        Assert.False(MapLayout.HasAutomaticLayout(prueba.Mapa));
    }

    [Fact]
    public void Arrange_LibreConUnaRamaAutomatica_SoloColocaEsaRama()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Free, """
            Central
              A
                A1
                A2
              B
                B1
            """);
        var a = prueba.Nodo("A");
        new SetBranchLayoutCommand(prueba.Mapa, [a.Id], LayoutKind.VerticalTree).Execute();

        var posiciones = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        Assert.True(MapLayout.HasAutomaticLayout(prueba.Mapa));
        foreach (var fijo in new[] { "Central", "A", "B", "B1" })
        {
            Assert.Equal(prueba.Nodo(fijo).Position, posiciones[prueba.Nodo(fijo).Id]);
        }

        var rectA = prueba.Rect(posiciones, a);
        Assert.Equal(rectA.Bottom + LayoutSettings.DefaultVerticalSpacing, posiciones[prueba.Nodo("A1").Id].Y, 6);
        Assert.Equal(rectA.Bottom + LayoutSettings.DefaultVerticalSpacing, posiciones[prueba.Nodo("A2").Id].Y, 6);
    }

    [Fact]
    public void Arrange_RamaPlegada_LosOcultosNoOcupanSitioYSeMuevenConSuNodo()
    {
        // B tiene un hijo al mismo nivel que los de A: con A desplegado, B tiene que bajar para no tocarlos.
        const string Arbol = """
            Central
              A
                A1
                A2
                A3
              B
                B1
            """;
        var desplegado = MapaDePrueba.Desde(LayoutKind.HorizontalTree, Arbol);
        var plegado = MapaDePrueba.Desde(LayoutKind.HorizontalTree, Arbol);
        var a = plegado.Nodo("A");
        new SetCollapsedCommand(plegado.Mapa, [a.Id], collapsed: true).Execute();

        var conTodos = MapLayout.Arrange(desplegado.Mapa, desplegado.TamanoDe);
        var conPlegado = MapLayout.Arrange(plegado.Mapa, plegado.TamanoDe);

        // Plegado, A y B quedan uno junto al otro.
        var altoPlegado = plegado.Rect(conPlegado, plegado.Nodo("B")).Bottom - plegado.Rect(conPlegado, a).Top;
        var altoDesplegado = desplegado.Rect(conTodos, desplegado.Nodo("B")).Bottom - desplegado.Rect(conTodos, desplegado.Nodo("A")).Top;
        Assert.Equal(40 + LayoutSettings.DefaultVerticalSpacing + 40, altoPlegado, 6);
        Assert.True(altoDesplegado > altoPlegado);

        // Los ocultos se desplazan lo mismo que A.
        var dx = conPlegado[a.Id].X - a.Position.X;
        var dy = conPlegado[a.Id].Y - a.Position.Y;
        var a1 = plegado.Nodo("A1");
        Assert.Equal(a1.Position.Offset(dx, dy), conPlegado[a1.Id]);
    }

    [Fact]
    public void ArrangeBranch_SoloDevuelveLaRamaYSuNodoNoSeMueve()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Free, """
            Central
              A
                A1
                  A1a
                A2
              B
            """);
        var a = prueba.Nodo("A");
        new SetBranchLayoutCommand(prueba.Mapa, [a.Id], LayoutKind.OrgChart).Execute();

        var posiciones = MapLayout.ArrangeBranch(prueba.Mapa, a.Id, prueba.TamanoDe);

        Assert.Equal(["A", "A1", "A1a", "A2"], posiciones.Keys.Select(id => prueba.Mapa.GetNode(id).Text).Order());
        Assert.Equal(a.Position, posiciones[a.Id]);
        var rectA = prueba.Rect(posiciones, a);
        Assert.Equal(rectA.Bottom + LayoutSettings.DefaultVerticalSpacing, posiciones[prueba.Nodo("A1").Id].Y, 6);
        Assert.Equal(posiciones[prueba.Nodo("A1").Id].Y, posiciones[prueba.Nodo("A2").Id].Y, 6);
    }

    [Fact]
    public void Arrange_NodoLibre_SeQuedaDondeEstaYSusHijosSeColocan()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.VerticalTree, """
            Central
              A
            """);
        var libre = new AddFloatingNodeCommand(prueba.Mapa, "Libre", new Point2D(900, 900));
        libre.Execute();
        var hijo = new AddChildNodeCommand(prueba.Mapa, libre.CreatedNode!.Id, "Hijo", new Point2D(-50, -50));
        hijo.Execute();
        Size2D Tamano(Node n) => n.Text is "Libre" or "Hijo" ? new Size2D(80, 30) : prueba.TamanoDe(n);

        var posiciones = MapLayout.Arrange(prueba.Mapa, Tamano);

        Assert.Equal(new Point2D(900, 900), posiciones[libre.CreatedNode.Id]);
        Assert.Equal(new Point2D(900, 930 + LayoutSettings.DefaultVerticalSpacing), posiciones[hijo.CreatedNode!.Id]);
    }

    [Fact]
    public void Arrange_SeparacionesDelMapa_SeRespetan()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.VerticalTree, """
            Central
              A
              B
            """);
        new SetLayoutSettingsCommand(prueba.Mapa, prueba.Mapa.Layout with { HorizontalSpacing = 33, VerticalSpacing = 77 }).Execute();

        var posiciones = MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe);

        var a = prueba.Rect(posiciones, prueba.Nodo("A"));
        var b = prueba.Rect(posiciones, prueba.Nodo("B"));
        Assert.Equal(40 + 77, a.Top, 6);
        Assert.Equal(33, b.Left - a.Right, 6);
    }

    [Fact]
    public void GetAlgorithm_HayUnoPorCadaDisposicion()
    {
        foreach (var disposicion in Enum.GetValues<LayoutKind>())
        {
            Assert.Equal(disposicion, MapLayout.GetAlgorithm(disposicion).Kind);
        }

        Assert.Equal(Enum.GetValues<LayoutKind>().Length, MapLayout.Algorithms.Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => MapLayout.GetAlgorithm((LayoutKind)99));
    }
}
