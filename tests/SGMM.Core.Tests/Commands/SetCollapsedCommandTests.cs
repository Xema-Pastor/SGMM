using SGMM.Core.Commands;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class SetCollapsedCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_Plegar_OcultaLosDescendientesPeroNoElNodo()
    {
        _historial.Execute(new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id], collapsed: true));

        Assert.True(_arbol.A.IsCollapsed);
        Assert.False(_arbol.Mapa.IsHidden(_arbol.A.Id));
        Assert.True(_arbol.Mapa.IsHidden(_arbol.A1.Id));
        Assert.True(_arbol.Mapa.IsHidden(_arbol.A1a.Id));
        Assert.True(_arbol.Mapa.IsHidden(_arbol.A2.Id));
        Assert.False(_arbol.Mapa.IsHidden(_arbol.B.Id));
    }

    [Fact]
    public void UndoRedo_VariosNodos_EsUnSoloPasoYElEstadoAlterna()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1.Id], collapsed: true));
        var despues = EstadoDelMapa.De(_arbol.Mapa);

        for (var i = 0; i < 2; i++)
        {
            _historial.Undo();
            Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
            Assert.False(_historial.CanUndo);
            _historial.Redo();
            Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        }
    }

    [Fact]
    public void Execute_Desplegar_VuelveAMostrarLosDescendientes()
    {
        _historial.Execute(new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id], collapsed: true));
        _historial.Execute(new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id], collapsed: false));

        Assert.False(_arbol.A.IsCollapsed);
        Assert.False(_arbol.Mapa.IsHidden(_arbol.A1a.Id));
    }

    [Fact]
    public void Constructor_IgnoraLasHojasYLosQueYaEstanEnEseEstado()
    {
        _arbol.A1.IsCollapsed = true;

        var comando = new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1.Id, _arbol.B.Id, _arbol.A.Id], collapsed: true);

        Assert.Equal([_arbol.A.Id], comando.NodeIds);
        Assert.Throws<ArgumentException>(() => new SetCollapsedCommand(_arbol.Mapa, [_arbol.B.Id], collapsed: true));
        Assert.Throws<ArgumentException>(() => new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id], collapsed: false));
    }

    [Fact]
    public void Constructor_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new SetCollapsedCommand(_arbol.Mapa, [Guid.NewGuid()], collapsed: true));
    }

    [Fact]
    public void WouldChange_SoloCuandoAlgunNodoCambia()
    {
        Assert.True(SetCollapsedCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], collapsed: true));
        Assert.False(SetCollapsedCommand.WouldChange(_arbol.Mapa, [_arbol.B.Id], collapsed: true));
        Assert.False(SetCollapsedCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], collapsed: false));
        Assert.False(SetCollapsedCommand.WouldChange(_arbol.Mapa, [Guid.NewGuid()], collapsed: true));
    }

    [Fact]
    public void ToggleTarget_PliegaSiAlgunoEstaDesplegadoYDespliegaSiTodosEstanPlegados()
    {
        Assert.Null(SetCollapsedCommand.ToggleTarget(_arbol.Mapa, [_arbol.B.Id, _arbol.A2.Id]));
        Assert.True(SetCollapsedCommand.ToggleTarget(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id]));

        _arbol.A.IsCollapsed = true;
        Assert.True(SetCollapsedCommand.ToggleTarget(_arbol.Mapa, [_arbol.A.Id, _arbol.A1.Id]));
        Assert.False(SetCollapsedCommand.ToggleTarget(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id]));
    }

    [Fact]
    public void Description_SegunElEstadoYElNumeroDeNodos()
    {
        Assert.Equal("Plegar rama", new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id], collapsed: true).Description);
        Assert.Equal("Plegar ramas", new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1.Id], collapsed: true).Description);
        _arbol.A.IsCollapsed = true;
        Assert.Equal("Desplegar rama", new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id], collapsed: false).Description);
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new SetCollapsedCommand(_arbol.Mapa, [_arbol.A.Id], collapsed: true).Undo);
    }

    [Fact]
    public void IsHidden_ElCentralNuncaEstaOculto()
    {
        _arbol.Central.IsCollapsed = true;

        Assert.False(_arbol.Mapa.IsHidden(_arbol.Central.Id));
        Assert.True(_arbol.Mapa.IsHidden(_arbol.B.Id));
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.IsHidden(Guid.NewGuid()));
    }
}
