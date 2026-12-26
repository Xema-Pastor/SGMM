using SGMM.App.Services;
using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Tipos de nodo y configuración general desde el documento (panel lateral y menú Formato).</summary>
public sealed class DocumentoTiposDeNodoTests
{
    private readonly DialogosDePrueba _dialogos = new();
    private readonly DocumentViewModel _documento;
    private readonly Node _a;
    private readonly Node _b;

    public DocumentoTiposDeNodoTests()
    {
        _documento = new DocumentViewModel(MindMap.Create("Mapa", "Pruebas"), null, null, new MedidorFijo(), _dialogos);
        _a = Hijo("A");
        _b = Hijo("B");
    }

    private MindMap Mapa => _documento.Map;

    private Node Hijo(string texto)
    {
        var comando = new AddChildNodeCommand(_documento.Map, _documento.Map.Root.Id, texto, new Point2D(0, 0));
        _documento.History.Execute(comando);
        return comando.CreatedNode!;
    }

    [Fact]
    public void SelectedNodeTypeId_SinSeleccion_EsNulo()
    {
        _documento.ClearSelection();

        Assert.Null(_documento.SelectedNodeTypeId);
        Assert.False(_documento.HasSelection);
    }

    [Fact]
    public void SelectedNodeTypeId_MismoTipo_LoDevuelve()
    {
        _documento.SetSelection([_a.Id, _b.Id], additive: false);

        Assert.Equal(BuiltInStyleIds.MainNode, _documento.SelectedNodeTypeId);
    }

    [Fact]
    public void SelectedNodeTypeId_TiposDistintos_EsNulo()
    {
        _documento.SetSelection([_a.Id, Mapa.Root.Id], additive: false);

        Assert.Null(_documento.SelectedNodeTypeId);
    }

    [Fact]
    public void SelectedNodeTypeId_AlAsignarlo_CambiaElTipoDeLaSeleccionEnUnPaso()
    {
        _documento.SetSelection([_a.Id, _b.Id], additive: false);

        _documento.SelectedNodeTypeId = BuiltInStyleIds.PlainTextNode;

        Assert.Equal(BuiltInStyleIds.PlainTextNode, _a.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, _b.NodeTypeId);
        Assert.StartsWith("Cambiar el tipo", _documento.History.UndoDescription, StringComparison.Ordinal);

        _documento.UndoCommand.Execute(null);

        Assert.Equal(BuiltInStyleIds.MainNode, _a.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.MainNode, _b.NodeTypeId);
    }

    [Fact]
    public void SelectedNodeTypeId_Nulo_NoHaceNada()
    {
        _documento.SetSelection([_a.Id], additive: false);
        var pasos = _documento.History.UndoDescription;

        _documento.SelectedNodeTypeId = null;

        Assert.Equal(BuiltInStyleIds.MainNode, _a.NodeTypeId);
        Assert.Equal(pasos, _documento.History.UndoDescription);
    }

    [Fact]
    public void ApplyNodeTypeCommand_SoloSiCambiaAlgo()
    {
        _documento.SetSelection([_a.Id], additive: false);

        Assert.False(_documento.ApplyNodeTypeCommand.CanExecute(BuiltInStyleIds.MainNode));
        Assert.True(_documento.ApplyNodeTypeCommand.CanExecute(BuiltInStyleIds.SecondaryNode));
        Assert.False(_documento.ApplyNodeTypeCommand.CanExecute("nodo.inexistente"));

        _documento.ApplyNodeTypeCommand.Execute(BuiltInStyleIds.SecondaryNode);

        Assert.Equal(BuiltInStyleIds.SecondaryNode, _a.NodeTypeId);
    }

    [Fact]
    public void NodeTypeChoices_SeActualizanAlCambiarLaPaleta()
    {
        Assert.Equal(4, _documento.NodeTypeChoices.Count);

        _documento.History.Execute(new AddNodeTypeCommand(Mapa, new NodeType { Id = "nodo.aviso", Name = "Aviso" }));

        Assert.Contains(_documento.NodeTypeChoices, c => c.Value == "nodo.aviso" && c.Name == "Aviso");

        _documento.UndoCommand.Execute(null);

        Assert.DoesNotContain(_documento.NodeTypeChoices, c => c.Value == "nodo.aviso");
    }

