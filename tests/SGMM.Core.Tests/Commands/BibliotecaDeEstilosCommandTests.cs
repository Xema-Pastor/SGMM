using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

/// <summary>
/// Pruebas de las bibliotecas de estilos (<see cref="StyleLibrary"/>), de su aplicación a un mapa
/// (<see cref="ApplyStyleLibraryCommand"/>) y de los comandos de tipos de grupo que usa.
/// </summary>
public class BibliotecaDeEstilosCommandTests
{
    private static readonly GeneralSettings ConfiguracionOscura = new()
    {
        Background = new ColorRgba(20, 20, 20),
        Grid = new GridSettings { IsVisible = true, Spacing = 32, Color = new ColorRgba(60, 60, 60) },
        MenuTheme = MenuTheme.Dark,
        SelectionColor = new ColorRgba(255, 255, 0),
    };

    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private MindMap Mapa => _arbol.Mapa;

    private static NodeType Tipo(string id, string nombre, ColorRgba fondo) => new() { Id = id, Name = nombre, Fill = fondo };

    /// <summary>Biblioteca con el estilo del mapa de prueba, con otros colores.</summary>
    private StyleLibrary BibliotecaRoja() => StyleLibrary.FromMap(Mapa, "Roja") with
    {
        Settings = ConfiguracionOscura,
        NodeTypes = [.. Mapa.Palette.NodeTypes.Select(t => t with { Fill = new ColorRgba(200, 0, 0) })],
        ConnectorTypes = [.. Mapa.Palette.ConnectorTypes.Select(t => t with { Color = new ColorRgba(200, 0, 0) })],
        GroupTypes = [.. Mapa.Palette.GroupTypes.Select(t => t with { BorderColor = new ColorRgba(200, 0, 0) })],
    };

    // ───────────────────────────── StyleLibrary ─────────────────────────────

    [Fact]
    public void FromMap_CopiaLaPaletaYLaConfiguracion()
    {
        _historial.Execute(new SetGeneralSettingsCommand(Mapa, ConfiguracionOscura));

        var biblioteca = StyleLibrary.FromMap(Mapa, "  Mi estilo ", "  Para informes ");

        Assert.Equal("Mi estilo", biblioteca.Name);
        Assert.Equal("Para informes", biblioteca.Description);
        Assert.Equal(ConfiguracionOscura, biblioteca.Settings);
        Assert.Equal(Mapa.Palette.NodeTypes, biblioteca.NodeTypes);
        Assert.Equal(Mapa.Palette.ConnectorTypes, biblioteca.ConnectorTypes);
        Assert.Equal(Mapa.Palette.GroupTypes, biblioteca.GroupTypes);
    }

    [Fact]
    public void FromMap_DescripcionEnBlanco_QuedaSinDescripcion()
    {
        Assert.Null(StyleLibrary.FromMap(Mapa, "X", "   ").Description);
    }

    [Fact]
    public void FromMap_SinNombre_Lanza()
    {
        Assert.Throws<ArgumentException>(() => StyleLibrary.FromMap(Mapa, " "));
    }

    [Fact]
    public void FromMap_EsUnaCopia_NoCambiaAlCambiarElMapa()
    {
        var biblioteca = StyleLibrary.FromMap(Mapa, "Copia");

        _historial.Execute(new AddNodeTypeCommand(Mapa, Tipo("nodo.extra", "Extra", ColorRgba.Black)));

        Assert.Equal(4, biblioteca.NodeTypes.Count);
    }

    [Theory]
    [InlineData("Relación", "relacion")]
    [InlineData("  Central ", "CENTRAL")]
    [InlineData("Señal", "senal")]
    public void SameName_IgnoraMayusculasTildesYEspacios(string a, string b)
    {
        Assert.True(StyleLibrary.SameName(a, b));
    }

    [Theory]
    [InlineData("Central", "Principal")]
    [InlineData("Central", null)]
    public void SameName_NombresDistintos_Falso(string a, string? b)
    {
        Assert.False(StyleLibrary.SameName(a, b));
    }

    [Fact]
    public void HasSameContent_ComparaLasListasPorValor()
    {
        var a = StyleLibrary.FromMap(Mapa, "X");
        var b = StyleLibrary.FromMap(Mapa, "X");

        Assert.True(a.HasSameContent(b));
        Assert.False(a.HasSameContent(b with { Description = "otra" }));
        Assert.False(a.HasSameContent(b with { NodeTypes = [.. b.NodeTypes.Skip(1)] }));
    }

