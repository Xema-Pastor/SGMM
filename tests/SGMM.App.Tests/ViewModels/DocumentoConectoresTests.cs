using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Conectores desde el documento: selección, tipo, etiqueta, recorrido y borrado.</summary>
public sealed class DocumentoConectoresTests
{
    private const string Propio = "conector.propio";

    private readonly DialogosDePrueba _dialogos = new();
    private readonly DocumentViewModel _documento;
    private readonly Node _a;
    private readonly Node _b;
    private readonly Connector _conexion;

    public DocumentoConectoresTests()
    {
        _documento = new DocumentViewModel(MindMap.Create("Mapa", "Pruebas"), null, null, new MedidorFijo(), _dialogos);
        _a = Hijo("A");
        _b = Hijo("B");
        var comando = new AddFreeConnectorCommand(Mapa, _a.Id, _b.Id);
        _documento.History.Execute(comando);
        _conexion = comando.CreatedConnector!;
        _documento.History.Execute(new AddConnectorTypeCommand(Mapa, StylePalette.DefaultConnectorTypes[1] with { Id = Propio, Name = "Propio" }));
    }

    private MindMap Mapa => _documento.Map;

    private Node Hijo(string texto)
    {
        var comando = new AddChildNodeCommand(_documento.Map, _documento.Map.Root.Id, texto, new Point2D(0, 0));
        _documento.History.Execute(comando);
        return comando.CreatedNode!;
    }

    [Fact]
    public void SelectConnectorsOfSelection_NodoConPadreYConexionLibre_SeleccionaSusConectores()
    {
        _documento.SelectOnly(_a.Id);
        var rama = Mapa.Connectors.Single(c => c.IsHierarchical && c.TargetId == _a.Id);

        Assert.True(_documento.SelectConnectorsCommand.CanExecute(null));
        Assert.True(_documento.SelectConnectorsOfSelection());

        Assert.False(_documento.HasSelection);
        Assert.Equal(2, _documento.ConnectorSelectionCount);
        Assert.True(_documento.IsConnectorSelected(rama.Id));
        Assert.True(_documento.IsConnectorSelected(_conexion.Id));
    }

    [Fact]
    public void SelectConnectorsOfSelection_SinNodosSeleccionados_NoHaceNada()
    {
        _documento.ClearSelection();

        Assert.False(_documento.SelectConnectorsCommand.CanExecute(null));
        Assert.False(_documento.SelectConnectorsOfSelection());
        Assert.False(_documento.HasConnectorSelection);
    }

    [Fact]
    public void SelectConnectorsOfSelection_RamaPlegada_NoSeleccionaLosConectoresOcultos()
    {
        var nieto = new AddChildNodeCommand(Mapa, _a.Id, "Nieto", new Point2D(0, 0));
        _documento.History.Execute(nieto);
        _documento.ToggleFold(_a.Id);
        _documento.SelectOnly(_a.Id);

        _documento.SelectConnectorsOfSelection();

        Assert.False(_documento.HasSelection);
        Assert.Equal(2, _documento.ConnectorSelectionCount);
        Assert.DoesNotContain(_documento.SelectedConnectorIds, id => Mapa.FindConnector(id)!.TargetId == nieto.CreatedNode!.Id);
    }

    [Fact]
    public void SelectConnectorOnly_QuitaLaSeleccionDeNodos()
    {
        _documento.SetSelection([_a.Id], additive: false);

        _documento.SelectConnectorOnly(_conexion.Id);

        Assert.False(_documento.HasSelection);
        Assert.True(_documento.IsConnectorSelected(_conexion.Id));
        Assert.Equal(1, _documento.ConnectorSelectionCount);
    }

    [Fact]
    public void SeleccionarNodo_QuitaLaSeleccionDeConectores()
    {
        _documento.SelectConnectorOnly(_conexion.Id);

        _documento.SetSelection([_a.Id], additive: false);

        Assert.False(_documento.HasConnectorSelection);
    }

    [Fact]
    public void ToggleConnectorSelection_AnadeYQuita()
    {
        var rama = Mapa.FindHierarchicalConnector(_a.Id)!;
        _documento.SelectConnectorOnly(_conexion.Id);

        _documento.ToggleConnectorSelection(rama.Id);
        Assert.Equal(2, _documento.ConnectorSelectionCount);

        _documento.ToggleConnectorSelection(_conexion.Id);
        Assert.Equal([rama.Id], _documento.SelectedConnectorIds);
    }

