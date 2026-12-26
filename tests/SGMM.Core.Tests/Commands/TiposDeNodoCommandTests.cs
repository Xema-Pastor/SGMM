using SGMM.Core.Commands;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>Pruebas de los comandos que crean, modifican y borran tipos de nodo de la paleta.</summary>
public class TiposDeNodoCommandTests
{
    private static readonly NodeType Riesgo = new()
    {
        Id = "nodo.riesgo",
        Name = "Riesgo",
        Shape = ShapeIds.Diamond,
        Fill = new ColorRgba(255, 230, 230),
        FillStyle = FillStyle.VerticalGradient,
        FillEnd = new ColorRgba(255, 180, 180),
        BorderStyle = LineStyle.Dotted,
        HasShadow = true,
        TextAlignment = TextAlign.Right,
        MinWidth = 90,
        MinHeight = 30,
        MaxWidth = 150,
    };

    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    // ───────────────────────────── Crear ─────────────────────────────

    [Fact]
    public void AddNodeType_Execute_LoAnadeAlFinal()
    {
        _historial.Execute(new AddNodeTypeCommand(_arbol.Mapa, Riesgo));

        Assert.Same(Riesgo, _arbol.Mapa.Palette.NodeTypes[^1]);
    }

    [Fact]
    public void AddNodeType_UndoRedo_ElEstadoAlterna()
    {
        ComprobarUndoRedo(new AddNodeTypeCommand(_arbol.Mapa, Riesgo));
    }

