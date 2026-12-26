using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Tests.Styles;

public class StylePaletteTests
{
    [Fact]
    public void CreateDefault_Paleta_ContieneTodosLosEstilosIntegrados()
    {
        var paleta = StylePalette.CreateDefault();

        Assert.NotNull(paleta.FindNodeType(BuiltInStyleIds.CentralNode));
        Assert.NotNull(paleta.FindNodeType(BuiltInStyleIds.MainNode));
        Assert.NotNull(paleta.FindNodeType(BuiltInStyleIds.SecondaryNode));
        Assert.NotNull(paleta.FindNodeType(BuiltInStyleIds.PlainTextNode));
        Assert.NotNull(paleta.FindConnectorType(BuiltInStyleIds.HierarchicalConnector));
        Assert.NotNull(paleta.FindConnectorType(BuiltInStyleIds.FreeConnector));
        Assert.NotNull(paleta.FindGroupType(BuiltInStyleIds.DefaultGroup));
    }

    [Fact]
    public void CreateDefault_EstiloDeTexto_NoTieneContorno()
    {
        Assert.Equal(ShapeIds.None, StylePalette.CreateDefault().FindNodeType(BuiltInStyleIds.PlainTextNode)!.Shape);
    }

    [Fact]
    public void AddNodeType_IdNuevo_LoAnade()
    {
        var paleta = StylePalette.CreateDefault();
        var riesgo = new NodeType { Id = "nodo.riesgo", Name = "Riesgo", Shape = ShapeIds.Hexagon };

        paleta.AddNodeType(riesgo);

        Assert.Same(riesgo, paleta.FindNodeType("nodo.riesgo"));
    }

    [Fact]
    public void RemoveYInsertNodeType_DevuelveLaPosicionYLaRecupera()
    {
        var paleta = StylePalette.CreateDefault();
        var riesgo = new NodeType { Id = "nodo.riesgo", Name = "Riesgo" };
        paleta.InsertNodeType(2, riesgo);

        var (quitado, posicion) = paleta.RemoveNodeType("nodo.riesgo");
        Assert.Same(riesgo, quitado);
        Assert.Equal(2, posicion);
        Assert.Null(paleta.FindNodeType("nodo.riesgo"));

        paleta.InsertNodeType(posicion, quitado);
        Assert.Same(riesgo, paleta.NodeTypes[2]);
        Assert.Throws<InvalidOperationException>(() => paleta.InsertNodeType(0, riesgo));
    }

    [Fact]
    public void RemoveNodeType_IntegradoOInexistente_LanzaExcepcion()
    {
        var paleta = StylePalette.CreateDefault();

        Assert.Throws<InvalidOperationException>(() => paleta.RemoveNodeType(BuiltInStyleIds.MainNode));
        Assert.Throws<KeyNotFoundException>(() => paleta.RemoveNodeType("no.existe"));
        Assert.Equal(4, paleta.NodeTypes.Count);
    }

    [Fact]
    public void DefaultNodeTypes_TiposIntegrados_TienenValoresCoherentes()
    {
        Assert.Equal(4, StylePalette.DefaultNodeTypes.Count);
        Assert.All(StylePalette.DefaultNodeTypes, t =>
        {
            Assert.True(ShapeIds.IsValid(t.Shape));
            Assert.InRange(t.FontSize, 8, 40);
            Assert.True(t.MaxWidth > t.MinWidth);
        });
        Assert.True(BuiltInStyleIds.IsLevelNodeType(BuiltInStyleIds.MainNode));
        Assert.False(BuiltInStyleIds.IsLevelNodeType(BuiltInStyleIds.CentralNode));
    }

    [Fact]
    public void AddNodeType_IdRepetido_LanzaExcepcion()
    {
        var paleta = StylePalette.CreateDefault();
        var cantidad = paleta.NodeTypes.Count;

        Assert.Throws<InvalidOperationException>(() =>
            paleta.AddNodeType(new NodeType { Id = BuiltInStyleIds.SecondaryNode, Name = "Otro" }));
        Assert.Equal(cantidad, paleta.NodeTypes.Count);
    }

