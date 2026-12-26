using SGMM.Core.Commands;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class ReparentNodeCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_CambioDeNivel_LosTiposDeNivelPasanAlDelNuevoNivel()
    {
        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.Central.Id));
        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.B.Id, _arbol.A2.Id));

        Assert.Equal(BuiltInStyleIds.MainNode, _arbol.A1.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.A1a.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.B.NodeTypeId);

        _historial.Undo();
        _historial.Undo();
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.A1.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.MainNode, _arbol.B.NodeTypeId);
    }

    [Fact]
    public void Execute_RamaDeOtroTipo_ConservaElTipoDeLaRama()
    {
        var rama = _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id)!;
        rama.ConnectorTypeId = BuiltInStyleIds.FreeConnector;

        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id));

        Assert.Equal(BuiltInStyleIds.FreeConnector, _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id)!.ConnectorTypeId);
    }

    [Fact]
    public void Execute_TipoQueNoEsDeNivel_LoConserva()
    {
        _arbol.A1.NodeTypeId = BuiltInStyleIds.CentralNode;
        _arbol.A2.NodeTypeId = BuiltInStyleIds.PlainTextNode;

        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.Central.Id));
        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A2.Id, _arbol.Central.Id));

        Assert.Equal(BuiltInStyleIds.CentralNode, _arbol.A1.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, _arbol.A2.NodeTypeId);
    }

    [Fact]
    public void Execute_OtroPadre_ColgaElNodoConSuSubarbolYMueveSuRama()
    {
        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id));

        Assert.Equal(_arbol.B.Id, _arbol.A1.ParentId);
        Assert.Equal(["A1"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.B.Id)));
        Assert.Equal(["A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
        Assert.Equal(["A1a"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A1.Id)));
        Assert.Equal(_arbol.B.Id, _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id)!.SourceId);
    }

    [Fact]
    public void Undo_TrasReconectar_DejaElMapaExactamenteComoEstaba()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id));
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.Equal(["A1", "A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
    }

    [Fact]
    public void Redo_TrasDeshacer_VuelveAlEstadoReconectado()
    {
        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A2.Id, _arbol.Central.Id, index: 1));
        var despues = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Undo();
        _historial.Redo();

        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        Assert.Equal(["A", "A2", "B"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.Central.Id)));
    }

    [Fact]
    public void Execute_MismoPadreOtraPosicion_ReordenaYAlDeshacerRecuperaElOrden()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.A.Id, index: 1));
        Assert.Equal(["A2", "A1"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    [Fact]
    public void Constructor_NuevoPadreEsDescendiente_LanzaExcepcionPorCiclo()
    {
        Assert.Throws<InvalidOperationException>(() => new ReparentNodeCommand(_arbol.Mapa, _arbol.A.Id, _arbol.A1a.Id));
    }

    [Fact]
    public void Constructor_NuevoPadreEsElPropioNodo_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => new ReparentNodeCommand(_arbol.Mapa, _arbol.B.Id, _arbol.B.Id));
    }

    [Fact]
    public void Constructor_NodoCentral_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => new ReparentNodeCommand(_arbol.Mapa, _arbol.Central.Id, _arbol.B.Id));
    }

    [Fact]
    public void Constructor_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new ReparentNodeCommand(_arbol.Mapa, Guid.NewGuid(), _arbol.B.Id));
        Assert.Throws<KeyNotFoundException>(() => new ReparentNodeCommand(_arbol.Mapa, _arbol.B.Id, Guid.NewGuid()));
    }

    [Fact]
    public void Execute_IndiceFueraDeRango_LanzaExcepcionYNoCambiaNada()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _historial.Execute(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id, index: 3)));

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id).Undo);
    }

    [Fact]
    public void Description_EsReconectarNodo()
    {
        Assert.Equal("Reconectar nodo", new ReparentNodeCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id).Description);
    }
}