    [Fact]
    public void AddNodeType_IdRepetidoOVacio_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new AddNodeTypeCommand(_arbol.Mapa, Riesgo with { Id = BuiltInStyleIds.MainNode }));
        Assert.Throws<ArgumentException>(() => new AddNodeTypeCommand(_arbol.Mapa, Riesgo with { Id = " " }));
    }

    [Fact]
    public void AddNodeType_UndoConNodosQueLoUsan_LanzaExcepcion()
    {
        var comando = new AddNodeTypeCommand(_arbol.Mapa, Riesgo);
        comando.Execute();
        new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A.Id], Riesgo.Id).Execute();

        Assert.Throws<InvalidOperationException>(comando.Undo);
    }

    // ───────────────────────────── Modificar ─────────────────────────────

    [Fact]
    public void UpdateNodeType_Execute_CambiaElAspectoDeTodosLosNodosQueLoUsan()
    {
        var secundario = _arbol.Mapa.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode)!;

        _historial.Execute(new UpdateNodeTypeCommand(_arbol.Mapa, secundario with { Shape = ShapeIds.Capsule, FontSize = 20 }));

        Assert.All([_arbol.A1, _arbol.A1a, _arbol.A2], n => Assert.Equal(ShapeIds.Capsule, _arbol.Mapa.GetEffectiveStyle(n.Id).Shape));
        Assert.Equal(20, _arbol.Mapa.GetEffectiveStyle(_arbol.A2.Id).FontSize);
        Assert.NotEqual(ShapeIds.Capsule, _arbol.Mapa.GetEffectiveStyle(_arbol.A.Id).Shape);
    }

    [Fact]
    public void UpdateNodeType_UndoRedo_ElEstadoAlterna()
    {
        var central = _arbol.Mapa.Palette.FindNodeType(BuiltInStyleIds.CentralNode)!;

        ComprobarUndoRedo(new UpdateNodeTypeCommand(_arbol.Mapa, central with { Name = "Raíz", BorderStyle = LineStyle.Dashed, CornerRadius = 0 }));
    }

    [Fact]
    public void UpdateNodeType_TipoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => new UpdateNodeTypeCommand(_arbol.Mapa, Riesgo));
    }

    // ───────────────────────────── Borrar ─────────────────────────────

    [Fact]
    public void RemoveNodeType_Execute_LoQuitaYSusNodosPasanAlDeSustitucion()
    {
        _historial.Execute(new AddNodeTypeCommand(_arbol.Mapa, Riesgo));
        _historial.Execute(new SetNodeTypeCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.A1.Id], Riesgo.Id));

        _historial.Execute(new RemoveNodeTypeCommand(_arbol.Mapa, Riesgo.Id, BuiltInStyleIds.SecondaryNode));

        Assert.Null(_arbol.Mapa.Palette.FindNodeType(Riesgo.Id));
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.A.NodeTypeId);
        Assert.Equal(BuiltInStyleIds.SecondaryNode, _arbol.A1.NodeTypeId);
    }

    [Fact]
    public void RemoveNodeType_UndoRedo_RecuperaLaPosicionYLosNodos()
    {
        _arbol.Mapa.Palette.InsertNodeType(1, Riesgo);
        _arbol.A.NodeTypeId = Riesgo.Id;
        _arbol.A2.NodeTypeId = Riesgo.Id;

        ComprobarUndoRedo(new RemoveNodeTypeCommand(_arbol.Mapa, Riesgo.Id, BuiltInStyleIds.MainNode));
        _historial.Undo();
        Assert.Same(Riesgo, _arbol.Mapa.Palette.NodeTypes[1]);
        Assert.Equal(Riesgo.Id, _arbol.A2.NodeTypeId);
    }

    [Theory]
    [InlineData(BuiltInStyleIds.CentralNode)]
    [InlineData(BuiltInStyleIds.MainNode)]
    [InlineData(BuiltInStyleIds.SecondaryNode)]
    [InlineData(BuiltInStyleIds.PlainTextNode)]
    public void RemoveNodeType_TipoIntegrado_LanzaExcepcion(string id)
    {
        Assert.Throws<InvalidOperationException>(() => new RemoveNodeTypeCommand(_arbol.Mapa, id, BuiltInStyleIds.SecondaryNode));
    }

    [Fact]
    public void RemoveNodeType_SustitucionNoValida_LanzaExcepcion()
    {
        _arbol.Mapa.Palette.AddNodeType(Riesgo);

        Assert.Throws<KeyNotFoundException>(() => new RemoveNodeTypeCommand(_arbol.Mapa, Riesgo.Id, "no.existe"));
        Assert.Throws<KeyNotFoundException>(() => new RemoveNodeTypeCommand(_arbol.Mapa, "no.existe", BuiltInStyleIds.SecondaryNode));
        Assert.Throws<ArgumentException>(() => new RemoveNodeTypeCommand(_arbol.Mapa, Riesgo.Id, Riesgo.Id));
    }

    // ───────────────────────────── Configuración general ─────────────────────────────

    [Fact]
    public void SetGeneralSettings_UndoRedo_ElEstadoAlterna()
    {
        var ajustes = new GeneralSettings
        {
            Background = new ColorRgba(30, 30, 30),
            Grid = new GridSettings { IsVisible = true, Spacing = 32, Color = new ColorRgba(60, 60, 60) },
            MenuTheme = MenuTheme.Dark,
            SelectionColor = new ColorRgba(0, 200, 120),
        };

        ComprobarUndoRedo(new SetGeneralSettingsCommand(_arbol.Mapa, ajustes));
        Assert.Same(ajustes, _arbol.Mapa.Settings);
    }

    // ───────────────────────────── Paso compuesto ─────────────────────────────

    [Fact]
    public void EditorDeTipos_VariosCambiosEnUnPaso_SeDeshacenJuntos()
    {
        var antes = EstadoDelMapa.De(_arbol.Mapa);
        var principal = _arbol.Mapa.Palette.FindNodeType(BuiltInStyleIds.MainNode)!;

        _historial.Execute(new CompositeCommand(
            "Modificar tipos de nodo",
            [
                new AddNodeTypeCommand(_arbol.Mapa, Riesgo),
                new UpdateNodeTypeCommand(_arbol.Mapa, principal with { Fill = new ColorRgba(1, 2, 3) }),
            ]));
        _historial.Execute(new SetNodeTypeCommand(_arbol.Mapa, [_arbol.B.Id], Riesgo.Id));
        _historial.Undo();
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(_arbol.Mapa));
        Assert.False(_historial.CanUndo);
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