    [Fact]
    public void ConnectorTargetIds_SinConectores_SonLasRamasDeLosNodosSeleccionados()
    {
        _documento.SetSelection([_a.Id, _b.Id, Mapa.Root.Id], additive: false);

        Assert.Equal(
            new[] { Mapa.FindHierarchicalConnector(_a.Id)!.Id, Mapa.FindHierarchicalConnector(_b.Id)!.Id }.Order(),
            _documento.ConnectorTargetIds.Order());
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, _documento.SelectedConnectorTypeId);
        Assert.Contains("rama", _documento.ConnectorTypeCaption, StringComparison.Ordinal);
    }

    [Fact]
    public void SelectedConnectorTypeId_AlAsignarlo_CambiaElTipoEnUnPasoQueSeDeshace()
    {
        _documento.SelectConnectorOnly(_conexion.Id);

        _documento.SelectedConnectorTypeId = Propio;

        Assert.Equal(Propio, _conexion.ConnectorTypeId);
        Assert.Equal(Propio, _documento.SelectedConnectorTypeId);
        _documento.History.Undo();
        Assert.Equal(BuiltInStyleIds.FreeConnector, _conexion.ConnectorTypeId);
    }

    [Fact]
    public void ApplyConnectorTypeCommand_ConNodosSeleccionados_CambiaSusRamas()
    {
        _documento.SetSelection([_a.Id], additive: false);

        _documento.ApplyConnectorTypeCommand.Execute(Propio);

        Assert.Equal(Propio, Mapa.FindHierarchicalConnector(_a.Id)!.ConnectorTypeId);
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, Mapa.FindHierarchicalConnector(_b.Id)!.ConnectorTypeId);
        Assert.Equal(BuiltInStyleIds.FreeConnector, _conexion.ConnectorTypeId);
    }

    [Fact]
    public void ConnectorTypeChoices_IncluyenLosTiposNuevos()
    {
        Assert.Contains(_documento.ConnectorTypeChoices, c => c.Value == Propio);

        _documento.History.Undo();

        Assert.DoesNotContain(_documento.ConnectorTypeChoices, c => c.Value == Propio);
    }

    [Fact]
    public void ConnectorLabel_AlAsignarla_PoneLaEtiquetaYSeDeshace()
    {
        _documento.SelectConnectorOnly(_conexion.Id);

        _documento.ConnectorLabel = "  causa  ";

        Assert.Equal("causa", _conexion.Label);
        Assert.Equal("causa", _documento.ConnectorLabel);
        _documento.History.Undo();
        Assert.Null(_conexion.Label);
    }

    [Fact]
    public void BeginConnectorLabelEdit_SeleccionaElConectorYAvisa()
    {
        var avisos = 0;
        _documento.ConnectorLabelEditRequested += (_, _) => avisos++;

        _documento.BeginConnectorLabelEdit(_conexion.Id);

        Assert.True(_documento.IsConnectorSelected(_conexion.Id));
        Assert.Equal(1, avisos);
    }

    [Fact]
    public void SetControlPoints_CambiaElRecorridoYResetLoQuita()
    {
        _documento.SelectConnectorOnly(_conexion.Id);
        Assert.False(_documento.ResetConnectorRouteCommand.CanExecute(null));

        Assert.True(_documento.SetControlPoints(_conexion.Id, [new Point2D(10, 20)]));
        Assert.Equal([new Point2D(10, 20)], _conexion.ControlPoints);
        Assert.False(_documento.SetControlPoints(_conexion.Id, [new Point2D(10, 20)]));
        Assert.True(_documento.ResetConnectorRouteCommand.CanExecute(null));

        _documento.ResetConnectorRouteCommand.Execute(null);
        Assert.Empty(_conexion.ControlPoints);

        _documento.History.Undo();
        Assert.Equal([new Point2D(10, 20)], _conexion.ControlPoints);
    }

    [Fact]
    public void DeleteCommand_ConexionLibreSeleccionada_LaBorraYSeDeshace()
    {
        _documento.SelectConnectorOnly(_conexion.Id);
        Assert.True(_documento.DeleteCommand.CanExecute(null));

        _documento.DeleteCommand.Execute(null);

        Assert.Null(Mapa.FindConnector(_conexion.Id));
        Assert.False(_documento.HasConnectorSelection);
        Assert.True(Mapa.ContainsNode(_a.Id));
        _documento.History.Undo();
        Assert.NotNull(Mapa.FindConnector(_conexion.Id));
    }

    [Fact]
    public void DeleteCommand_SoloRamaSeleccionada_NoSePuede()
    {
        _documento.SelectConnectorOnly(Mapa.FindHierarchicalConnector(_a.Id)!.Id);

        Assert.False(_documento.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void BorrarNodo_QuitaSusConectoresDeLaSeleccion()
    {
        _documento.SelectConnectorOnly(_conexion.Id);

        _documento.History.Execute(new DeleteNodesCommand(Mapa, [_b.Id]));

        Assert.False(_documento.HasConnectorSelection);
    }

    [Fact]
    public void EditConnectorTypes_Aceptado_AplicaLosCambiosEnUnPaso()
    {
        _documento.SelectConnectorOnly(_conexion.Id);
        _dialogos.EnEditorDeTiposDeConector = editor =>
        {
            Assert.Equal(BuiltInStyleIds.FreeConnector, editor.SelectedType!.Id);
            editor.SelectedType.Routing = ConnectorRouting.Straight;
            return true;
        };

        _documento.EditConnectorTypes(StyleOptions.Minimal);

        Assert.Equal(ConnectorRouting.Straight, Mapa.Palette.FindConnectorType(BuiltInStyleIds.FreeConnector)!.Routing);
        _documento.History.Undo();
        Assert.Equal(ConnectorRouting.Curved, Mapa.Palette.FindConnectorType(BuiltInStyleIds.FreeConnector)!.Routing);
    }

    [Fact]
    public void EditConnectorTypes_Cancelado_NoCambiaNada()
    {
        _dialogos.EnEditorDeTiposDeConector = editor =>
        {
            editor.SelectedType!.Thickness = 9;
            return false;
        };
        var pasos = _documento.History.CanUndo;

        _documento.EditConnectorTypes(StyleOptions.Minimal);

        Assert.Equal(StylePalette.DefaultConnectorTypes[0], Mapa.Palette.FindConnectorType(BuiltInStyleIds.HierarchicalConnector));
        Assert.Equal(pasos, _documento.History.CanUndo);
    }
}
