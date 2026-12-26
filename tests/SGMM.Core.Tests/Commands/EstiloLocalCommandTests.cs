using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>Comandos que cambian los cambios locales de estilo de nodos y conectores.</summary>
public class EstiloLocalCommandTests
{
    private static readonly ColorRgba Rojo = new(200, 0, 0);
    private static readonly ColorRgba Azul = new(0, 0, 200);

    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private static Func<NodeStyleOverride?, NodeStyleOverride?> Relleno(ColorRgba? color) =>
        o => (o ?? new NodeStyleOverride()) with { Fill = color };

    private static Func<ConnectorStyleOverride?, ConnectorStyleOverride?> ColorDeLinea(ColorRgba? color) =>
        o => (o ?? new ConnectorStyleOverride()) with { Color = color };

    private Connector RamaDe(Node nodo) => _arbol.Mapa.FindHierarchicalConnector(nodo.Id)!;

    private void ComprobarUndoRedo(IUndoableCommand comando)
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(comando);
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        Assert.NotEqual(antes, despues);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    // ───────────────────────────── Nodos ─────────────────────────────

    [Fact]
    public void NodeExecute_VariosNodos_CambiaElRellenoDeTodosYConservaSuTipo()
    {
        _historial.Execute(new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], Relleno(Rojo), "Cambiar el relleno"));

        Assert.Equal(Rojo, _arbol.Mapa.GetEffectiveStyle(_arbol.A.Id).Fill);
        Assert.Equal(Rojo, _arbol.Mapa.GetEffectiveStyle(_arbol.B.Id).Fill);
        Assert.Equal(BuiltInStyleIds.MainNode, _arbol.A.NodeTypeId);
        Assert.Equal("Cambiar el relleno", _historial.UndoDescription);
    }

    [Fact]
    public void NodeExecute_ConOtrosCambiosLocales_LosConserva()
    {
        _arbol.A.StyleOverride = new NodeStyleOverride { IsBold = true };

        _historial.Execute(new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id], Relleno(Rojo), "Cambiar el relleno"));

        Assert.Equal(new NodeStyleOverride { IsBold = true, Fill = Rojo }, _arbol.A.StyleOverride);
    }

    [Fact]
    public void NodeUndoRedo_VariosNodosConCambiosDistintos_VuelveExactamenteAlEstadoAnterior()
    {
        _arbol.A.StyleOverride = new NodeStyleOverride { IsBold = true, Fill = Azul };

        ComprobarUndoRedo(new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id, _arbol.A1.Id], Relleno(Rojo), "Cambiar el relleno"));
    }

    [Fact]
    public void NodeExecute_QuitarLaUnicaPropiedad_DejaLosCambiosLocalesEnNulo()
    {
        _arbol.A.StyleOverride = new NodeStyleOverride { Fill = Rojo };

        _historial.Execute(new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id], Relleno(null), "Restablecer el relleno"));

        Assert.Null(_arbol.A.StyleOverride);
    }

    [Fact]
    public void NodeConstructor_NingunNodoCambia_LanzaArgumentException()
    {
        _arbol.A.StyleOverride = new NodeStyleOverride { Fill = Rojo };

        Assert.Throws<ArgumentException>(() => new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id], Relleno(Rojo), "x"));
        Assert.Throws<ArgumentException>(() => new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.B.Id], Relleno(null), "x"));
    }

    [Fact]
    public void NodeConstructor_SoloCambiaElQueEsDistinto_NodeIdsLoIndica()
    {
        _arbol.A.StyleOverride = new NodeStyleOverride { Fill = Rojo };

        var comando = new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id, _arbol.B.Id], Relleno(Rojo), "x");

        Assert.Equal([_arbol.B.Id], comando.NodeIds);
    }

    [Fact]
    public void NodeConstructor_NodoInexistente_LanzaKeyNotFoundException()
    {
        Assert.Throws<KeyNotFoundException>(() => new SetNodeStyleOverrideCommand(_arbol.Mapa, [Guid.NewGuid()], Relleno(Rojo), "x"));
    }

    [Fact]
    public void NodeClear_QuitaTodosLosCambiosLocalesYSeDeshace()
    {
        _arbol.A.StyleOverride = new NodeStyleOverride { Fill = Rojo, IsItalic = true };
        _arbol.B.StyleOverride = new NodeStyleOverride { FontSize = 20 };

        ComprobarUndoRedo(SetNodeStyleOverrideCommand.Clear(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id, _arbol.A1.Id]));

        _historial.Redo();
        Assert.Null(_arbol.A.StyleOverride);
        Assert.Null(_arbol.B.StyleOverride);
        Assert.Equal("Quitar los cambios de formato", _historial.UndoDescription);
    }

    [Fact]
    public void NodeClear_SinCambiosLocales_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => SetNodeStyleOverrideCommand.Clear(_arbol.Mapa, [_arbol.A.Id]));
    }

    [Fact]
    public void NodeWouldChange_SegunElEstado_IndicaSiHayCambio()
    {
        _arbol.A.StyleOverride = new NodeStyleOverride { Fill = Rojo };

        Assert.False(SetNodeStyleOverrideCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id], Relleno(Rojo)));
        Assert.True(SetNodeStyleOverrideCommand.WouldChange(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id], Relleno(Rojo)));
        Assert.False(SetNodeStyleOverrideCommand.WouldChange(_arbol.Mapa, [Guid.NewGuid()], Relleno(Rojo)));
        Assert.False(SetNodeStyleOverrideCommand.WouldChange(_arbol.Mapa, [_arbol.B.Id], _ => new NodeStyleOverride()));
    }

    [Fact]
    public void NodeExecute_DosVeces_LanzaInvalidOperationException()
    {
        var comando = new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id], Relleno(Rojo), "x");
        comando.Execute();

        Assert.Throws<InvalidOperationException>(comando.Execute);
    }

    [Fact]
    public void NodeUndo_SinEjecutar_LanzaInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(new SetNodeStyleOverrideCommand(_arbol.Mapa, [_arbol.A.Id], Relleno(Rojo), "x").Undo);
    }

    // ───────────────────────────── Conectores ─────────────────────────────

    [Fact]
    public void ConnectorExecute_RamaYConexionLibre_CambiaElColorDeAmbas()
    {
        var libre = new AddFreeConnectorCommand(_arbol.Mapa, _arbol.A1.Id, _arbol.B.Id);
        libre.Execute();
        var conexion = _arbol.Mapa.Connectors.Single(c => !c.IsHierarchical);

        _historial.Execute(new SetConnectorStyleOverrideCommand(_arbol.Mapa, [conexion.Id, RamaDe(_arbol.A).Id], ColorDeLinea(Rojo), "Cambiar el color de la línea"));

        Assert.Equal(Rojo, _arbol.Mapa.GetEffectiveStyle(conexion).Color);
        Assert.Equal(Rojo, _arbol.Mapa.GetEffectiveStyle(RamaDe(_arbol.A)).Color);
        Assert.Equal(BuiltInStyleIds.FreeConnector, conexion.ConnectorTypeId);
    }

    [Fact]
    public void ConnectorUndoRedo_VariosConectores_VuelveExactamenteAlEstadoAnterior()
    {
        RamaDe(_arbol.A).StyleOverride = new ConnectorStyleOverride { Thickness = 4, Color = Azul };

        ComprobarUndoRedo(new SetConnectorStyleOverrideCommand(_arbol.Mapa, [RamaDe(_arbol.A).Id, RamaDe(_arbol.B).Id], ColorDeLinea(Rojo), "x"));
    }

    [Fact]
    public void ConnectorExecute_QuitarLaUnicaPropiedad_DejaLosCambiosLocalesEnNulo()
    {
        RamaDe(_arbol.A).StyleOverride = new ConnectorStyleOverride { Color = Rojo };

        _historial.Execute(new SetConnectorStyleOverrideCommand(_arbol.Mapa, [RamaDe(_arbol.A).Id], ColorDeLinea(null), "x"));

        Assert.Null(RamaDe(_arbol.A).StyleOverride);
    }

    [Fact]
    public void ConnectorConstructor_NingunoCambiaOInexistente_Lanza()
    {
        RamaDe(_arbol.A).StyleOverride = new ConnectorStyleOverride { Color = Rojo };

        Assert.Throws<ArgumentException>(() => new SetConnectorStyleOverrideCommand(_arbol.Mapa, [RamaDe(_arbol.A).Id], ColorDeLinea(Rojo), "x"));
        Assert.Throws<KeyNotFoundException>(() => new SetConnectorStyleOverrideCommand(_arbol.Mapa, [Guid.NewGuid()], ColorDeLinea(Rojo), "x"));
    }

    [Fact]
    public void ConnectorClear_QuitaLosCambiosLocalesYSeDeshace()
    {
        RamaDe(_arbol.A).StyleOverride = new ConnectorStyleOverride { EndCap = LineCap.ClosedArrow };

        ComprobarUndoRedo(SetConnectorStyleOverrideCommand.Clear(_arbol.Mapa, [RamaDe(_arbol.A).Id, RamaDe(_arbol.B).Id]));

        Assert.Throws<ArgumentException>(() => SetConnectorStyleOverrideCommand.Clear(_arbol.Mapa, [RamaDe(_arbol.B).Id]));
    }

    [Fact]
    public void ConnectorWouldChange_SegunElEstado_IndicaSiHayCambio()
    {
        RamaDe(_arbol.A).StyleOverride = new ConnectorStyleOverride { Color = Rojo };

        Assert.False(SetConnectorStyleOverrideCommand.WouldChange(_arbol.Mapa, [RamaDe(_arbol.A).Id], ColorDeLinea(Rojo)));
        Assert.True(SetConnectorStyleOverrideCommand.WouldChange(_arbol.Mapa, [RamaDe(_arbol.A).Id, RamaDe(_arbol.B).Id], ColorDeLinea(Rojo)));
        Assert.False(SetConnectorStyleOverrideCommand.WouldChange(_arbol.Mapa, [Guid.NewGuid()], ColorDeLinea(Rojo)));
    }

    // ───────────────────────────── IsEmpty ─────────────────────────────

    [Fact]
    public void IsEmpty_SinPropiedades_EsVerdadero()
    {
        Assert.True(new NodeStyleOverride().IsEmpty);
        Assert.False(new NodeStyleOverride { HasShadow = false }.IsEmpty);
        Assert.True(new ConnectorStyleOverride().IsEmpty);
        Assert.False(new ConnectorStyleOverride { LabelIsBold = false }.IsEmpty);
    }
}
