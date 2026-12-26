using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

public sealed class NodeTypesViewModelTests
{
    private readonly DialogosDePrueba _dialogos = new();
    private readonly MindMap _mapa = MindMap.Create("Mapa", "Pruebas");
    private readonly UndoRedoStack _historial = new();

    private NodeTypesViewModel Editor(string? seleccionado = null) =>
        new(_mapa, StyleOptions.Minimal, _dialogos, seleccionado);

    private static NodeTypeEditorItem Tipo(NodeTypesViewModel editor, string id) => editor.Types.Single(t => t.Id == id);

    private Node Hijo(string texto)
    {
        var comando = new AddChildNodeCommand(_mapa, _mapa.Root.Id, texto, new Point2D(0, 0));
        _historial.Execute(comando);
        return comando.CreatedNode!;
    }

    [Fact]
    public void Constructor_MuestraLosTiposDelMapaConSuUso()
    {
        Hijo("A");

        var editor = Editor();

        Assert.Equal(_mapa.Palette.NodeTypes.Select(t => t.Id), editor.Types.Select(t => t.Id));
        Assert.Equal(1, Tipo(editor, BuiltInStyleIds.MainNode).UsageCount);
        Assert.Equal(1, Tipo(editor, BuiltInStyleIds.CentralNode).UsageCount);
        Assert.Same(editor.Types[0], editor.SelectedType);
    }

    [Fact]
    public void Constructor_ConTipoIndicado_LoSelecciona()
    {
        var editor = Editor(BuiltInStyleIds.PlainTextNode);

        Assert.Equal(BuiltInStyleIds.PlainTextNode, editor.SelectedType!.Id);
    }

    [Fact]
    public void BuildCommand_SinCambios_DevuelveNulo()
    {
        var editor = Editor();

        Assert.Null(editor.BuildCommand());
        Assert.False(editor.HasChanges);
    }

    [Fact]
    public void BuildCommand_TipoModificado_ActualizaElTipoYSePuedeDeshacer()
    {
        var antes = _mapa.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode);
        var editor = Editor(BuiltInStyleIds.SecondaryNode);
        editor.SelectedType!.Shape = ShapeIds.Hexagon;
        editor.SelectedType.Fill.Color = new ColorRgba(1, 2, 3);
        editor.SelectedType.IsItalic = true;

        var comando = editor.BuildCommand();
        Assert.IsType<UpdateNodeTypeCommand>(comando);
        _historial.Execute(comando);

