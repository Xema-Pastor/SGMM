using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Grupos y textos libres desde el documento: selección, entrar y salir, agrupar, título y tipo.</summary>
public sealed class DocumentoGruposTests
{
    private readonly DialogosDePrueba _dialogos = new();
    private readonly DocumentViewModel _documento;
    private readonly Node _a;
    private readonly Node _b;
    private readonly Node _c;

    public DocumentoGruposTests()
    {
        _documento = new DocumentViewModel(MindMap.Create("Mapa", "Pruebas"), null, null, new MedidorFijo(), _dialogos);
        _a = Hijo("A");
        _b = Hijo("B");
        _c = Hijo("C");
    }

    private MindMap Mapa => _documento.Map;

    private Node Hijo(string texto)
    {
        var comando = new AddChildNodeCommand(Mapa, Mapa.Root.Id, texto, new Point2D(0, 0));
        _documento.History.Execute(comando);
        return comando.CreatedNode!;
    }

    private Group AgruparAyB()
    {
        _documento.SetSelection([_a.Id, _b.Id], additive: false);
        _documento.GroupCommand.Execute(null);
        return Mapa.GetGroupOf(_a.Id)!;
    }

    [Fact]
    public void GroupCommand_DejaSeleccionadoElGrupoNuevo()
    {
        var grupo = AgruparAyB();

        Assert.Equal([_a.Id, _b.Id], grupo.MemberIds);
        Assert.Equal([grupo.Id], _documento.SelectedGroupIds);
        Assert.Equal(2, _documento.SelectionCount);
        Assert.True(_documento.HasSingleGroup);
    }

    [Fact]
    public void GroupCommand_ConElGrupoYaSeleccionado_NoSePuedeEjecutar()
    {
        AgruparAyB();

        // Lo seleccionado ya forma exactamente un grupo: no hay nada nuevo que agrupar.
        Assert.False(_documento.GroupCommand.CanExecute(null));
    }

    [Fact]
    public void SelectOnly_MiembroDeUnGrupo_SeleccionaElGrupoEntero()
    {
        var grupo = AgruparAyB();
        _documento.ClearSelection();

        _documento.SelectOnly(_b.Id);

        Assert.Equal([grupo.Id], _documento.SelectedGroupIds);
        Assert.True(_documento.IsSelected(_a.Id));
        Assert.Equal(_b.Id, _documento.PrimarySelectionId);
    }

    [Fact]
    public void ToggleSelection_MiembroDeUnGrupo_AnadeYQuitaElGrupoEntero()
    {
        var grupo = AgruparAyB();
        _documento.SelectOnly(_c.Id);

        _documento.ToggleSelection(_a.Id);
        Assert.Equal(3, _documento.SelectionCount);
        Assert.True(_documento.IsGroupSelected(grupo.Id));

        _documento.ToggleSelection(_b.Id);
        Assert.Equal([_c.Id], _documento.SelectedIds);
        Assert.False(_documento.HasGroupSelection);
    }

    [Fact]
    public void SetSelection_RectanguloQueTocaUnMiembro_SeleccionaElGrupoEntero()
    {
        var grupo = AgruparAyB();
        _documento.ClearSelection();

        _documento.SetSelection([_a.Id], additive: false);

        Assert.Equal([grupo.Id], _documento.SelectedGroupIds);
        Assert.True(_documento.IsSelected(_b.Id));
    }

    [Fact]
    public void EnterGroup_SeleccionaSoloElMiembroYLosClicsYaNoSeleccionanElGrupo()
    {
        var grupo = AgruparAyB();

        _documento.EnterGroup(grupo.Id, _a.Id);
        Assert.Equal(grupo.Id, _documento.EnteredGroupId);
        Assert.Equal([_a.Id], _documento.SelectedIds);

        _documento.SelectOnly(_b.Id);
        Assert.Equal([_b.Id], _documento.SelectedIds);
        Assert.False(_documento.HasGroupSelection);
    }

    [Fact]
    public void EnterGroup_RectanguloDentro_SoloSeleccionaMiembros()
    {
        var grupo = AgruparAyB();
        _documento.EnterGroup(grupo.Id);

        _documento.SetSelection([_a.Id, _c.Id], additive: false);

        Assert.Equal([_a.Id], _documento.SelectedIds);
    }

