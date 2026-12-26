using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class MoveNodesCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    public MoveNodesCommandTests()
    {
        // Posiciones de partida distintas para detectar cualquier mezcla.
        var x = 0;
        foreach (var nodo in _arbol.Mapa.Nodes)
        {
            nodo.Position = new Point2D(x, x * 2);
            x += 10;
        }
    }

    [Fact]
    public void Execute_PosicionesNuevas_SoloMueveLosNodosIndicados()
    {
        var a1a = _arbol.A1a.Position;

        _historial.Execute(new MoveNodesCommand(_arbol.Mapa, new Dictionary<Guid, Point2D>
        {
            [_arbol.A1.Id] = new Point2D(500, 600),
        }));

        Assert.Equal(new Point2D(500, 600), _arbol.A1.Position);
        Assert.Equal(a1a, _arbol.A1a.Position);
    }

    [Fact]
    public void WithDescendants_MueveElNodoYTodoSuSubarbolLaMismaDistancia()
    {
        var originales = _arbol.Mapa.Nodes.ToDictionary(n => n.Id, n => n.Position);

        _historial.Execute(MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.A.Id], 15, -7));

        foreach (var nodo in new[] { _arbol.A, _arbol.A1, _arbol.A1a, _arbol.A2 })
        {
            Assert.Equal(originales[nodo.Id].Offset(15, -7), nodo.Position);
        }

        Assert.Equal(originales[_arbol.B.Id], _arbol.B.Position);
        Assert.Equal(originales[_arbol.Central.Id], _arbol.Central.Position);
    }

    [Fact]
    public void WithDescendants_SeleccionConAntepasadoYDescendiente_MueveCadaNodoUnaSolaVez()
    {
        var a1a = _arbol.A1a.Position;

        _historial.Execute(MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.A1a.Id, _arbol.A.Id, _arbol.A1.Id], 10, 10));

        Assert.Equal(a1a.Offset(10, 10), _arbol.A1a.Position);
    }

    [Fact]
    public void CollectWithDescendants_DevuelveNodosSinRepetir()
    {
        var ids = MoveNodesCommand.CollectWithDescendants(_arbol.Mapa, [_arbol.A1.Id, _arbol.A.Id, _arbol.A1.Id]);

        Assert.Equal([_arbol.A1.Id, _arbol.A1a.Id, _arbol.A.Id, _arbol.A2.Id], ids);
    }

    [Fact]
    public void ExecuteUndoRedo_DejaElMapaEnCadaEstadoExacto()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], -3.5, 8.25));
        var despues = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));

        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Constructor_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => MoveNodesCommand.WithDescendants(_arbol.Mapa, [Guid.NewGuid()], 1, 1));
    }

    [Fact]
    public void WithDescendantsAndConnectors_ConexionConLosDosExtremosMovidos_DesplazaSusPuntosDeControl()
    {
        var dentro = _arbol.Mapa.AddConnector(_arbol.A1a.Id, _arbol.A2.Id);
        dentro.ControlPointList.Add(new Point2D(5, 5));
        var haciaFuera = _arbol.Mapa.AddConnector(_arbol.A1.Id, _arbol.B.Id);
        haciaFuera.ControlPointList.Add(new Point2D(7, 7));
        var rama = _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id)!;
        rama.ControlPointList.Add(new Point2D(1, 1));

        _historial.Execute(MoveNodesCommand.WithDescendantsAndConnectors(_arbol.Mapa, [_arbol.A.Id], 10, -20));

        Assert.Equal([new Point2D(15, -15)], dentro.ControlPoints);
        Assert.Equal([new Point2D(11, -19)], rama.ControlPoints);
        Assert.Equal([new Point2D(7, 7)], haciaFuera.ControlPoints);
        Assert.Equal("Mover nodos", _historial.UndoDescription);
    }

    [Fact]
    public void WithDescendantsAndConnectors_UndoRedo_DejaElMapaEnCadaEstadoExacto()
    {
        _arbol.Mapa.AddConnector(_arbol.A1a.Id, _arbol.A2.Id).ControlPointList.Add(new Point2D(5, 5));
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(MoveNodesCommand.WithDescendantsAndConnectors(_arbol.Mapa, [_arbol.A.Id], 3, 4));
        var despues = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void WithDescendantsAndConnectors_SinConectoresQueMover_EsUnMovimientoNormal()
    {
        Assert.IsType<MoveNodesCommand>(MoveNodesCommand.WithDescendantsAndConnectors(_arbol.Mapa, [_arbol.A.Id], 3, 4));
        _arbol.Mapa.AddConnector(_arbol.A1a.Id, _arbol.A2.Id).ControlPointList.Add(new Point2D(5, 5));
        Assert.IsType<MoveNodesCommand>(MoveNodesCommand.WithDescendantsAndConnectors(_arbol.Mapa, [_arbol.A.Id], 0, 0));
    }

    [Fact]
    public void Description_UnoOVarios_UsaSingularOPlural()
    {
        Assert.Equal("Mover nodo", MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.B.Id], 1, 1).Description);
        Assert.Equal("Mover nodos", MoveNodesCommand.WithDescendants(_arbol.Mapa, [_arbol.A.Id], 1, 1).Description);
    }
}
