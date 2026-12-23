using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout.Tests;

/// <summary>
/// Mapa de prueba (todos los nodos miden 100 × 40):
/// <code>
///             D1 (-400, -60)                              R1 (300, -100) ── R1a (500, -120)
///  D (-200, 0) ─┤                 Central (0, 0)  ─┬─    R2 (300,    0)
///             D2 (-400,  60)                       └─    R3 (300,  100) ── R3a (500,  100)
/// </code>
/// </summary>
public class NodeNavigationTests
{
    private static readonly Size2D Tamano = new(100, 40);

    private readonly MindMap _mapa = MindMap.Create("Central", "Pruebas");
    private readonly UndoRedoStack _historial = new();
    private readonly Node _r1;
    private readonly Node _r1a;
    private readonly Node _r2;
    private readonly Node _r3;
    private readonly Node _r3a;
    private readonly Node _d;
    private readonly Node _d1;
    private readonly Node _d2;

    public NodeNavigationTests()
    {
        _r1 = Hijo(_mapa.Root, 300, -100);
        _r1a = Hijo(_r1, 500, -120);
        _r2 = Hijo(_mapa.Root, 300, 0);
        _r3 = Hijo(_mapa.Root, 300, 100);
        _r3a = Hijo(_r3, 500, 100);
        _d = Hijo(_mapa.Root, -200, 0);
        _d1 = Hijo(_d, -400, -60);
        _d2 = Hijo(_d, -400, 60);
    }

    private Node Hijo(Node padre, double x, double y)
    {
        var comando = new AddChildNodeCommand(_mapa, padre.Id, "n", new Point2D(x, y));
        _historial.Execute(comando);
        return comando.CreatedNode!;
    }

    private Guid? Ir(Node desde, NavigationDirection direccion) =>
        NodeNavigation.Find(_mapa, desde.Id, direccion, _ => Tamano);

    [Fact]
    public void Find_DesdeElCentral_BajaAlHijoMasCercanoDelLadoPedido()
    {
        Assert.Equal(_r2.Id, Ir(_mapa.Root, NavigationDirection.Right));
        Assert.Equal(_d.Id, Ir(_mapa.Root, NavigationDirection.Left));
    }

    [Fact]
    public void Find_HaciaFuera_BajaAlHijoYHaciaDentro_SubeAlPadre()
    {
        Assert.Equal(_r1a.Id, Ir(_r1, NavigationDirection.Right));
        Assert.Equal(_mapa.Root.Id, Ir(_r1, NavigationDirection.Left));
        Assert.Equal(_d1.Id, Ir(_d, NavigationDirection.Left));
        Assert.Equal(_mapa.Root.Id, Ir(_d, NavigationDirection.Right));
        Assert.Equal(_d.Id, Ir(_d2, NavigationDirection.Right));
    }

    [Fact]
    public void Find_HojaHaciaFuera_NoHayDestino()
    {
        Assert.Null(Ir(_r2, NavigationDirection.Right));
        Assert.Null(Ir(_d1, NavigationDirection.Left));
    }

    [Fact]
    public void Find_ArribaYAbajo_PasaAlHermanoMasCercanoDelMismoLado()
    {
        Assert.Equal(_r1.Id, Ir(_r2, NavigationDirection.Up));
        Assert.Equal(_r3.Id, Ir(_r2, NavigationDirection.Down));
        Assert.Equal(_d2.Id, Ir(_d1, NavigationDirection.Down));
    }

    [Fact]
    public void Find_SinHermanosEnEsaDireccion_BuscaElMasCercanoPorPosicion()
    {
        // R1a no tiene hermanos: abajo, el más cercano es R3a (mismo nivel), no R2 ni R3.
        Assert.Equal(_r3a.Id, Ir(_r1a, NavigationDirection.Down));

        // El central no tiene hermanos: arriba, el más cercano por posición.
        Assert.Equal(_r1.Id, Ir(_mapa.Root, NavigationDirection.Up));
    }

    [Fact]
    public void Find_SinNadaEnEsaDireccion_DevuelveNull()
    {
        Assert.Null(Ir(_r1a, NavigationDirection.Up));
    }

    [Fact]
    public void Find_RamaPlegada_NoEntraEnSusDescendientesNiLosCuenta()
    {
        _historial.Execute(new SetCollapsedCommand(_mapa, [_r3.Id], collapsed: true));

        Assert.Null(Ir(_r3, NavigationDirection.Right));

        // R3a queda oculto: abajo desde R1a se pasa al siguiente más cercano, R2.
        Assert.Equal(_r2.Id, Ir(_r1a, NavigationDirection.Down));
    }

    [Fact]
    public void Find_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => NodeNavigation.Find(_mapa, Guid.NewGuid(), NavigationDirection.Up, _ => Tamano));
    }
}