    [Fact]
    public void EditNodeTypes_AbreElEditorConElTipoDeLaSeleccion()
    {
        _documento.SetSelection([_a.Id], additive: false);
        string? seleccionado = null;
        _dialogos.EnEditorDeTipos = editor =>
        {
            seleccionado = editor.SelectedType?.Id;
            return false;
        };

        _documento.EditNodeTypes(StyleOptions.Minimal);

        Assert.Equal(BuiltInStyleIds.MainNode, seleccionado);
    }

    [Fact]
    public void EditNodeTypes_Aceptado_AplicaLosCambiosEnUnPaso()
    {
        _dialogos.EnEditorDeTipos = editor =>
        {
            editor.SelectedType = editor.Types.Single(t => t.Id == BuiltInStyleIds.MainNode);
            editor.SelectedType.Shape = ShapeIds.Capsule;
            editor.AddCommand.Execute(null);
            return true;
        };

        _documento.EditNodeTypes(StyleOptions.Minimal);

        Assert.Equal(ShapeIds.Capsule, Mapa.Palette.FindNodeType(BuiltInStyleIds.MainNode)!.Shape);
        Assert.Equal(5, Mapa.Palette.NodeTypes.Count);
        Assert.Equal(ShapeIds.Capsule, Mapa.GetEffectiveStyle(_a.Id).Shape);

        _documento.UndoCommand.Execute(null);

        Assert.Equal(ShapeIds.RoundedRectangle, Mapa.Palette.FindNodeType(BuiltInStyleIds.MainNode)!.Shape);
        Assert.Equal(4, Mapa.Palette.NodeTypes.Count);
    }

    [Fact]
    public void EditNodeTypes_Cancelado_NoCambiaNada()
    {
        var descripcion = _documento.History.UndoDescription;
        _dialogos.EnEditorDeTipos = editor =>
        {
            editor.AddCommand.Execute(null);
            return false;
        };

        _documento.EditNodeTypes(StyleOptions.Minimal);

        Assert.Equal(4, Mapa.Palette.NodeTypes.Count);
        Assert.Equal(descripcion, _documento.History.UndoDescription);
    }

    [Fact]
    public void EditGeneralSettings_Aceptado_CambiaLaConfiguracionYElTema()
    {
        var cambios = new List<string?>();
        _documento.PropertyChanged += (_, e) => cambios.Add(e.PropertyName);
        _dialogos.EnConfiguracionGeneral = vm =>
        {
            vm.Theme = MenuTheme.Dark;
            vm.GridVisible = true;
            return true;
        };

        _documento.EditGeneralSettings();

        Assert.Equal(MenuTheme.Dark, _documento.Theme);
        Assert.True(Mapa.Settings.Grid.IsVisible);
        Assert.Contains(nameof(DocumentViewModel.Theme), cambios);

        _documento.UndoCommand.Execute(null);

        Assert.Equal(new GeneralSettings(), Mapa.Settings);
    }

    [Fact]
    public void EditGeneralSettings_AceptadoSinCambios_NoAnadePasoDeDeshacer()
    {
        var descripcion = _documento.History.UndoDescription;
        _dialogos.EnConfiguracionGeneral = _ => true;

        _documento.EditGeneralSettings();

        Assert.Equal(descripcion, _documento.History.UndoDescription);
    }

    /// <summary>Todos los nodos miden lo mismo: estas pruebas no dependen del dibujo.</summary>
    private sealed class MedidorFijo : INodeMeasurer
    {
        public Size2D SizeOf(MindMap map, Node node) => new(100, 30);

        public Size2D SizeOfNewNode(MindMap map, string text, string nodeTypeId) => new(100, 30);
    }
}
