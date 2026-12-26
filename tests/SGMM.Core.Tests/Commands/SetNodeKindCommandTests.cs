using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class SetNodeKindCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_ATextoSimple_CambiaLaClaseYElEstiloIntegrado()
    {
        _historial.Execute(new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id], NodeKind.PlainText));

        Assert.Equal(NodeKind.PlainText, _arbol.B.Kind);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, _arbol.B.NodeTypeId);
    }

    [Fact]
    public void Execute_EstiloPropioDeLaPaleta_LoConserva()
    {
        _arbol.B.NodeTypeId = BuiltInStyleIds.CentralNode;

        _historial.Execute(new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id], NodeKind.PlainText));

        Assert.Equal(NodeKind.PlainText, _arbol.B.Kind);
        Assert.Equal(BuiltInStyleIds.CentralNode, _arbol.B.NodeTypeId);
    }

    [Fact]
    public void UndoRedo_VariosNodos_EsUnSoloPasoYElEstadoAlterna()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(new SetNodeKindCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1a.Id, _arbol.B.Id], NodeKind.PlainText));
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
    public void Execute_DeVueltaAEstandar_RecuperaElTipoDeSuNivel()
    {
        _historial.Execute(new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id, _arbol.A1.Id], NodeKind.PlainText));
        _historial.Execute(new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id, _arbol.A1.Id], NodeKind.Standard));

        Assert.Equal(NodeKind.Standard, _arbol.B.Kind);
        Assert.Equal(BuiltInStyleIds.MainNode, _arbol.B.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.A1.NodeTypeId);
    }

    [Fact]
    public void Constructor_IgnoraElCentralYLosQueYaTienenEsaClase()
    {
        var comando = new SetNodeKindCommand(_arbol.Mapa, [_arbol.Central.Id, _arbol.A.Id], NodeKind.PlainText);

        Assert.Equal([_arbol.A.Id], comando.NodeIds);
        Assert.Throws<ArgumentException>(() => new SetNodeKindCommand(_arbol.Mapa, [_arbol.Central.Id, _arbol.B.Id], NodeKind.Standard));
    }

    [Fact]
    public void Constructor_ClaseDesconocida_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id], (NodeKind)7));
    }

    [Fact]
    public void WouldChange_SoloCuandoAlgunNodoCambia()
    {
        Assert.True(SetNodeKindCommand.WouldChange(_arbol.Mapa, [_arbol.B.Id], NodeKind.PlainText));
        Assert.False(SetNodeKindCommand.WouldChange(_arbol.Mapa, [_arbol.B.Id], NodeKind.Standard));
        Assert.False(SetNodeKindCommand.WouldChange(_arbol.Mapa, [_arbol.Central.Id], NodeKind.PlainText));
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id], NodeKind.PlainText).Undo);
    }

    [Fact]
    public void Description_SegunLaClaseNueva()
    {
        Assert.Equal("Convertir en texto simple", new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id], NodeKind.PlainText).Description);
        _arbol.B.Kind = NodeKind.PlainText;
        Assert.Equal("Convertir en nodo estándar", new SetNodeKindCommand(_arbol.Mapa, [_arbol.B.Id], NodeKind.Standard).Description);
    }
}
