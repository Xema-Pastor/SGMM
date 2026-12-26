using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout.Tests;

public class NewNodePlacementTests
{
    // Todos los nodos miden 100 × 40, salvo el central, que mide 200 × 60.
    private static readonly Size2D Normal = new(100, 40);
    private static readonly Size2D Central = new(200, 60);

    private readonly MindMap _mapa = MindMap.Create("Central", "Pruebas");

    private Size2D TamanoDe(Node nodo) => nodo.IsRoot ? Central : Normal;

    private Node Hijo(Node padre, double x, double y)
    {
        var comando = new AddChildNodeCommand(_mapa, padre.Id, "n", new Point2D(x, y));
        comando.Execute();
        return comando.CreatedNode!;
    }

    private Point2D Colocar(Node padre) => NewNodePlacement.ForChild(_mapa, padre.Id, Normal, TamanoDe);

    [Fact]
    public void ForChild_CentralSinHijos_LoColocaALaDerechaCentradoEnAltura()
    {
        var posicion = Colocar(_mapa.Root);

        Assert.Equal(new Point2D(200 + NewNodePlacement.HorizontalGap, 30 - 20), posicion);
    }

    [Fact]
    public void ForChild_ConHijos_LoColocaDebajoDelSubarbolMasBajo()
    {
        var a = Hijo(_mapa.Root, 300, -100);
        Hijo(a, 450, 200);       // nieto: su borde inferior (240) es el más bajo
        Hijo(_mapa.Root, 300, 0);

        var posicion = Colocar(_mapa.Root);

        Assert.Equal(240 + NewNodePlacement.VerticalGap, posicion.Y);
        Assert.Equal(200 + NewNodePlacement.HorizontalGap, posicion.X);
    }

    [Fact]
    public void ForChild_PadreALaIzquierdaDelCentral_LoColocaHaciaLaIzquierda()
    {
        var izquierda = Hijo(_mapa.Root, -300, 0);

        var posicion = Colocar(izquierda);

        Assert.Equal(-300 - NewNodePlacement.HorizontalGap - 100, posicion.X);
        Assert.Equal(0, posicion.Y);
    }

    [Fact]
    public void ForChild_CentralConHijosSoloALaIzquierda_NoLosTieneEnCuenta()
    {
        Hijo(_mapa.Root, -300, 500);

        var posicion = Colocar(_mapa.Root);

        Assert.Equal(10, posicion.Y);
    }

    [Fact]
    public void ForChild_CentralHaciaLaIzquierda_LoColocaALaIzquierdaDebajoDeLosHijosDeEseLado()
    {
        Hijo(_mapa.Root, -300, 500);   // a la izquierda: su borde inferior es 540
        Hijo(_mapa.Root, 300, 900);    // a la derecha: no cuenta

        var posicion = NewNodePlacement.ForChild(_mapa, _mapa.Root.Id, Normal, TamanoDe, toRight: false);

        Assert.Equal(new Point2D(0 - NewNodePlacement.HorizontalGap - 100, 540 + NewNodePlacement.VerticalGap), posicion);
    }

    [Fact]
    public void ForChild_CentralHaciaLaDerecha_NoTieneEnCuentaLosHijosDeLaIzquierda()
    {
        Hijo(_mapa.Root, -300, 500);

        var posicion = NewNodePlacement.ForChild(_mapa, _mapa.Root.Id, Normal, TamanoDe, toRight: true);

        Assert.Equal(new Point2D(200 + NewNodePlacement.HorizontalGap, 10), posicion);
    }

    [Fact]
    public void ForChild_PadreALaDerecha_ColocaDebajoDeSusHijos()
    {
        var derecha = Hijo(_mapa.Root, 300, 0);
        Hijo(derecha, 460, -30);

        var posicion = Colocar(derecha);

        Assert.Equal(new Point2D(400 + NewNodePlacement.HorizontalGap, 10 + NewNodePlacement.VerticalGap), posicion);
    }

    [Fact]
    public void ForChild_PadreInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => NewNodePlacement.ForChild(_mapa, Guid.NewGuid(), Normal, TamanoDe));
    }
}
