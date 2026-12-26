using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

public sealed class ConnectorTypesViewModelTests
{
    private readonly DialogosDePrueba _dialogos = new();
    private readonly MindMap _mapa = MindMap.Create("Mapa", "Pruebas");
    private readonly UndoRedoStack _historial = new();

    private ConnectorTypesViewModel Editor(string? seleccionado = null) =>
        new(_mapa, StyleOptions.Minimal, _dialogos, seleccionado);

    private static ConnectorTypeEditorItem Tipo(ConnectorTypesViewModel editor, string id) => editor.Types.Single(t => t.Id == id);

    private Node Hijo(string texto)
    {
        var comando = new AddChildNodeCommand(_mapa, _mapa.Root.Id, texto, new Point2D(0, 0));
        _historial.Execute(comando);
        return comando.CreatedNode!;
    }

    private Connector Conexion(Node origen, Node destino)
    {
        var comando = new AddFreeConnectorCommand(_mapa, origen.Id, destino.Id);
        _historial.Execute(comando);
        return comando.CreatedConnector!;
    }

    [Fact]
    public void Constructor_MuestraLosTiposPredeterminadosConSuUso()
    {
        var a = Hijo("A");
        var b = Hijo("B");
        Conexion(a, b);

        var editor = Editor();

        Assert.Equal(_mapa.Palette.ConnectorTypes.Select(t => t.Id), editor.Types.Select(t => t.Id));
        Assert.Equal("Jerárquico", Tipo(editor, BuiltInStyleIds.HierarchicalConnector).Name);
        Assert.Equal("Relación", Tipo(editor, BuiltInStyleIds.FreeConnector).Name);
        Assert.Equal(2, Tipo(editor, BuiltInStyleIds.HierarchicalConnector).UsageCount);
        Assert.Equal(1, Tipo(editor, BuiltInStyleIds.FreeConnector).UsageCount);
        Assert.Same(editor.Types[0], editor.SelectedType);
    }

    [Fact]
    public void Constructor_ConTipoIndicado_LoSelecciona()
    {
        var editor = Editor(BuiltInStyleIds.FreeConnector);

        Assert.Equal(BuiltInStyleIds.FreeConnector, editor.SelectedType!.Id);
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
        var antes = _mapa.Palette.FindConnectorType(BuiltInStyleIds.HierarchicalConnector);
        var editor = Editor(BuiltInStyleIds.HierarchicalConnector);
        editor.SelectedType!.Routing = ConnectorRouting.OrgChart;
        editor.SelectedType.CornerRadius = 12;
        editor.SelectedType.StartCap = LineCap.Diamond;
        editor.SelectedType.StartCapSize = 14;
        editor.SelectedType.LineStyle = LineStyle.Dotted;
        editor.SelectedType.Color.Color = new ColorRgba(1, 2, 3);
        editor.SelectedType.LabelIsBold = true;

        var comando = editor.BuildCommand();
        Assert.IsType<UpdateConnectorTypeCommand>(comando);
        _historial.Execute(comando);

        var despues = _mapa.Palette.FindConnectorType(BuiltInStyleIds.HierarchicalConnector)!;
        Assert.Equal(ConnectorRouting.OrgChart, despues.Routing);
        Assert.Equal(12, despues.CornerRadius);
        Assert.Equal(LineCap.Diamond, despues.StartCap);
        Assert.Equal(14, despues.StartCapSize);
        Assert.Equal(LineStyle.Dotted, despues.LineStyle);
        Assert.Equal(new ColorRgba(1, 2, 3), despues.Color);
        Assert.True(despues.LabelIsBold);

        _historial.Undo();
        Assert.Equal(antes, _mapa.Palette.FindConnectorType(BuiltInStyleIds.HierarchicalConnector));
    }

