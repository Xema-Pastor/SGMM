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
        Assert.NotNull(paleta.FindNodeType(BuiltInStyleIds.StandardNode));
        Assert.NotNull(paleta.FindNodeType(BuiltInStyleIds.PlainTextNode));
        Assert.NotNull(paleta.FindConnectorType(BuiltInStyleIds.HierarchicalConnector));
        Assert.NotNull(paleta.FindConnectorType(BuiltInStyleIds.FreeConnector));
        Assert.NotNull(paleta.FindGroupType(BuiltInStyleIds.DefaultGroup));
    }

    [Fact]
    public void CreateDefault_EstiloDeTexto_NoTieneContorno()
    {
        Assert.Equal(ShapeKind.None, StylePalette.CreateDefault().FindNodeType(BuiltInStyleIds.PlainTextNode)!.Shape);
    }

    [Fact]
    public void AddNodeType_IdNuevo_LoAnade()
    {
        var paleta = StylePalette.CreateDefault();
        var riesgo = new NodeType { Id = "nodo.riesgo", Name = "Riesgo", Shape = ShapeKind.Hexagon };

        paleta.AddNodeType(riesgo);

        Assert.Same(riesgo, paleta.FindNodeType("nodo.riesgo"));
    }

    [Fact]
    public void AddNodeType_IdRepetido_LanzaExcepcion()
    {
        var paleta = StylePalette.CreateDefault();
        var cantidad = paleta.NodeTypes.Count;

        Assert.Throws<InvalidOperationException>(() =>
            paleta.AddNodeType(new NodeType { Id = BuiltInStyleIds.StandardNode, Name = "Otro" }));
        Assert.Equal(cantidad, paleta.NodeTypes.Count);
    }

    [Fact]
    public void ReplaceNodeType_IdExistente_LoSustituyeYDevuelveElAnterior()
    {
        var paleta = StylePalette.CreateDefault();
        var anterior = paleta.FindNodeType(BuiltInStyleIds.StandardNode)!;
        var nuevo = anterior with { Fill = new ColorRgba(255, 230, 150) };

        var devuelto = paleta.ReplaceNodeType(nuevo);

        Assert.Same(anterior, devuelto);
        Assert.Same(nuevo, paleta.FindNodeType(BuiltInStyleIds.StandardNode));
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
        paleta.ReplaceGroupType(grupo with { Shape = ShapeKind.Rectangle });

        Assert.NotNull(paleta.FindConnectorType("conector.critico"));
        Assert.NotNull(paleta.FindGroupType("grupo.fase"));
        Assert.Equal(3, paleta.FindConnectorType(BuiltInStyleIds.HierarchicalConnector)!.Thickness);
        Assert.Equal(ShapeKind.Rectangle, paleta.FindGroupType(BuiltInStyleIds.DefaultGroup)!.Shape);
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
    }
}