    [Fact]
    public void ReplaceNodeType_IdExistente_LoSustituyeYDevuelveElAnterior()
    {
        var paleta = StylePalette.CreateDefault();
        var anterior = paleta.FindNodeType(BuiltInStyleIds.SecondaryNode)!;
        var nuevo = anterior with { Fill = new ColorRgba(255, 230, 150) };

        var devuelto = paleta.ReplaceNodeType(nuevo);

        Assert.Same(anterior, devuelto);
        Assert.Same(nuevo, paleta.FindNodeType(BuiltInStyleIds.SecondaryNode));
    }

    [Fact]
    public void ReplaceNodeType_IdInexistente_LanzaExcepcion()
    {
        var paleta = StylePalette.CreateDefault();

        Assert.Throws<KeyNotFoundException>(() => paleta.ReplaceNodeType(new NodeType { Id = "no.existe", Name = "X" }));
    }

    [Fact]
    public void AddYReplace_ConectoresYGrupos_FuncionanIgualQueConNodos()
    {
        var paleta = StylePalette.CreateDefault();
        paleta.AddConnectorType(new ConnectorType { Id = "conector.critico", Name = "Crítico" });
        paleta.AddGroupType(new GroupType { Id = "grupo.fase", Name = "Fase" });

        var rama = paleta.FindConnectorType(BuiltInStyleIds.HierarchicalConnector)!;
        paleta.ReplaceConnectorType(rama with { Thickness = 3 });
        var grupo = paleta.FindGroupType(BuiltInStyleIds.DefaultGroup)!;
        paleta.ReplaceGroupType(grupo with { Shape = ShapeIds.Rectangle });

        Assert.NotNull(paleta.FindConnectorType("conector.critico"));
        Assert.NotNull(paleta.FindGroupType("grupo.fase"));
        Assert.Equal(3, paleta.FindConnectorType(BuiltInStyleIds.HierarchicalConnector)!.Thickness);
        Assert.Equal(ShapeIds.Rectangle, paleta.FindGroupType(BuiltInStyleIds.DefaultGroup)!.Shape);
        Assert.Throws<InvalidOperationException>(() =>
            paleta.AddGroupType(new GroupType { Id = "grupo.fase", Name = "Repetido" }));
    }

    [Fact]
    public void MapaNuevo_TodosLosEstilosQueUsa_EstanEnSuPaleta()
    {
        var mapa = MindMap.Create("Central", "Ana");
        var hijo = mapa.AddChild(mapa.Root.Id, "Hijo");
        var texto = mapa.AddChild(mapa.Root.Id, "Texto", NodeKind.PlainText);
        mapa.AddConnector(hijo.Id, texto.Id);
        mapa.AddGroup([hijo.Id]);

        Assert.All(mapa.Nodes, n => Assert.NotNull(mapa.Palette.FindNodeType(n.NodeTypeId)));
        Assert.All(mapa.Connectors, c => Assert.NotNull(mapa.Palette.FindConnectorType(c.ConnectorTypeId)));
        Assert.All(mapa.Groups, g => Assert.NotNull(mapa.Palette.FindGroupType(g.GroupTypeId)));
    }

    [Fact]
    public void GeneralSettings_PorDefecto_FondoBlancoSinCuadriculaYTemaDelSistema()
    {
        var ajustes = new GeneralSettings();

        Assert.Equal(ColorRgba.White, ajustes.Background);
        Assert.False(ajustes.Grid.IsVisible);
        Assert.Equal(MenuTheme.System, ajustes.MenuTheme);
        Assert.Equal(GeneralSettings.DefaultSelectionColor, ajustes.SelectionColor);
    }
}
