using SGMM.Core.Commands;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class SetNodeTypeCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_VariosNodos_LesAsignaElTipoYConservaSusCambiosLocales()
    {
        var local = new NodeStyleOverride { IsBold = true };
        _arbol.A1.StyleOverride = local;

        _historial.Execute(new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A1.Id, _arbol.B.Id], BuiltInStyleIds.CentralNode));

        Assert.Equal(BuiltInStyleIds.CentralNode, _arbol.A1.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.CentralNode, _arbol.B.NodeTypeId);
        Assert.Same(local, _arbol.A1.StyleOverride);
    }

    [Fact]
    public void UndoRedo_VariosNodos_EsUnSoloPasoYElEstadoAlterna()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1a.Id, _arbol.Central.Id], BuiltInStyleIds.PlainTextNode));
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
    public void Constructor_IgnoraLosQueYaTienenEseTipo()
    {
        var comando = new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1.Id], BuiltInStyleIds.SecondaryNode);

        Assert.Equal([_arbol.A.Id], comando.NodeIds);
        Assert.Throws<ArgumentException>(() => new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A1.Id], BuiltInStyleIds.SecondaryNode));
    }

    [Fact]
    public void Constructor_TipoONodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A.Id], "no.existe"));
        Assert.Throws<KeyNotFoundException>(() => new SetNodeTypeCommand(_arbol.Mapa, [Guid.NewGuid()], BuiltInStyleIds.CentralNode));
    }

    [Fact]
    public void WouldChange_SoloSiElTipoExisteYAlgunNodoCambia()
    {
        Assert.True(SetNodeTypeCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], BuiltInStyleIds.SecondaryNode));
        Assert.False(SetNodeTypeCommand.WouldChange(_arbol.Mapa, [_arbol.A1.Id], BuiltInStyleIds.SecondaryNode));
        Assert.False(SetNodeTypeCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], "no.existe"));
        Assert.False(SetNodeTypeCommand.WouldChange(_arbol.Mapa, [], BuiltInStyleIds.SecondaryNode));
    }

    [Fact]
    public void Description_NombraElTipo()
    {
        Assert.Equal("Cambiar el tipo a «Central»", new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A.Id], BuiltInStyleIds.CentralNode).Description);
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A.Id], BuiltInStyleIds.CentralNode).Undo);
    }
}