    // ───────────────────────────── Aplicar ─────────────────────────────

    [Fact]
    public void Execute_TiposConElMismoNombre_TomanLosValoresDeLaBibliotecaYConservanSuId()
    {
        var biblioteca = BibliotecaRoja();

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, biblioteca));

        Assert.Equal(biblioteca.NodeTypes, Mapa.Palette.NodeTypes);
        Assert.Equal(biblioteca.ConnectorTypes, Mapa.Palette.ConnectorTypes);
        Assert.Equal(biblioteca.GroupTypes, Mapa.Palette.GroupTypes);
        Assert.Equal(ConfiguracionOscura, Mapa.Settings);
    }

    [Fact]
    public void Execute_EmparejaPorNombreAunqueElIdSeaOtro()
    {
        _historial.Execute(new AddNodeTypeCommand(Mapa, Tipo("nodo.a1b2", "Riesgo", ColorRgba.White)));
        _historial.Execute(new SetNodeTypeCommand(Mapa, [_arbol.A1.Id], "nodo.a1b2"));
        var biblioteca = new StyleLibrary { Name = "B", NodeTypes = [Tipo("otro.id", "riesgo", new ColorRgba(255, 0, 0))] };

        var comando = new ApplyStyleLibraryCommand(Mapa, biblioteca);
        _historial.Execute(comando);

        Assert.Equal(new ColorRgba(255, 0, 0), Mapa.Palette.FindNodeType("nodo.a1b2")!.Fill);
        Assert.Equal("riesgo", Mapa.Palette.FindNodeType("nodo.a1b2")!.Name);
        Assert.Null(Mapa.Palette.FindNodeType("otro.id"));
        Assert.Equal("nodo.a1b2", _arbol.A1.NodeTypeId);
        Assert.Equal(1, comando.UpdatedTypeCount);
        Assert.Equal(0, comando.AddedTypeCount);
    }

    [Fact]
    public void Execute_TipoIntegradoRenombradoEnLaBiblioteca_SeEmparejaPorSuId()
    {
        var biblioteca = new StyleLibrary
        {
            Name = "B",
            NodeTypes = [Tipo(BuiltInStyleIds.CentralNode, "Tema", new ColorRgba(0, 128, 0))],
        };

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, biblioteca));

        var central = Mapa.Palette.FindNodeType(BuiltInStyleIds.CentralNode)!;
        Assert.Equal("Tema", central.Name);
        Assert.Equal(new ColorRgba(0, 128, 0), central.Fill);
        Assert.Equal(4, Mapa.Palette.NodeTypes.Count);
    }

    [Fact]
    public void Execute_ElNombreTienePrioridadSobreElIdIntegrado()
    {
        // «Principal» de la biblioteca tiene el Id del central, pero en el mapa ya hay un «Principal».
        var biblioteca = new StyleLibrary
        {
            Name = "B",
            NodeTypes = [Tipo(BuiltInStyleIds.CentralNode, "Principal", new ColorRgba(1, 2, 3))],
        };

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, biblioteca));

        Assert.Equal(new ColorRgba(1, 2, 3), Mapa.Palette.FindNodeType(BuiltInStyleIds.MainNode)!.Fill);
        Assert.Equal(StylePalette.DefaultNodeTypes[0], Mapa.Palette.FindNodeType(BuiltInStyleIds.CentralNode));
    }

    [Fact]
    public void Execute_TiposSinPareja_SeAnadenAlFinalConSuId()
    {
        var hito = Tipo("nodo.hito", "Hito", new ColorRgba(255, 200, 0));
        var critico = new ConnectorType { Id = "conector.critico", Name = "Crítico", Color = new ColorRgba(255, 0, 0) };
        var zona = new GroupType { Id = "grupo.zona", Name = "Zona" };
        var biblioteca = new StyleLibrary { Name = "B", NodeTypes = [hito], ConnectorTypes = [critico], GroupTypes = [zona] };

        var comando = new ApplyStyleLibraryCommand(Mapa, biblioteca);
        _historial.Execute(comando);

        Assert.Equal(hito, Mapa.Palette.NodeTypes[^1]);
        Assert.Equal(critico, Mapa.Palette.ConnectorTypes[^1]);
        Assert.Equal(zona, Mapa.Palette.GroupTypes[^1]);
        Assert.Equal(3, comando.AddedTypeCount);
        Assert.Equal(0, comando.UpdatedTypeCount);
    }

    [Fact]
    public void Execute_TipoNuevoConUnIdQueYaUsaOtroTipo_RecibeUnIdNuevo()
    {
        _historial.Execute(new AddNodeTypeCommand(Mapa, Tipo("nodo.hito", "Hito", ColorRgba.White)));
        var biblioteca = new StyleLibrary { Name = "B", NodeTypes = [Tipo("nodo.hito", "Riesgo", ColorRgba.Black)] };

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, biblioteca));

        Assert.Equal("Hito", Mapa.Palette.FindNodeType("nodo.hito")!.Name);
        Assert.Equal("Riesgo", Mapa.Palette.FindNodeType("nodo.hito-2")!.Name);
    }

    [Fact]
    public void Execute_TipoNuevoSinId_RecibeUnIdNuevo()
    {
        var biblioteca = new StyleLibrary { Name = "B", NodeTypes = [Tipo(string.Empty, "Riesgo", ColorRgba.Black)] };

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, biblioteca));

        var riesgo = Mapa.Palette.NodeTypes[^1];
        Assert.Equal("Riesgo", riesgo.Name);
        Assert.StartsWith("nodo.", riesgo.Id, StringComparison.Ordinal);
    }

    [Fact]
    public void Execute_NombreRepetidoEnLaBiblioteca_SoloCuentaElPrimero()
    {
        var biblioteca = new StyleLibrary
        {
            Name = "B",
            NodeTypes = [Tipo("x", "Hito", new ColorRgba(1, 1, 1)), Tipo("y", "HITO", new ColorRgba(2, 2, 2))],
        };

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, biblioteca));

        Assert.Equal(new ColorRgba(1, 1, 1), Mapa.Palette.NodeTypes[^1].Fill);
        Assert.Equal(5, Mapa.Palette.NodeTypes.Count);
    }

    [Fact]
    public void Execute_TiposDelMapaQueNoEstanEnLaBiblioteca_NoCambian()
    {
        var hito = Tipo("nodo.hito", "Hito", new ColorRgba(9, 9, 9));
        _historial.Execute(new AddNodeTypeCommand(Mapa, hito));

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, BibliotecaRoja() with { NodeTypes = [] }));

        Assert.Equal(hito, Mapa.Palette.FindNodeType("nodo.hito"));
        Assert.Equal(StylePalette.DefaultNodeTypes, Mapa.Palette.NodeTypes.Take(4));
    }

    [Fact]
    public void Execute_NoCambiaLosNodosNiLosConectores()
    {
        var tiposDeNodo = Mapa.Nodes.ToDictionary(n => n.Id, n => n.NodeTypeId);
        var tiposDeConector = Mapa.Connectors.ToDictionary(c => c.Id, c => c.ConnectorTypeId);

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, BibliotecaRoja()));

        Assert.Equal(tiposDeNodo, Mapa.Nodes.ToDictionary(n => n.Id, n => n.NodeTypeId));
        Assert.Equal(tiposDeConector, Mapa.Connectors.ToDictionary(c => c.Id, c => c.ConnectorTypeId));
    }

    [Fact]
    public void HasChanges_BibliotecaConElEstiloActual_Falso()
    {
        var comando = new ApplyStyleLibraryCommand(Mapa, StyleLibrary.FromMap(Mapa, "Igual"));

        Assert.False(comando.HasChanges);
        Assert.False(comando.ChangesSettings);
        Assert.Equal(0, comando.UpdatedTypeCount);
        Assert.Equal(0, comando.AddedTypeCount);
    }

    [Fact]
    public void HasChanges_SoloCambiaLaConfiguracion_Verdadero()
    {
        var comando = new ApplyStyleLibraryCommand(Mapa, StyleLibrary.FromMap(Mapa, "X") with { Settings = ConfiguracionOscura });

        Assert.True(comando.HasChanges);
        Assert.True(comando.ChangesSettings);
    }

    [Fact]
    public void Description_LlevaElNombreDeLaBiblioteca()
    {
        Assert.Equal("Aplicar el estilo «Roja»", new ApplyStyleLibraryCommand(Mapa, BibliotecaRoja()).Description);
    }

    [Fact]
    public void ExecuteUndoRedo_DejaElMapaExactamenteComoEstaba()
    {
        _historial.Execute(new AddNodeTypeCommand(Mapa, Tipo("nodo.hito", "Hito", ColorRgba.White)));
        var antes = EstadoDelMapa.De(Mapa);
        var biblioteca = BibliotecaRoja() with
        {
            NodeTypes = [.. BibliotecaRoja().NodeTypes, Tipo("nodo.hito", "Otro", ColorRgba.Black)],
            ConnectorTypes = [.. BibliotecaRoja().ConnectorTypes, new ConnectorType { Id = "c", Name = "Crítico" }],
            GroupTypes = [.. BibliotecaRoja().GroupTypes, new GroupType { Id = "g", Name = "Zona" }],
        };

        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, biblioteca));
        var despues = EstadoDelMapa.De(Mapa);
        _historial.Undo();

        Assert.Equal(antes, EstadoDelMapa.De(Mapa));
        Assert.True(_historial.CanUndo);

        _historial.Redo();

        Assert.Equal(despues, EstadoDelMapa.De(Mapa));
    }

    [Fact]
    public void Execute_EsUnSoloPasoDeDeshacer()
    {
        _historial.Execute(new ApplyStyleLibraryCommand(Mapa, BibliotecaRoja()));

        _historial.Undo();

        Assert.False(_historial.CanUndo);
        Assert.Equal(new GeneralSettings(), Mapa.Settings);
        Assert.Equal(StylePalette.DefaultNodeTypes, Mapa.Palette.NodeTypes);
    }

    // ───────────────────────────── Tipos de grupo ─────────────────────────────

    [Fact]
    public void AddGroupType_ExecuteUndoRedo_AnadeYQuitaElTipo()
    {
        var antes = EstadoDelMapa.De(Mapa);
        var zona = new GroupType { Id = "grupo.zona", Name = "Zona", Fill = new ColorRgba(1, 2, 3, 4) };

        _historial.Execute(new AddGroupTypeCommand(Mapa, zona));
        Assert.Equal(zona, Mapa.Palette.FindGroupType("grupo.zona"));
        var despues = EstadoDelMapa.De(Mapa);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(Mapa));

        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(Mapa));
    }

    [Fact]
    public void AddGroupType_IdQueYaExiste_Lanza()
    {
        Assert.Throws<ArgumentException>(() => new AddGroupTypeCommand(Mapa, new GroupType { Id = BuiltInStyleIds.DefaultGroup, Name = "X" }));
    }

    [Fact]
    public void AddGroupType_Undo_ConGruposQueUsanElTipo_Lanza()
    {
        var zona = new GroupType { Id = "grupo.zona", Name = "Zona" };
        var comando = new AddGroupTypeCommand(Mapa, zona);
        comando.Execute();
        Mapa.AddGroup([_arbol.A.Id], zona.Id);

        Assert.Throws<InvalidOperationException>(comando.Undo);
    }

    [Fact]
    public void UpdateGroupType_ExecuteUndoRedo_CambiaYRestauraElTipo()
    {
        var antes = EstadoDelMapa.De(Mapa);
        var cambiado = Mapa.Palette.FindGroupType(BuiltInStyleIds.DefaultGroup)! with { Name = "Bloque", Padding = 30, BorderStyle = LineStyle.Solid };

        _historial.Execute(new UpdateGroupTypeCommand(Mapa, cambiado));
        Assert.Equal(cambiado, Mapa.Palette.FindGroupType(BuiltInStyleIds.DefaultGroup));
        var despues = EstadoDelMapa.De(Mapa);

        _historial.Undo();
        Assert.Equal(antes, EstadoDelMapa.De(Mapa));

        _historial.Redo();
        Assert.Equal(despues, EstadoDelMapa.De(Mapa));
    }

    [Fact]
    public void UpdateGroupType_TipoQueNoExiste_Lanza()
    {
        Assert.Throws<KeyNotFoundException>(() => new UpdateGroupTypeCommand(Mapa, new GroupType { Id = "nada", Name = "X" }));
    }
}
