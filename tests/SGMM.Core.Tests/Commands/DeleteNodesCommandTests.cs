using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class DeleteNodesCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    /// <summary>
    /// Añade al árbol conexiones libres, enlaces y grupos intercalados, para comprobar que deshacer
    /// recupera también el orden de las listas.
    /// </summary>
    private void AnadirRelaciones()
    {
        var mapa = _arbol.Mapa;
        mapa.AddConnector(_arbol.B.Id, _arbol.Central.Id);
        mapa.AddConnector(_arbol.B.Id, _arbol.A1a.Id);
        mapa.AddConnector(_arbol.Central.Id, _arbol.B.Id);
        mapa.AddConnector(_arbol.A2.Id, _arbol.B.Id);
        mapa.AddLink(_arbol.B.Id, LinkRef.ToNode(_arbol.A1.Id));
        mapa.AddLink(_arbol.B.Id, LinkRef.ToNode(_arbol.Central.Id));
        mapa.AddLink(_arbol.B.Id, LinkRef.ToNode(_arbol.A2.Id));
        mapa.AddLink(_arbol.Central.Id, LinkRef.ToNode(_arbol.A.Id));
        mapa.AddLink(_arbol.A1.Id, LinkRef.ToNode(_arbol.B.Id));
        mapa.AddGroup([_arbol.B.Id]);
        mapa.AddGroup([_arbol.A1.Id, _arbol.A1a.Id]);
        mapa.AddGroup([_arbol.A2.Id, _arbol.B.Id, _arbol.A1.Id]);
        mapa.AddGroup([_arbol.Central.Id]);
    }

    [Fact]
    public void Execute_Nodo_LoBorraConSusDescendientes()
    {
        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.A.Id]));

        Assert.Equal(["B", "Central"], ArbolDePrueba.Textos(_arbol.Mapa.Nodes).Order(StringComparer.Ordinal));
        Assert.False(_arbol.Mapa.ContainsNode(_arbol.A1a.Id));
    }

    [Fact]
    public void Undo_ConConexionesEnlacesYGrupos_DejaElMapaExactamenteComoEstaba()
    {
        AnadirRelaciones();
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.A.Id]));
        Assert.NotEqual(antes, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Undo_HojaEnMedioDeSusHermanos_VuelveASuPosicion()
    {
        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.A1.Id]));
        _historial.Undo();

        Assert.Equal(["A1", "A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
        Assert.Equal(["A1a"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A1.Id)));
    }

    [Fact]
    public void Redo_TrasDeshacer_BorraLosMismosObjetos()
    {
        AnadirRelaciones();
        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.A.Id]));
        var despues = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Undo();
        Assert.Same(_arbol.A1a, _arbol.Mapa.GetNode(_arbol.A1a.Id));
        _historial.Redo();

        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void UndoRedo_VariosCiclos_ElEstadoAlternaSinDerivar()
    {
        AnadirRelaciones();
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.A1.Id, _arbol.B.Id]));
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
    public void Execute_VariosNodos_EsUnSoloPasoDeDeshacer()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Execute(new DeleteNodesCommand(_arbol.Mapa, [_arbol.A2.Id, _arbol.B.Id, _arbol.A1a.Id]));
        Assert.Equal(3, _arbol.Mapa.Nodes.Count);
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
    }

    [Fact]
    public void Constructor_NodoYSuDescendiente_SoloBorraElAntepasado()
    {
        var comando = new DeleteNodesCommand(_arbol.Mapa, [_arbol.A1a.Id, _arbol.A.Id, _arbol.A1.Id]);

        Assert.Equal([_arbol.A.Id], comando.NodeIds);
        Assert.Equal(4, comando.NodeCount);
    }

    [Fact]
    public void Constructor_IncluyeElCentral_LoIgnora()
    {
        var comando = new DeleteNodesCommand(_arbol.Mapa, [_arbol.Central.Id, _arbol.B.Id]);

        Assert.Equal([_arbol.B.Id], comando.NodeIds);
    }

    [Fact]
    public void Constructor_SoloElCentral_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new DeleteNodesCommand(_arbol.Mapa, [_arbol.Central.Id]));
    }

    [Fact]
    public void Constructor_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new DeleteNodesCommand(_arbol.Mapa, [Guid.NewGuid()]));
    }

    [Fact]
    public void CountAffected_CuentaDescendientesSinRepetirNiContarElCentral()
    {
        Assert.Equal(5, DeleteNodesCommand.CountAffected(_arbol.Mapa, [_arbol.Central.Id, _arbol.A.Id, _arbol.A1.Id, _arbol.B.Id]));
        Assert.Equal(0, DeleteNodesCommand.CountAffected(_arbol.Mapa, [_arbol.Central.Id]));
    }

    [Fact]
    public void Description_SegunElNumeroDeNodos()
    {
        Assert.Equal("Borrar nodo", new DeleteNodesCommand(_arbol.Mapa, [_arbol.B.Id]).Description);
        Assert.Equal("Borrar nodos", new DeleteNodesCommand(_arbol.Mapa, [_arbol.A1.Id]).Description);
    }

    [Fact]
    public void Execute_NodoYaBorrado_LanzaExcepcionYNoCambiaNada()
    {
        var comando = new DeleteNodesCommand(_arbol.Mapa, [_arbol.A2.Id, _arbol.B.Id]);
        _arbol.Mapa.RemoveNode(_arbol.B.Id);
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        Assert.Throws<KeyNotFoundException>(() => _historial.Execute(comando));

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new DeleteNodesCommand(_arbol.Mapa, [_arbol.B.Id]).Undo);
    }

    [Fact]
    public void Undo_ElPadreSeBorroDespues_LanzaExcepcionSinCambiarNada()
    {
        var comando = new DeleteNodesCommand(_arbol.Mapa, [_arbol.A1.Id]);
        comando.Execute();
        _arbol.Mapa.RemoveNode(_arbol.A.Id);
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        Assert.Throws<InvalidOperationException>(comando.Undo);

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }
}