    [Fact]
    public void SelectOnly_NodoFueraDelGrupoEnElQueSeHaEntrado_SaleDelGrupo()
    {
        var grupo = AgruparAyB();
        _documento.EnterGroup(grupo.Id, _a.Id);

        _documento.SelectOnly(_c.Id);

        Assert.Null(_documento.EnteredGroupId);
        Assert.Equal([_c.Id], _documento.SelectedIds);
    }

    [Fact]
    public void ExitGroup_DejaElGrupoSeleccionado()
    {
        var grupo = AgruparAyB();
        _documento.EnterGroup(grupo.Id, _a.Id);

        Assert.True(_documento.ExitGroup());

        Assert.Null(_documento.EnteredGroupId);
        Assert.Equal([grupo.Id], _documento.SelectedGroupIds);
        Assert.False(_documento.ExitGroup());
    }

    [Fact]
    public void ClearSelection_SaleDelGrupo()
    {
        var grupo = AgruparAyB();
        _documento.EnterGroup(grupo.Id, _a.Id);

        _documento.ClearSelection();

        Assert.Null(_documento.EnteredGroupId);
        Assert.False(_documento.HasSelection);
    }

    [Fact]
    public void UngroupCommand_DejaLosMiembrosSeleccionadosComoNodosSueltos()
    {
        AgruparAyB();

        _documento.UngroupCommand.Execute(null);

        Assert.Empty(Mapa.Groups);
        Assert.False(_documento.HasGroupSelection);
        Assert.Equal(2, _documento.SelectionCount);
        Assert.False(_documento.UngroupCommand.CanExecute(null));
    }

    [Fact]
    public void UngroupCommand_DentroDelGrupo_DeshaceEseGrupo()
    {
        var grupo = AgruparAyB();
        _documento.EnterGroup(grupo.Id, _a.Id);

        _documento.UngroupCommand.Execute(null);

        Assert.Empty(Mapa.Groups);
        Assert.Null(_documento.EnteredGroupId);
    }

    [Fact]
    public void RemoveFromGroupCommand_DentroDelGrupo_SacaElNodo()
    {
        _documento.SetSelection([_a.Id, _b.Id, _c.Id], additive: false);
        _documento.GroupCommand.Execute(null);
        var grupo = Mapa.GetGroupOf(_a.Id)!;
        _documento.EnterGroup(grupo.Id, _c.Id);

        _documento.RemoveFromGroupCommand.Execute(null);

        Assert.Null(Mapa.GetGroupOf(_c.Id));
        Assert.Equal([_a.Id, _b.Id], Mapa.GetGroup(grupo.Id).MemberIds);
        Assert.Equal([_c.Id], _documento.SelectedIds);
    }

    [Fact]
    public void Undo_TrasAgrupar_QuitaElGrupoDeLaSeleccion()
    {
        AgruparAyB();

        _documento.UndoCommand.Execute(null);

        Assert.Empty(Mapa.Groups);
        Assert.False(_documento.HasGroupSelection);
        Assert.Equal(2, _documento.SelectionCount);
    }

    [Fact]
    public void Undo_TrasDesagrupar_DentroDelGrupo_NoDejaUnGrupoInexistente()
    {
        var grupo = AgruparAyB();
        _documento.EnterGroup(grupo.Id, _a.Id);
        _documento.History.Execute(new UngroupCommand(Mapa, [grupo.Id]));

        Assert.Null(_documento.EnteredGroupId);
    }

    [Fact]
    public void DeleteCommand_ConUnGrupoSeleccionado_BorraSusMiembrosYElGrupo()
    {
        AgruparAyB();

        _documento.DeleteCommand.Execute(null);

        Assert.False(Mapa.ContainsNode(_a.Id));
        Assert.False(Mapa.ContainsNode(_b.Id));
        Assert.Empty(Mapa.Groups);
        Assert.False(_documento.HasGroupSelection);
    }

    [Fact]
    public void GroupTitle_CambiaElTituloYVaciolo_LoQuita()
    {
        var grupo = AgruparAyB();

        _documento.GroupTitle = "  Fase 1  ";
        Assert.Equal("Fase 1", grupo.Title);
        Assert.Equal("Cambiar el título del grupo", _documento.History.UndoDescription);

        _documento.GroupTitle = string.Empty;
        Assert.Equal(string.Empty, grupo.Title);

        _documento.UndoCommand.Execute(null);
        Assert.Equal("Fase 1", _documento.GroupTitle);
    }

