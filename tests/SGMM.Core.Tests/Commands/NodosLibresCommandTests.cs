using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class NodosLibresCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private string Estado => EstadoDelMapa.De(_arbol.Mapa);

    [Fact]
    public void AddFloatingNode_ExecuteUndoRedo_MismoNodoYEstadoExacto()
    {
        var antes = Estado;
        var comando = new AddFloatingNodeCommand(_arbol.Mapa, "Nota", new Point2D(120, 80));

        _historial.Execute(comando);
        var nodo = comando.CreatedNode!;
        var despues = Estado;
        Assert.True(nodo.IsFloating);
        Assert.Equal(new Point2D(120, 80), nodo.Position);
        Assert.Equal(NodeKind.PlainText, nodo.Kind);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, nodo.NodeTypeId);
        Assert.Equal("Insertar texto", comando.Description);

        _historial.Undo();
        Assert.Equal(antes, Estado);

        _historial.Redo();
        Assert.Equal(despues, Estado);
        Assert.Same(nodo, _arbol.Mapa.GetNode(nodo.Id));
    }

    [Fact]
    public void AddFloatingNode_Estandar_TipoPrincipalYDescripcionPropia()
    {
        var comando = new AddFloatingNodeCommand(_arbol.Mapa, "Idea", new Point2D(0, 0), NodeKind.Standard);

        _historial.Execute(comando);

        Assert.Equal(BuiltInStyleIds.MainNode, comando.CreatedNode!.NodeTypeId);
        Assert.Equal("Insertar nodo libre", comando.Description);
    }

    [Fact]
    public void AddFloatingNode_UndoConHijosPosteriores_Lanza()
    {
        var comando = new AddFloatingNodeCommand(_arbol.Mapa, "Nota", new Point2D(0, 0), NodeKind.Standard);
        comando.Execute();
        _arbol.Mapa.AddChild(comando.CreatedNode!.Id, "Hijo");

        Assert.Throws<InvalidOperationException>(comando.Undo);
    }

    [Fact]
    public void Detach_ExecuteUndoRedo_EstadoExacto()
    {
        var antes = Estado;
        var comando = new DetachNodesCommand(_arbol.Mapa, [_arbol.A1.Id]);

        _historial.Execute(comando);
        var despues = Estado;
        Assert.True(_arbol.A1.IsFloating);
        Assert.Equal(_arbol.A1.Id, _arbol.A1a.ParentId);
        Assert.Null(_arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id));
        Assert.Equal("Desenlazar nodo", comando.Description);

        _historial.Undo();
        Assert.Equal(antes, Estado);

        _historial.Redo();
        Assert.Equal(despues, Estado);
    }

    [Fact]
    public void Detach_VariosConAntepasadoYCentral_SoloLosDeArriba()
    {
        var comando = new DetachNodesCommand(_arbol.Mapa, [_arbol.Central.Id, _arbol.A.Id, _arbol.A1.Id, _arbol.B.Id]);

        Assert.Equal([_arbol.A.Id, _arbol.B.Id], comando.NodeIds);
        var antes = Estado;
        _historial.Execute(comando);
        Assert.Equal(2, _arbol.Mapa.FloatingNodes.Count);
        Assert.Equal(_arbol.A.Id, _arbol.A1.ParentId);
        Assert.Equal("Desenlazar nodos", comando.Description);

        _historial.Undo();
        Assert.Equal(antes, Estado);
    }

    [Fact]
    public void Detach_TipoDeNivel_PasaAPrincipalYAlDeshacerVuelve()
    {
        _historial.Execute(new DetachNodesCommand(_arbol.Mapa, [_arbol.A1.Id]));

        Assert.Equal(BuiltInStyleIds.MainNode, _arbol.A1.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.A1a.NodeTypeId);

        _historial.Undo();
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.A1.NodeTypeId);
    }

    [Fact]
    public void Detach_SoloCentralONodosLibres_LanzaYCanDetachFalso()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre");

        Assert.False(DetachNodesCommand.CanDetach(_arbol.Mapa, [_arbol.Central.Id, libre.Id]));
        Assert.True(DetachNodesCommand.CanDetach(_arbol.Mapa, [libre.Id, _arbol.B.Id]));
        Assert.Throws<ArgumentException>(() => new DetachNodesCommand(_arbol.Mapa, [_arbol.Central.Id, libre.Id]));
    }

    [Fact]
    public void Reparent_NodoLibre_LoEnlazaConRamaNuevaYUndoRedoExactos()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre", NodeKind.Standard);
        _arbol.Mapa.AddFloatingNode("Otro");
        var antes = Estado;
        var comando = new ReparentNodeCommand(_arbol.Mapa, libre.Id, _arbol.B.Id);

        _historial.Execute(comando);
        var despues = Estado;
        var rama = _arbol.Mapa.FindHierarchicalConnector(libre.Id);
        Assert.Equal(_arbol.B.Id, libre.ParentId);
        Assert.NotNull(rama);
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, rama.ConnectorTypeId);
        Assert.Equal(BuiltInStyleIds.SecondaryNode, libre.NodeTypeId);
        Assert.Single(_arbol.Mapa.FloatingNodes);

        _historial.Undo();
        Assert.Equal(antes, Estado);
        Assert.Equal(libre, _arbol.Mapa.FloatingNodes[0]);

        _historial.Redo();
        Assert.Equal(despues, Estado);
        Assert.Same(rama, _arbol.Mapa.FindHierarchicalConnector(libre.Id));
    }

    [Fact]
    public void Reparent_TextoLibre_RamaConElTipoDeLaDelPadreYConservaSuTipo()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre");
        _arbol.Mapa.FindHierarchicalConnector(_arbol.B.Id)!.ConnectorTypeId = BuiltInStyleIds.FreeConnector;

        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, libre.Id, _arbol.B.Id));

        // La rama nueva hereda el tipo de la rama del padre; un texto plano conserva su tipo.
        Assert.Equal(BuiltInStyleIds.FreeConnector, _arbol.Mapa.FindHierarchicalConnector(libre.Id)!.ConnectorTypeId);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, libre.NodeTypeId);
    }

    [Fact]
    public void Delete_NodoLibre_UndoRedoExactos()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre", NodeKind.Standard);
        _arbol.Mapa.AddChild(libre.Id, "Hijo");
        var antes = Estado;

        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [libre.Id]));
        var despues = Estado;
        Assert.Empty(_arbol.Mapa.FloatingNodes);

        _historial.Undo();
        Assert.Equal(antes, Estado);

        _historial.Redo();
        Assert.Equal(despues, Estado);
    }

    [Fact]
    public void Duplicate_NodoLibre_LaCopiaEsLibreJustoDespuesYUndoRedoExactos()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre", NodeKind.Standard);
        var otro = _arbol.Mapa.AddFloatingNode("Otro");
        _arbol.Mapa.AddChild(libre.Id, "Hijo");
        var antes = Estado;
        var comando = new DuplicateNodesCommand(_arbol.Mapa, [libre.Id], _ => (20, 20));

        _historial.Execute(comando);
        var despues = Estado;
        var copia = comando.Copies[0];
        Assert.True(copia.IsFloating);
        Assert.Equal([libre, copia, otro], _arbol.Mapa.FloatingNodes);
        Assert.Single(_arbol.Mapa.GetChildren(copia.Id));

        _historial.Undo();
        Assert.Equal(antes, Estado);

        _historial.Redo();
        Assert.Equal(despues, Estado);
    }

    [Fact]
    public void SetNodeKind_NodoLibre_UsaElTipoDeLosNodosLibres()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre");
        var antes = Estado;

        _historial.Execute(new SetNodeKindCommand(_arbol.Mapa, [libre.Id], NodeKind.Standard));
        Assert.Equal(BuiltInStyleIds.MainNode, libre.NodeTypeId);

        _historial.Undo();
        Assert.Equal(antes, Estado);
    }
}
