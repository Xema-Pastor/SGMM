using SGMM.Core.Commands;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class AddFreeConnectorCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_DosNodos_CreaUnaConexionLibre()
    {
        var comando = new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A1a.Id, _arbol.B.Id);

        _historial.Execute(comando);

        var conector = comando.CreatedConnector!;
        Assert.False(conector.IsHierarchical);
        Assert.Equal(_arbol.A1a.Id, conector.SourceId);
        Assert.Equal(_arbol.B.Id, conector.TargetId);
        Assert.Equal(BuiltInStyleIds.FreeConnector, conector.ConnectorTypeId);
        Assert.Contains(conector, _arbol.Mapa.Connectors);
    }

    [Fact]
    public void Undo_TrasConectar_DejaElMapaExactamenteComoEstaba()
    {
        _arbol.Mapa.AddConnector(_arbol.A.Id, _arbol.B.Id);
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Execute(new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A1a.Id, _arbol.B.Id));
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Redo_TrasDeshacer_RecuperaElMismoConectorEnLaMismaPosicion()
    {
        var comando = new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A1a.Id, _arbol.B.Id);
        _historial.Execute(comando);
        _historial.Execute(new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A.Id, _arbol.B.Id));
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        var conector = comando.CreatedConnector!;

        _historial.Undo();
        _historial.Undo();
        _historial.Redo();
        _historial.Redo();

        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        Assert.Same(conector, _arbol.Mapa.FindConnector(conector.Id));
    }

    [Fact]
    public void Constructor_MismoNodo_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => new AddFreeConnectorCommand(_arbol.Mapa, _arbol.B.Id, _arbol.B.Id));
    }

    [Fact]
    public void Constructor_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new AddFreeConnectorCommand(_arbol.Mapa, _arbol.B.Id, Guid.NewGuid()));
    }

    [Fact]
    public void Exists_ConexionEnCualquierSentido_DevuelveVerdadero()
    {
        _arbol.Mapa.AddConnector(_arbol.A1.Id, _arbol.B.Id);

        Assert.True(AddFreeConnectorCommand.Exists(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id));
        Assert.True(AddFreeConnectorCommand.Exists(_arbol.Mapa, _arbol.B.Id, _arbol.A1.Id));
        Assert.False(AddFreeConnectorCommand.Exists(_arbol.Mapa, _arbol.A1.Id, _arbol.A1a.Id));
    }

    [Fact]
    public void Exists_SoloHayRama_DevuelveFalso()
    {
        Assert.False(AddFreeConnectorCommand.Exists(_arbol.Mapa, _arbol.A.Id, _arbol.A1.Id));
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A.Id, _arbol.B.Id).Undo);
    }

    [Fact]
    public void Redo_ElNodoDeDestinoYaNoExiste_LanzaExcepcion()
    {
        var comando = new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A.Id, _arbol.B.Id);
        comando.Execute();
        comando.Undo();
        _arbol.Mapa.RemoveNode(_arbol.B.Id);

        Assert.Throws<InvalidOperationException>(comando.Execute);
    }

    [Fact]
    public void Description_EsConectarNodos()
    {
        Assert.Equal("Conectar nodos", new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A.Id, _arbol.B.Id).Description);
    }
}
