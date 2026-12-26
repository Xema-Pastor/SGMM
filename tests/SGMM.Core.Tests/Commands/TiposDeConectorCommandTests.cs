using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>
/// Pruebas de los comandos de tipos de conector (crear, modificar, borrar y asignar) y de los que
/// cambian un conector concreto (etiqueta, puntos de control y borrado de conexiones libres).
/// </summary>
public class TiposDeConectorCommandTests
{
    private static readonly ConnectorType Critico = new()
    {
        Id = "conector.critico",
        Name = "Crítico",
        Color = new ColorRgba(200, 0, 0),
        Thickness = 3,
        LineStyle = LineStyle.Dotted,
        Routing = ConnectorRouting.OrgChart,
        CornerRadius = 12,
        StartCap = LineCap.Diamond,
        StartCapSize = 14,
        EndCap = LineCap.OpenArrow,
        EndCapSize = 7,
        LabelFontFamily = "Arial",
        LabelFontSize = 11,
        LabelIsBold = true,
        LabelColor = new ColorRgba(10, 20, 30),
        LabelBackground = ColorRgba.Transparent,
    };

    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();
    private readonly Connector _libre;

    public TiposDeConectorCommandTests()
    {
        _libre = _arbol.Mapa.AddConnector(_arbol.A1a.Id, _arbol.B.Id);
    }

    private Connector RamaDe(Node nodo) => _arbol.Mapa.FindHierarchicalConnector(nodo.Id)!;

    // ───────────────────────────── Tipos predeterminados ─────────────────────────────

    [Fact]
    public void MapaNuevo_TiposDeConector_SonJerarquicoYRelacion()
    {
        var tipos = MindMap.Create("Central", "Pruebas").Palette.ConnectorTypes;

        Assert.Equal(["Jerárquico", "Relación"], tipos.Select(t => t.Name));
        Assert.Equal([BuiltInStyleIds.HierarchicalConnector, BuiltInStyleIds.FreeConnector], tipos.Select(t => t.Id));
        Assert.Equal(StylePalette.DefaultConnectorTypes, tipos);
        Assert.Equal(LineCap.ClosedArrow, tipos[1].EndCap);
    }

    [Fact]
    public void IsBuiltInConnectorType_SoloLosIntegrados()
    {
        Assert.True(BuiltInStyleIds.IsBuiltInConnectorType(BuiltInStyleIds.HierarchicalConnector));
        Assert.True(BuiltInStyleIds.IsBuiltInConnectorType(BuiltInStyleIds.FreeConnector));
        Assert.False(BuiltInStyleIds.IsBuiltInConnectorType(Critico.Id));
        Assert.False(BuiltInStyleIds.IsBuiltInConnectorType(null));
    }

    [Fact]
    public void With_CambioLocalCompleto_SustituyeTodasLasPropiedades()
    {
        var local = new ConnectorStyleOverride
        {
            Color = Critico.Color,
            Thickness = Critico.Thickness,
            LineStyle = Critico.LineStyle,
            Routing = Critico.Routing,
            CornerRadius = Critico.CornerRadius,
            StartCap = Critico.StartCap,
            StartCapSize = Critico.StartCapSize,
            EndCap = Critico.EndCap,
            EndCapSize = Critico.EndCapSize,
            LabelFontFamily = Critico.LabelFontFamily,
            LabelFontSize = Critico.LabelFontSize,
            LabelIsBold = Critico.LabelIsBold,
            LabelIsItalic = Critico.LabelIsItalic,
            LabelColor = Critico.LabelColor,
            LabelBackground = Critico.LabelBackground,
        };
        var jerarquico = StylePalette.DefaultConnectorTypes[0];

        Assert.Equal(Critico with { Id = jerarquico.Id, Name = jerarquico.Name }, jerarquico.With(local));
        Assert.Same(jerarquico, jerarquico.With(null));
    }

    // ───────────────────────────── Crear ─────────────────────────────

    [Fact]
    public void AddConnectorType_Execute_LoAnadeAlFinal()
    {
        _historial.Execute(new AddConnectorTypeCommand(_arbol.Mapa, Critico));

        Assert.Same(Critico, _arbol.Mapa.Palette.ConnectorTypes[^1]);
    }

    [Fact]
    public void AddConnectorType_UndoRedo_ElEstadoAlterna()
    {
        ComprobarUndoRedo(new AddConnectorTypeCommand(_arbol.Mapa, Critico));
    }