        var despues = _mapa.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode)!;
        Assert.Equal(ShapeIds.Hexagon, despues.Shape);
        Assert.Equal(new ColorRgba(1, 2, 3), despues.Fill);
        Assert.True(despues.IsItalic);

        _historial.Undo();
        Assert.Equal(antes, _mapa.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode));
    }

    [Fact]
    public void BuildCommand_ValorCambiadoYDevueltoAlOriginal_NoHayCambios()
    {
        var editor = Editor(BuiltInStyleIds.SecondaryNode);
        var original = editor.SelectedType!.FontSize;

        editor.SelectedType.FontSize = 30;
        editor.SelectedType.FontSize = original;

        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void AddCommand_CreaUnTipoNuevoConNombreUnicoYLoSelecciona()
    {
        var editor = Editor();

        editor.AddCommand.Execute(null);
        editor.AddCommand.Execute(null);

        var nuevos = editor.Types.Where(t => t.IsNew).ToList();
        Assert.Equal(["Tipo nuevo", "Tipo nuevo 2"], nuevos.Select(t => t.Name));
        Assert.Same(nuevos[1], editor.SelectedType);
        Assert.NotEqual(nuevos[0].Id, nuevos[1].Id);
        Assert.All(nuevos, t => Assert.Null(_mapa.Palette.FindNodeType(t.Id)));
    }

    [Fact]
    public void AddYModificar_AlAceptar_UnSoloPasoDeDeshacer()
    {
        var tiposAntes = _mapa.Palette.NodeTypes.ToList();
        var editor = Editor(BuiltInStyleIds.CentralNode);
        editor.SelectedType!.Name = "Raíz";
        editor.AddCommand.Execute(null);
        editor.SelectedType!.Name = "Aviso";

        var comando = editor.BuildCommand();
        var compuesto = Assert.IsType<CompositeCommand>(comando);
        Assert.Equal("Modificar los tipos de nodo", compuesto.Description);
        _historial.Execute(compuesto);

        Assert.Equal("Raíz", _mapa.Palette.FindNodeType(BuiltInStyleIds.CentralNode)!.Name);
        Assert.Contains(_mapa.Palette.NodeTypes, t => t.Name == "Aviso");

        _historial.Undo();
        Assert.Equal(tiposAntes, _mapa.Palette.NodeTypes);

        _historial.Redo();
        Assert.Equal(tiposAntes.Count + 1, _mapa.Palette.NodeTypes.Count);
    }

    [Fact]
    public void DuplicateCommand_CopiaElEstiloConOtroNombre()
    {
        var editor = Editor(BuiltInStyleIds.CentralNode);

        editor.DuplicateCommand.Execute(null);

        var copia = editor.SelectedType!;
        Assert.True(copia.IsNew);
        Assert.Equal("Central (copia)", copia.Name);
        var central = _mapa.Palette.FindNodeType(BuiltInStyleIds.CentralNode)!;
        Assert.Equal(central with { Id = copia.Id, Name = copia.Name }, copia.ToNodeType());
    }

    [Fact]
    public void DeleteCommand_TiposPredeterminados_NoSePuedenBorrar()
    {
        var editor = Editor(BuiltInStyleIds.SecondaryNode);

        Assert.False(editor.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteCommand_TipoUsado_PideConfirmacionYSusNodosPasanASecundario()
    {
        var aviso = new NodeType { Id = "nodo.aviso", Name = "Aviso", Shape = ShapeIds.Diamond };
        _historial.Execute(new AddNodeTypeCommand(_mapa, aviso));
        var nodo = Hijo("A");
        _historial.Execute(new SetNodeTypeCommand(_mapa, [nodo.Id], aviso.Id));
        var editor = Editor(aviso.Id);

        editor.DeleteCommand.Execute(null);

        Assert.Single(_dialogos.Confirmaciones);
        Assert.Contains("Secundario", _dialogos.Confirmaciones[0], StringComparison.Ordinal);
        Assert.DoesNotContain(editor.Types, t => t.Id == aviso.Id);
        _historial.Execute(editor.BuildCommand()!);
        Assert.Null(_mapa.Palette.FindNodeType(aviso.Id));
        Assert.Equal(BuiltInStyleIds.SecondaryNode, nodo.NodeTypeId);

        _historial.Undo();
        Assert.Equal(aviso, _mapa.Palette.FindNodeType(aviso.Id));
        Assert.Equal(aviso.Id, nodo.NodeTypeId);
    }

    [Fact]
    public void DeleteCommand_ElUsuarioNoConfirma_NoBorraNada()
    {
        _historial.Execute(new AddNodeTypeCommand(_mapa, new NodeType { Id = "nodo.aviso", Name = "Aviso" }));
        var nodo = Hijo("A");
        _historial.Execute(new SetNodeTypeCommand(_mapa, [nodo.Id], "nodo.aviso"));
        _dialogos.Respuesta = false;
        var editor = Editor("nodo.aviso");

        editor.DeleteCommand.Execute(null);

        Assert.Contains(editor.Types, t => t.Id == "nodo.aviso");
        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void DeleteCommand_TipoNuevoSinAceptar_DesapareceSinComando()
    {
        var editor = Editor();
        editor.AddCommand.Execute(null);

        editor.DeleteCommand.Execute(null);

        Assert.Empty(_dialogos.Confirmaciones);
        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void ResetCommand_DevuelveElTipoPredeterminadoASusValores()
    {
        _historial.Execute(new UpdateNodeTypeCommand(_mapa, _mapa.Palette.FindNodeType(BuiltInStyleIds.MainNode)! with { Name = "Rama", FontSize = 30 }));
        var editor = Editor(BuiltInStyleIds.MainNode);

        editor.ResetCommand.Execute(null);

        var predeterminado = StylePalette.DefaultNodeTypes.Single(t => t.Id == BuiltInStyleIds.MainNode);
        Assert.Equal(predeterminado, editor.SelectedType!.ToNodeType());
    }

    [Fact]
    public void ToNodeType_ValoresFueraDeRango_SeAcotan()
    {
        var editor = Editor(BuiltInStyleIds.SecondaryNode);
        var tipo = editor.SelectedType!;
        tipo.Name = "   ";
        tipo.FontSize = -3;
        tipo.BorderThickness = double.NaN;
        tipo.MinWidth = 300;
        tipo.MaxWidth = 100;
        tipo.FontFamily = " ";

        var resultado = tipo.ToNodeType();

        Assert.Equal("Sin nombre", resultado.Name);
        Assert.Equal(4, resultado.FontSize);
        Assert.Equal(0, resultado.BorderThickness);
        Assert.Equal(300, resultado.MaxWidth);
        Assert.Equal("Segoe UI", resultado.FontFamily);
    }

    [Fact]
    public void Tipo_SinTocar_ConValoresFueraDeRango_NoSeConsideraModificado()
    {
        _historial.Execute(new UpdateNodeTypeCommand(_mapa, _mapa.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode)! with { FontSize = -5 }));

        var editor = Editor();

        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void Shapes_FormaNoRegistrada_SeConservaEnLaLista()
    {
        _historial.Execute(new AddNodeTypeCommand(_mapa, new NodeType { Id = "nodo.flujo", Name = "Decisión", Shape = "flujo.decision" }));

        var editor = Editor("nodo.flujo");

        Assert.Contains(editor.Shapes, s => s.Value == "flujo.decision");
        Assert.Equal("flujo.decision", editor.SelectedType!.ToNodeType().Shape);
    }

    [Fact]
    public void Preview_AvisaCuandoCambiaUnaPropiedad()
    {
        var editor = Editor(BuiltInStyleIds.SecondaryNode);
        var cambios = new List<string?>();
        editor.SelectedType!.PropertyChanged += (_, e) => cambios.Add(e.PropertyName);

        editor.SelectedType.TextColor.Color = new ColorRgba(9, 9, 9);

        Assert.Contains(nameof(NodeTypeEditorItem.Preview), cambios);
        Assert.Equal(new ColorRgba(9, 9, 9), editor.SelectedType.Preview.TextColor);
    }

    [Fact]
    public void AcceptYCancel_PidenCerrarConElResultado()
    {
        var editor = Editor();
        var resultados = new List<bool>();
        editor.CloseRequested += (_, aceptado) => resultados.Add(aceptado);

        editor.AcceptCommand.Execute(null);
        editor.CancelCommand.Execute(null);

        Assert.Equal([true, false], resultados);
    }
}
