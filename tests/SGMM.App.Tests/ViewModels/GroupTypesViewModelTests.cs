using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

public sealed class GroupTypesViewModelTests
{
    private const string Zona = "grupo.zona";

    private readonly DialogosDePrueba _dialogos = new();
    private readonly MindMap _mapa = MindMap.Create("Mapa", "Pruebas");
    private readonly UndoRedoStack _historial = new();

    private GroupTypesViewModel Editor(string? seleccionado = null) =>
        new(_mapa, StyleOptions.Minimal, _dialogos, seleccionado);

    private static GroupTypeEditorItem Tipo(GroupTypesViewModel editor, string id) => editor.Types.Single(t => t.Id == id);

    private Node Hijo(string texto)
    {
        var comando = new AddChildNodeCommand(_mapa, _mapa.Root.Id, texto, new Point2D(0, 0));
        _historial.Execute(comando);
        return comando.CreatedNode!;
    }

    private Group Grupo(string? tipo = null)
    {
        var comando = new GroupNodesCommand(_mapa, [Hijo("A").Id, Hijo("B").Id]);
        _historial.Execute(comando);
        if (tipo is not null)
        {
            _historial.Execute(new SetGroupTypeCommand(_mapa, [comando.CreatedGroup!.Id], tipo));
        }

        return comando.CreatedGroup!;
    }

    private void AnadirZona() =>
        _historial.Execute(new AddGroupTypeCommand(_mapa, new GroupType { Id = Zona, Name = "Zona", Shape = ShapeIds.Hull }));

    [Fact]
    public void Constructor_MuestraLosTiposConSuUso()
    {
        Grupo();

        var editor = Editor();

        var predeterminado = Assert.Single(editor.Types);
        Assert.Equal(BuiltInStyleIds.DefaultGroup, predeterminado.Id);
        Assert.True(predeterminado.IsBuiltIn);
        Assert.Equal("Predeterminado · 1 grupo", predeterminado.UsageText);
        Assert.Same(predeterminado, editor.SelectedType);
    }

    [Fact]
    public void Constructor_ConTipoIndicado_LoSelecciona()
    {
        AnadirZona();

        Assert.Equal(Zona, Editor(Zona).SelectedType!.Id);
    }

