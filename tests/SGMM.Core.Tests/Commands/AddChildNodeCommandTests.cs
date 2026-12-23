using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class AddChildNodeCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_PadreExistente_CreaElHijoConSuRamaYSuPosicion()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "Nuevo", new Point2D(300, 40));

        _historial.Execute(comando);

        var nodo = comando.CreatedNode!;
        Assert.Equal("Nuevo", nodo.Text);
        Assert.Equal(new Point2D(300, 40), nodo.Position);
        Assert.Equal(_arbol.B.Id, nodo.ParentId);
        Assert.Equal(["Nuevo"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.B.Id)));
        Assert.Equal(_arbol.B.Id, _arbol.Mapa.FindHierarchicalConnector(nodo.Id)!.SourceId);
    }

    [Fact]
    public void Execute_ConIndice_LoInsertaEntreLosHermanos()
    {
        _historial.Execute(new AddChildNodeCommand(_arbol.Mapa, _arbol.A.Id, "Medio", Point2D.Origin, index: 1));

        Assert.Equal(["A1", "Medio", "A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
    }

    [Fact]
    public void Undo_TrasCrear_DejaElMapaExactamenteComoEstaba()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Execute(new AddChildNodeCommand(_arbol.Mapa, _arbol.A.Id, "Medio", new Point2D(1, 2), index: 1));
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Redo_TrasDeshacer_RecuperaElMismoNodoEnLaMismaPosicion()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.A.Id, "Medio", new Point2D(1, 2), index: 1);
        _historial.Execute(comando);
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        var nodo = comando.CreatedNode!;

        _historial.Undo();
        _historial.Redo();

        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        Assert.Same(nodo, _arbol.Mapa.GetNode(nodo.Id));
        Assert.Equal(["A1", "Medio", "A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
    }

    [Fact]
    public void UndoRedo_VariosCiclos_ElEstadoAlternaSinDerivar()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new AddChildNodeCommand(_arbol.Mapa, _arbol.Central.Id, "C", new Point2D(5, 5)));
        var despues = EstadoDelMapa.De(_arbol.Mapa);

        for (var i = 0; i < 3; i++)
        {
            _historial.Undo();
            Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
            _historial.Redo();
            Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        }
    }

    [Fact]
    public void Constructor_PadreInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new AddChildNodeCommand(_arbol.Mapa, Guid.NewGuid(), "x", Point2D.Origin));
    }

    [Fact]
    public void Execute_IndiceFueraDeRango_LanzaExcepcionYNoCambiaNada()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _historial.Execute(new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "x", Point2D.Origin, index: 5)));

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "x", Point2D.Origin);

        Assert.Throws<InvalidOperationException>(comando.Undo);
    }

    [Fact]
    public void Undo_ElNodoTieneHijosPosteriores_LanzaExcepcionSinCambiarNada()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "x", Point2D.Origin);
        comando.Execute();
        _arbol.Mapa.AddChild(comando.CreatedNode!.Id, "nieto");
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        Assert.Throws<InvalidOperationException>(comando.Undo);

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void ReattachLeaf_NodoQueYaEstaEnElMapa_LanzaExcepcion()
    {
        var rama = _arbol.Mapa.FindHierarchicalConnector(_arbol.B.Id)!;

        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.ReattachLeaf(_arbol.B, rama, 0));
    }

    [Fact]
    public void Description_EsInsertarNodo()
    {
        Assert.Equal("Insertar nodo", new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "x", Point2D.Origin).Description);
    }

    [Fact]
    public void Execute_NodoDeTextoSimple_UsaElEstiloDeTextoSimple()
    {
        var comando = new AddChildNodeCommand(_arbol.Mapa, _arbol.B.Id, "x", Point2D.Origin, kind: NodeKind.PlainText);

        comando.Execute();

        Assert.Equal(NodeKind.PlainText, comando.CreatedNode!.Kind);
    }
}