    [Fact]
    public void BuildCommand_ValorCambiadoYDevueltoAlOriginal_NoHayCambios()
    {
        var editor = Editor();
        var original = editor.SelectedType!.Thickness;
        editor.SelectedType.Thickness = 7;
        editor.SelectedType.Thickness = original;

        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void AddYModificar_AlAceptar_UnSoloPasoDeDeshacer()
    {
        var editor = Editor();
        editor.AddCommand.Execute(null);
        var nuevo = editor.SelectedType!;
        Assert.True(nuevo.IsNew);
        Assert.Equal("Tipo nuevo", nuevo.Name);
        nuevo.EndCap = LineCap.Square;
        Tipo(editor, BuiltInStyleIds.FreeConnector).Thickness = 3;

        _historial.Execute(editor.BuildCommand()!);

        Assert.Equal(3, _mapa.Palette.ConnectorTypes.Count);
        Assert.Equal(LineCap.Square, _mapa.Palette.FindConnectorType(nuevo.Id)!.EndCap);
        Assert.Equal(3, _mapa.Palette.FindConnectorType(BuiltInStyleIds.FreeConnector)!.Thickness);

        _historial.Undo();
        Assert.Equal(StylePalette.DefaultConnectorTypes, _mapa.Palette.ConnectorTypes);
    }

    [Fact]
    public void DuplicateCommand_CopiaElEstiloConOtroNombre()
    {
        var editor = Editor(BuiltInStyleIds.FreeConnector);

        editor.DuplicateCommand.Execute(null);

        var copia = editor.SelectedType!;
        Assert.NotEqual(BuiltInStyleIds.FreeConnector, copia.Id);
        Assert.NotEqual("Relación", copia.Name);
        var original = _mapa.Palette.FindConnectorType(BuiltInStyleIds.FreeConnector)!;
        Assert.Equal(original with { Id = copia.Id, Name = copia.Name }, copia.ToConnectorType());
    }

    [Fact]
    public void DeleteCommand_TiposPredeterminados_NoSePuedenBorrar()
    {
        var editor = Editor(BuiltInStyleIds.HierarchicalConnector);
        Assert.False(editor.DeleteCommand.CanExecute(null));

        editor.SelectedType = Tipo(editor, BuiltInStyleIds.FreeConnector);
        Assert.False(editor.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteCommand_TipoUsado_PideConfirmacionYSusConectoresVuelvenALosPredeterminados()
    {
        var a = Hijo("A");
        var b = Hijo("B");
        var conexion = Conexion(a, b);
        var propio = StylePalette.DefaultConnectorTypes[1] with { Id = "conector.propio", Name = "Propio" };
        _historial.Execute(new AddConnectorTypeCommand(_mapa, propio));
        var rama = _mapa.FindHierarchicalConnector(a.Id)!;
        _historial.Execute(new SetConnectorTypeCommand(_mapa, [rama.Id, conexion.Id], propio.Id));

        var editor = Editor(propio.Id);
        editor.DeleteCommand.Execute(null);

        Assert.Single(_dialogos.Confirmaciones);
        Assert.DoesNotContain(editor.Types, t => t.Id == propio.Id);
        _historial.Execute(editor.BuildCommand()!);
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, rama.ConnectorTypeId);
        Assert.Equal(BuiltInStyleIds.FreeConnector, conexion.ConnectorTypeId);

        _historial.Undo();
        Assert.Equal(propio.Id, rama.ConnectorTypeId);
        Assert.Equal(propio.Id, conexion.ConnectorTypeId);
    }

    [Fact]
    public void DeleteCommand_ElUsuarioNoConfirma_NoBorraNada()
    {
        var conexion = Conexion(Hijo("A"), Hijo("B"));
        _historial.Execute(new AddConnectorTypeCommand(_mapa, StylePalette.DefaultConnectorTypes[1] with { Id = "conector.propio", Name = "Propio" }));
        _historial.Execute(new SetConnectorTypeCommand(_mapa, [conexion.Id], "conector.propio"));
        _dialogos.Respuesta = false;

        var editor = Editor("conector.propio");
        editor.DeleteCommand.Execute(null);

        Assert.Contains(editor.Types, t => t.Id == "conector.propio");
        Assert.Null(editor.BuildCommand());
    }

    [Fact]
    public void ResetCommand_DevuelveElTipoPredeterminadoASusValores()
    {
        _historial.Execute(new UpdateConnectorTypeCommand(_mapa, StylePalette.DefaultConnectorTypes[0] with { Thickness = 5 }));
        var editor = Editor(BuiltInStyleIds.HierarchicalConnector);
        Assert.True(editor.ResetCommand.CanExecute(null));

        editor.ResetCommand.Execute(null);

        Assert.Equal(StylePalette.DefaultConnectorTypes[0], editor.SelectedType!.ToConnectorType());
    }

    [Fact]
    public void ToConnectorType_ValoresFueraDeRango_SeAcotan()
    {
        var editor = Editor();
        var tipo = editor.SelectedType!;
        tipo.Thickness = 500;
        tipo.CornerRadius = -3;
        tipo.StartCapSize = 0;
        tipo.EndCapSize = 1000;
        tipo.LabelFontSize = 1;

        var resultado = tipo.ToConnectorType();

        Assert.Equal(ConnectorTypeEditorItem.MaxThickness, resultado.Thickness);
        Assert.Equal(0, resultado.CornerRadius);
        Assert.InRange(resultado.StartCapSize, 1, 10);
        Assert.InRange(resultado.EndCapSize, 10, 100);
        Assert.InRange(resultado.LabelFontSize, 1, 10);
    }

    [Fact]
    public void HasCornerRadiusYTerminaciones_DependenDelTrazadoYDeLaTerminacion()
    {
        var tipo = Editor().SelectedType!;
        var avisos = new List<string?>();
        tipo.PropertyChanged += (_, e) => avisos.Add(e.PropertyName);

        tipo.Routing = ConnectorRouting.Straight;
        Assert.False(tipo.HasCornerRadius);
        tipo.Routing = ConnectorRouting.Orthogonal;
        Assert.True(tipo.HasCornerRadius);
        tipo.StartCap = LineCap.None;
        Assert.False(tipo.HasStartCap);
        tipo.EndCap = LineCap.OpenArrow;
        Assert.True(tipo.HasEndCap);

        Assert.Contains(nameof(ConnectorTypeEditorItem.HasCornerRadius), avisos);
        Assert.Contains(nameof(ConnectorTypeEditorItem.HasEndCap), avisos);
        Assert.Contains(nameof(ConnectorTypeEditorItem.Preview), avisos);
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