    [Fact]
    public void AddConnectorType_IdRepetidoOVacio_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new AddConnectorTypeCommand(_arbol.Mapa, Critico with { Id = BuiltInStyleIds.FreeConnector }));
        Assert.Throws<ArgumentException>(() => new AddConnectorTypeCommand(_arbol.Mapa, Critico with { Id = " " }));
    }

    [Fact]
    public void AddConnectorType_UndoConConectoresQueLoUsan_LanzaExcepcion()
    {
        var comando = new AddConnectorTypeCommand(_arbol.Mapa, Critico);
        comando.Execute();
        new SetConnectorTypeCommand(_arbol.Mapa, [_libre.Id], Critico.Id).Execute();

        Assert.Throws<InvalidOperationException>(comando.Undo);
    }

    // ───────────────────────────── Modificar ─────────────────────────────

    [Fact]
    public void UpdateConnectorType_Execute_CambiaElAspectoDeTodosLosConectoresQueLoUsan()
    {
        var jerarquico = _arbol.Mapa.Palette.FindConnectorType(BuiltInStyleIds.HierarchicalConnector)!;

        _historial.Execute(new UpdateConnectorTypeCommand(_arbol.Mapa, jerarquico with { Routing = ConnectorRouting.Orthogonal, Thickness = 4 }));

        Assert.All(
            _arbol.Mapa.Connectors.Where(c => c.IsHierarchical),
            c => Assert.Equal(ConnectorRouting.Orthogonal, _arbol.Mapa.GetEffectiveStyle(c).Routing));
        Assert.NotEqual(4, _arbol.Mapa.GetEffectiveStyle(_libre).Thickness);
    }

    [Fact]
    public void UpdateConnectorType_UndoRedo_ElEstadoAlterna()
    {
        var relacion = _arbol.Mapa.Palette.FindConnectorType(BuiltInStyleIds.FreeConnector)!;

        ComprobarUndoRedo(new UpdateConnectorTypeCommand(_arbol.Mapa, relacion with { Name = "Dependencia", StartCap = LineCap.Square, LabelIsBold = true }));
    }

    [Fact]
    public void UpdateConnectorType_TipoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new UpdateConnectorTypeCommand(_arbol.Mapa, Critico));
    }

    // ───────────────────────────── Borrar ─────────────────────────────

    [Fact]
    public void RemoveConnectorType_Execute_SusRamasPasanAJerarquicoYSusConexionesARelacion()
    {
        _historial.Execute(new AddConnectorTypeCommand(_arbol.Mapa, Critico));
        _historial.Execute(new SetConnectorTypeCommand(_arbol.Mapa, [_libre.Id, RamaDe(_arbol.A1).Id], Critico.Id));

        _historial.Execute(new RemoveConnectorTypeCommand(_arbol.Mapa, Critico.Id));

        Assert.Null(_arbol.Mapa.Palette.FindConnectorType(Critico.Id));
        Assert.Equal(BuiltInStyleIds.FreeConnector, _libre.ConnectorTypeId);
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, RamaDe(_arbol.A1).ConnectorTypeId);
    }

    [Fact]
    public void RemoveConnectorType_UndoRedo_RecuperaLaPosicionYLosConectores()
    {
        _arbol.Mapa.Palette.InsertConnectorType(1, Critico);
        _libre.ConnectorTypeId = Critico.Id;
        RamaDe(_arbol.A2).ConnectorTypeId = Critico.Id;

        ComprobarUndoRedo(new RemoveConnectorTypeCommand(_arbol.Mapa, Critico.Id));
        _historial.Undo();
        Assert.Same(Critico, _arbol.Mapa.Palette.ConnectorTypes[1]);
        Assert.Equal(Critico.Id, RamaDe(_arbol.A2).ConnectorTypeId);
        Assert.Equal(Critico.Id, _libre.ConnectorTypeId);
    }

    [Theory]
    [InlineData(BuiltInStyleIds.HierarchicalConnector)]
    [InlineData(BuiltInStyleIds.FreeConnector)]
    public void RemoveConnectorType_TipoIntegrado_LanzaExcepcion(string id)
    {
        Assert.Throws<InvalidOperationException>(() => new RemoveConnectorTypeCommand(_arbol.Mapa, id));
    }

    [Fact]
    public void RemoveConnectorType_TipoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new RemoveConnectorTypeCommand(_arbol.Mapa, "no.existe"));
    }

    // ───────────────────────────── Asignar ─────────────────────────────

    [Fact]
    public void SetConnectorType_Execute_CambiaSoloLosIndicadosYConservaElEstiloLocal()
    {
        _arbol.Mapa.Palette.AddConnectorType(Critico);
        var rama = RamaDe(_arbol.A);
        rama.StyleOverride = new ConnectorStyleOverride { Color = ColorRgba.White };

        _historial.Execute(new SetConnectorTypeCommand(_arbol.Mapa, [rama.Id, _libre.Id], Critico.Id));

        Assert.Equal(Critico.Id, rama.ConnectorTypeId);
        Assert.Equal(Critico.Id, _libre.ConnectorTypeId);
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, RamaDe(_arbol.B).ConnectorTypeId);
        Assert.Equal(ColorRgba.White, _arbol.Mapa.GetEffectiveStyle(rama).Color);
        Assert.Equal(ConnectorRouting.OrgChart, _arbol.Mapa.GetEffectiveStyle(rama).Routing);
    }

    [Fact]
    public void SetConnectorType_UndoRedo_ElEstadoAlterna()
    {
        _arbol.Mapa.Palette.AddConnectorType(Critico);

        ComprobarUndoRedo(new SetConnectorTypeCommand(_arbol.Mapa, [RamaDe(_arbol.A1).Id, RamaDe(_arbol.B).Id, _libre.Id], Critico.Id));
    }

    [Fact]
    public void SetConnectorType_NadaCambiaOTipoInexistente_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new SetConnectorTypeCommand(_arbol.Mapa, [_libre.Id], BuiltInStyleIds.FreeConnector));
        Assert.Throws<KeyNotFoundException>(() => new SetConnectorTypeCommand(_arbol.Mapa, [_libre.Id], "no.existe"));
        Assert.Throws<KeyNotFoundException>(() => new SetConnectorTypeCommand(_arbol.Mapa, [Guid.NewGuid()], BuiltInStyleIds.HierarchicalConnector));
    }

    [Fact]
    public void SetConnectorType_WouldChange_IndicaSiAlgunoCambia()
    {
        Assert.False(SetConnectorTypeCommand.WouldChange(_arbol.Mapa, [_libre.Id], BuiltInStyleIds.FreeConnector));
        Assert.True(SetConnectorTypeCommand.WouldChange(_arbol.Mapa, [_libre.Id, RamaDe(_arbol.A).Id], BuiltInStyleIds.FreeConnector));
        Assert.False(SetConnectorTypeCommand.WouldChange(_arbol.Mapa, [_libre.Id], "no.existe"));
        Assert.False(SetConnectorTypeCommand.WouldChange(_arbol.Mapa, [], BuiltInStyleIds.FreeConnector));
    }

    [Fact]
    public void CountConnectorsOfType_CuentaRamasYConexiones()
    {
        Assert.Equal(5, _arbol.Mapa.CountConnectorsOfType(BuiltInStyleIds.HierarchicalConnector));
        Assert.Equal(1, _arbol.Mapa.CountConnectorsOfType(BuiltInStyleIds.FreeConnector));
        Assert.Equal(0, _arbol.Mapa.CountConnectorsOfType("no.existe"));
    }

    // ───────────────────────────── Etiqueta ─────────────────────────────

    [Fact]
    public void SetConnectorLabel_Execute_NormalizaElTexto()
    {
        _historial.Execute(new SetConnectorLabelCommand(_arbol.Mapa, [_libre.Id], "  depende de\r\nla fase 2 "));

        Assert.Equal("depende de\nla fase 2", _libre.Label);
    }

    [Fact]
    public void SetConnectorLabel_UndoRedo_ElEstadoAlterna()
    {
        RamaDe(_arbol.A).Label = "antes";

        ComprobarUndoRedo(new SetConnectorLabelCommand(_arbol.Mapa, [_libre.Id, RamaDe(_arbol.A).Id], "Etiqueta"));
    }

    [Fact]
    public void SetConnectorLabel_TextoVacio_QuitaLaEtiqueta()
    {
        _libre.Label = "algo";

        ComprobarUndoRedo(new SetConnectorLabelCommand(_arbol.Mapa, [_libre.Id], "   "));
        Assert.Null(_libre.Label);
    }

    [Fact]
    public void SetConnectorLabel_NadaCambia_LanzaExcepcion()
    {
        _libre.Label = "igual";

        Assert.False(SetConnectorLabelCommand.WouldChange(_arbol.Mapa, [_libre.Id], " igual "));
        Assert.Throws<ArgumentException>(() => new SetConnectorLabelCommand(_arbol.Mapa, [_libre.Id], "igual"));
    }

    // ───────────────────────────── Puntos de control ─────────────────────────────

    [Fact]
    public void SetConnectorControlPoints_UndoRedo_ElEstadoAlterna()
    {
        _libre.ControlPointList.Add(new Point2D(1, 2));

        ComprobarUndoRedo(new SetConnectorControlPointsCommand(_arbol.Mapa, _libre.Id, [new Point2D(10, 20), new Point2D(30, 40)]));
        Assert.Equal([new Point2D(10, 20), new Point2D(30, 40)], _libre.ControlPoints);
    }

    [Fact]
    public void SetConnectorControlPoints_ListaVacia_RestableceElRecorrido()
    {
        _libre.ControlPointList.Add(new Point2D(5, 5));
        var comando = new SetConnectorControlPointsCommand(_arbol.Mapa, _libre.Id, []);

        ComprobarUndoRedo(comando);
        Assert.Empty(_libre.ControlPoints);
        Assert.Equal("Restablecer el recorrido del conector", comando.Description);
    }

    [Fact]
    public void SetConnectorControlPoints_DatosNoValidos_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new SetConnectorControlPointsCommand(_arbol.Mapa, _libre.Id, []));
        Assert.Throws<ArgumentException>(() => new SetConnectorControlPointsCommand(_arbol.Mapa, _libre.Id, [new Point2D(double.NaN, 0)]));
        Assert.Throws<KeyNotFoundException>(() => new SetConnectorControlPointsCommand(_arbol.Mapa, Guid.NewGuid(), [new Point2D(0, 0)]));
    }

    // ───────────────────────────── Borrar conexiones libres ─────────────────────────────

    [Fact]
    public void DeleteFreeConnectors_Execute_QuitaSoloLasConexionesLibres()
    {
        var otra = _arbol.Mapa.AddConnector(_arbol.A.Id, _arbol.B.Id);
        var rama = RamaDe(_arbol.A);

        _historial.Execute(new DeleteFreeConnectorsCommand(_arbol.Mapa, [_libre.Id, rama.Id]));

        Assert.Null(_arbol.Mapa.FindConnector(_libre.Id));
        Assert.Same(otra, _arbol.Mapa.FindConnector(otra.Id));
        Assert.Same(rama, _arbol.Mapa.FindConnector(rama.Id));
    }

    [Fact]
    public void DeleteFreeConnectors_UndoRedo_RecuperaLasPosiciones()
    {
        var otra = _arbol.Mapa.AddConnector(_arbol.A.Id, _arbol.B.Id);
        _arbol.Mapa.AddConnector(_arbol.A2.Id, _arbol.B.Id);

        ComprobarUndoRedo(new DeleteFreeConnectorsCommand(_arbol.Mapa, [otra.Id, _libre.Id]));
    }

    [Fact]
    public void DeleteFreeConnectors_SoloRamas_LanzaExcepcion()
    {
        Assert.False(DeleteFreeConnectorsCommand.CanDelete(_arbol.Mapa, [RamaDe(_arbol.A).Id]));
        Assert.True(DeleteFreeConnectorsCommand.CanDelete(_arbol.Mapa, [RamaDe(_arbol.A).Id, _libre.Id]));
        Assert.Throws<ArgumentException>(() => new DeleteFreeConnectorsCommand(_arbol.Mapa, [RamaDe(_arbol.A).Id]));
    }

    // ───────────────────────────── Paso compuesto ─────────────────────────────

    [Fact]
    public void EditorDeTipos_VariosCambiosEnUnPaso_SeDeshacenJuntos()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        var jerarquico = _arbol.Mapa.Palette.FindConnectorType(BuiltInStyleIds.HierarchicalConnector)!;

        _historial.Execute(new CompositeCommand(
            "Modificar los tipos de conector",
            [
                new AddConnectorTypeCommand(_arbol.Mapa, Critico),
                new UpdateConnectorTypeCommand(_arbol.Mapa, jerarquico with { Color = new ColorRgba(1, 2, 3) }),
            ]));
        _historial.Execute(new SetConnectorTypeCommand(_arbol.Mapa, [_libre.Id], Critico.Id));
        _historial.Execute(new SetConnectorLabelCommand(_arbol.Mapa, [_libre.Id], "x"));
        _historial.Execute(new SetConnectorControlPointsCommand(_arbol.Mapa, _libre.Id, [new Point2D(3, 4)]));
        _historial.Execute(new DeleteFreeConnectorsCommand(_arbol.Mapa, [_libre.Id]));
        while (_historial.CanUndo)
        {
            _historial.Undo();
        }

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
    }

    private void ComprobarUndoRedo(IUndoableCommand comando)
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        _historial.Execute(comando);
        var despues = EstadoDelMapa.De(_arbol.Mapa);
        Assert.NotEqual(antes, despues);

        for (var i = 0; i < 2; i++)
        {
            _historial.Undo();
            Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
            _historial.Redo();
            Assert.Equal(despues, EstadoDelMapa.De(_arbol.Mapa));
        }
    }
}