    [Fact]
    public void BuildCommand_SinCambios_DevuelveNulo()
    {
        var editor = Editor();

        Assert.False(editor.HasChanges);
        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void BuildCommand_TipoModificado_ActualizaElTipoYSePuedeDeshacer()
    {
        var editor = Editor();
        var tipo = Tipo(editor, BuiltInStyleIds.DefaultGroup);
        tipo.Shape = ShapeIds.Ellipse;
        tipo.Padding = 20;
        tipo.BorderStyle = LineStyle.Solid;
        tipo.Fill.Color = new ColorRgba(255, 0, 0, 64);
        tipo.TitleIsBold = false;

        _historial.Execute(editor.BuildCommand()!);

        var guardado = _mapa.Palette.FindGroupType(BuiltInStyleIds.DefaultGroup)!;
        Assert.Equal(ShapeIds.Ellipse, guardado.Shape);
        Assert.Equal(20, guardado.Padding);
        Assert.Equal(LineStyle.Solid, guardado.BorderStyle);
        Assert.Equal(new ColorRgba(255, 0, 0, 64), guardado.Fill);
        Assert.False(guardado.TitleIsBold);

        _historial.Undo();
        Assert.Equal(new GroupType { Id = BuiltInStyleIds.DefaultGroup, Name = "Grupo" }, _mapa.Palette.FindGroupType(BuiltInStyleIds.DefaultGroup));
    }

    [Fact]
    public void BuildCommand_ValorCambiadoYDevueltoAlOriginal_NoHayCambios()
    {
        var editor = Editor();
        var tipo = Tipo(editor, BuiltInStyleIds.DefaultGroup);
        var original = tipo.Padding;

        tipo.Padding = 40;
        tipo.Padding = original;

        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void AddYModificar_AlAceptar_UnSoloPasoDeDeshacer()
    {
        var editor = Editor();
        Tipo(editor, BuiltInStyleIds.DefaultGroup).CornerRadius = 4;
        editor.AddCommand.Execute(null);
        var nuevo = editor.SelectedType!;
        nuevo.Name = "Fase";

        _historial.Execute(editor.BuildCommand()!);
        Assert.Equal(2, _mapa.Palette.GroupTypes.Count);
        Assert.Equal("Fase", _mapa.Palette.FindGroupType(nuevo.Id)!.Name);
        Assert.StartsWith("grupo.", nuevo.Id, StringComparison.Ordinal);

        _historial.Undo();
        Assert.Single(_mapa.Palette.GroupTypes);
        Assert.Equal(10, _mapa.Palette.GroupTypes[0].CornerRadius);
    }

    [Fact]
    public void DuplicateCommand_CopiaElEstiloConOtroNombre()
    {
        AnadirZona();
        var editor = Editor(Zona);

        editor.DuplicateCommand.Execute(null);

        var copia = editor.SelectedType!;
        Assert.Equal("Zona (copia)", copia.Name);
        Assert.Equal(ShapeIds.Hull, copia.Shape);
        Assert.NotEqual(Zona, copia.Id);
    }

    [Fact]
    public void DeleteCommand_TipoPredeterminado_NoSePuedeBorrar()
    {
        Assert.False(Editor().DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteCommand_TipoUsado_PideConfirmacionYSusGruposVuelvenAlPredeterminado()
    {
        AnadirZona();
        var grupo = Grupo(Zona);

        var editor = Editor(Zona);
        editor.DeleteCommand.Execute(null);

        Assert.Single(_dialogos.Confirmaciones);
        Assert.DoesNotContain(editor.Types, t => t.Id == Zona);
        _historial.Execute(editor.BuildCommand()!);
        Assert.Equal(BuiltInStyleIds.DefaultGroup, grupo.GroupTypeId);

        _historial.Undo();
        Assert.Equal(Zona, grupo.GroupTypeId);
        Assert.NotNull(_mapa.Palette.FindGroupType(Zona));
    }

    [Fact]
    public void DeleteCommand_ElUsuarioNoConfirma_NoBorraNada()
    {
        AnadirZona();
        Grupo(Zona);
        _dialogos.Respuesta = false;

        var editor = Editor(Zona);
        editor.DeleteCommand.Execute(null);

        Assert.Contains(editor.Types, t => t.Id == Zona);
        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void ResetCommand_DevuelveElTipoPredeterminadoASusValores()
    {
        _historial.Execute(new UpdateGroupTypeCommand(_mapa, new GroupType { Id = BuiltInStyleIds.DefaultGroup, Name = "Otro", Padding = 50 }));
        var editor = Editor();

        editor.ResetCommand.Execute(null);

        Assert.Equal(new GroupType { Id = BuiltInStyleIds.DefaultGroup, Name = "Grupo" }, editor.SelectedType!.ToGroupType());
    }

    [Fact]
    public void ToGroupType_ValoresFueraDeRango_SeAcotan()
    {
        var editor = Editor();
        var tipo = editor.SelectedType!;
        tipo.Name = "  ";
        tipo.Shape = "estrella";
        tipo.BorderThickness = -3;
        tipo.Padding = double.NaN;
        tipo.TitleFontSize = 1000;
        tipo.TitleFontFamily = " ";

        var resultado = tipo.ToGroupType();

        Assert.Equal("Sin nombre", resultado.Name);
        Assert.Equal(ShapeIds.Rectangle, resultado.Shape);
        Assert.Equal(0, resultado.BorderThickness);
        Assert.Equal(0, resultado.Padding);
        Assert.Equal(GroupTypeEditorItem.MaxTitleFontSize, resultado.TitleFontSize);
        Assert.Equal("Segoe UI", resultado.TitleFontFamily);
    }

    [Fact]
    public void HasCornerRadius_SoloEnElRectanguloRedondeado()
    {
        var tipo = Editor().SelectedType!;

        tipo.Shape = ShapeIds.RoundedRectangle;
        Assert.True(tipo.HasCornerRadius);
        tipo.Shape = ShapeIds.Hull;
        Assert.False(tipo.HasCornerRadius);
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
