using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Layout.Tests.Disposiciones;

/// <summary>Posición entre los hermanos de un nodo que se arrastra y se suelta.</summary>
public class ReordenarTests
{
    private static MapaDePrueba Colocado(LayoutKind disposicion, string arbol)
    {
        var prueba = MapaDePrueba.Desde(disposicion, arbol);
        prueba.Aplicar(MapLayout.Arrange(prueba.Mapa, prueba.TamanoDe, balance: true));
        return prueba;
    }

    private static Point2D Centro(MapaDePrueba prueba, string texto) =>
        new Rect2D(prueba.Nodo(texto).Position, prueba.TamanoDe(prueba.Nodo(texto))).Center;

    private const string Tres = """
        Central
          A
          B
          C
        """;

    [Fact]
    public void ArbolVertical_SoltarEntreDosHermanos_QuedaEntreEllos()
    {
        var prueba = Colocado(LayoutKind.VerticalTree, Tres);
        var entreByC = new Point2D((Centro(prueba, "B").X + Centro(prueba, "C").X) / 2, Centro(prueba, "B").Y);

        // Sin contar A, sus hermanos son [B, C]: entre ellos es la posición 1.
        Assert.Equal(1, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("A").Id, entreByC, prueba.TamanoDe));
        Assert.Equal(0, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("C").Id, new Point2D(-1000, 0), prueba.TamanoDe));
    }

    [Fact]
    public void ArbolHorizontal_SeOrdenaDeArribaAbajo()
    {
        var prueba = Colocado(LayoutKind.HorizontalTree, Tres);

        Assert.Equal(2, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("A").Id, Centro(prueba, "C").Offset(0, 1), prueba.TamanoDe));
        Assert.Equal(0, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("C").Id, Centro(prueba, "A").Offset(0, -1), prueba.TamanoDe));
    }

    [Fact]
    public void MapaMental_SoltarEnElOtroLado_SeColocaEntreLosDeEseLado()
    {
        var prueba = Colocado(LayoutKind.MindMap, """
            Central
              A
              B
              C
              D
            """);
        // A y B a la derecha; C y D a la izquierda. Se suelta A a la izquierda, entre C y D.
        var entreCyD = new Point2D(Centro(prueba, "C").X, (Centro(prueba, "C").Y + Centro(prueba, "D").Y) / 2);

        // Sin contar A, los hermanos son [B, C, D]: después de C es la posición 2.
        Assert.Equal(2, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("A").Id, entreCyD, prueba.TamanoDe));
        // Encima de todo el lado izquierdo: antes de C.
        Assert.Equal(1, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("A").Id, Centro(prueba, "C").Offset(0, -500), prueba.TamanoDe));
    }

    [Fact]
    public void Radial_SeOrdenaEnElSentidoDeLasAgujasDelReloj()
    {
        var prueba = Colocado(LayoutKind.Radial, """
            Central
              A
              B
              C
              D
            """);
        var central = Centro(prueba, "Central");
        // Arriba está A; B a la derecha, C abajo y D a la izquierda. Se suelta D entre A y B (arriba a la derecha).
        var arribaDerecha = new Point2D(central.X + 200, central.Y - 200);

        Assert.Equal(1, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("D").Id, arribaDerecha, prueba.TamanoDe));
    }

    [Fact]
    public void EspinaDePez_SeOrdenaPorLaDistanciaALaCabeza()
    {
        var prueba = Colocado(LayoutKind.Fishbone, Tres);
        var lejos = new Point2D(Centro(prueba, "C").X - 500, Centro(prueba, "C").Y);

        Assert.Equal(2, MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("A").Id, lejos, prueba.TamanoDe));
    }

    [Fact]
    public void Libre_OSinPadre_NoHayReordenacion()
    {
        var prueba = MapaDePrueba.Desde(LayoutKind.Free, Tres);

        Assert.Null(MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Nodo("A").Id, default, prueba.TamanoDe));
        prueba.CambiarDisposicion(LayoutKind.VerticalTree);
        Assert.Null(MapLayout.SiblingIndexForDrop(prueba.Mapa, prueba.Mapa.Root.Id, default, prueba.TamanoDe));
    }
}