    [Fact]
    public void SelectedGroupTypeId_CambiaElTipoDeLosGruposSeleccionados()
    {
        _documento.History.Execute(new AddGroupTypeCommand(Mapa, new GroupType { Id = "grupo.zona", Name = "Zona" }));
        var grupo = AgruparAyB();

        _documento.SelectedGroupTypeId = "grupo.zona";

        Assert.Equal("grupo.zona", grupo.GroupTypeId);
        Assert.Contains(_documento.GroupTypeChoices, o => o.Value == "grupo.zona");

        // La lista desplegable escribe null al cambiar sus opciones: no cambia nada.
        _documento.SelectedGroupTypeId = null;
        Assert.Equal("grupo.zona", grupo.GroupTypeId);
    }

    [Fact]
    public void EditGroupTypes_AlAceptar_AplicaLosCambiosEnUnPaso()
    {
        _dialogos.EnEditorDeTiposDeGrupo = editor =>
        {
            editor.SelectedType!.Padding = 30;
            editor.AddCommand.Execute(null);
            return true;
        };
        _documento.EditGroupTypes(new StyleOptions([], ["Segoe UI"]));

        Assert.Equal(30, Mapa.Palette.FindGroupType(BuiltInStyleIds.DefaultGroup)!.Padding);
        Assert.Equal(2, Mapa.Palette.GroupTypes.Count);
        Assert.Equal("Modificar los tipos de grupo", _documento.History.UndoDescription);
        _documento.UndoCommand.Execute(null);
        Assert.Equal(12, Mapa.Palette.FindGroupType(BuiltInStyleIds.DefaultGroup)!.Padding);
        Assert.Single(Mapa.Palette.GroupTypes);
    }

    [Fact]
    public void InsertTextAt_CreaUnTextoLibreCentradoYEmpiezaAEditarlo()
    {
        _documento.InsertTextAt(new Point2D(500, 300));

        var texto = Assert.Single(Mapa.FloatingNodes);
        Assert.Equal(NodeKind.PlainText, texto.Kind);
        Assert.Equal(DocumentViewModel.NewTextNodeText, texto.Text);
        Assert.Equal(texto.Id, _documento.EditingNodeId);
        var tamano = new MedidorFijo().SizeOf(Mapa, texto);
        Assert.Equal(500 - (tamano.Width / 2), texto.Position.X, 6);
        Assert.Equal(300 - (tamano.Height / 2), texto.Position.Y, 6);
    }

    [Fact]
    public void InsertTextCommand_UsaElCentroDeLaVista()
    {
        _documento.ViewCenter = new Point2D(1000, 1000);

        _documento.InsertTextCommand.Execute(null);

        var texto = Assert.Single(Mapa.FloatingNodes);
        Assert.True(texto.Position.X is > 900 and < 1000);
        Assert.Equal("Insertar texto", _documento.History.UndoDescription);
    }

    [Fact]
    public void DetachCommand_DejaElNodoLibre()
    {
        _documento.SelectOnly(_a.Id);

        _documento.DetachCommand.Execute(null);

        Assert.True(Mapa.GetNode(_a.Id).IsFloating);
        Assert.False(_documento.DetachCommand.CanExecute(null));
    }

    [Fact]
    public void Reparent_NodoLibreSobreUnNodo_LoEnlaza()
    {
        _documento.InsertTextAt(new Point2D(0, 0));
        var texto = Assert.Single(Mapa.FloatingNodes);

        _documento.Reparent([texto.Id], _a.Id);

        Assert.Equal(_a.Id, Mapa.GetNode(texto.Id).ParentId);
        Assert.Empty(Mapa.FloatingNodes);
    }

    [Fact]
    public void AddSiblingCommand_SobreUnNodoLibre_CreaUnHijo()
    {
        _documento.InsertTextAt(new Point2D(0, 0));
        var texto = Assert.Single(Mapa.FloatingNodes);
        _documento.CancelEdit();

        _documento.AddSiblingCommand.Execute(null);

        Assert.Single(Mapa.GetChildren(texto.Id));
    }
}
