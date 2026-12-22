using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Tests.Styles;

public class StyleLibraryTests
{
    [Fact]
    public void CreateDefault_Biblioteca_ContieneTodosLosTiposIntegrados()
    {
        var biblioteca = StyleLibrary.CreateDefault();

        Assert.Equal(StyleLibrary.DefaultId, biblioteca.Id);
        Assert.NotNull(biblioteca.FindNodeType(BuiltInStyleIds.CentralNode));
        Assert.NotNull(biblioteca.FindNodeType(BuiltInStyleIds.StandardNode));
        Assert.NotNull(biblioteca.FindNodeType(BuiltInStyleIds.PlainTextNode));
        Assert.NotNull(biblioteca.FindConnectorType(BuiltInStyleIds.HierarchicalConnector));
        Assert.NotNull(biblioteca.FindConnectorType(BuiltInStyleIds.FreeConnector));
        Assert.NotNull(biblioteca.FindGroupType(BuiltInStyleIds.DefaultGroup));
    }

    [Fact]
    public void CreateDefault_Biblioteca_NoRepiteIdentificadores()
    {
        var biblioteca = StyleLibrary.CreateDefault();

        Assert.Equal(biblioteca.NodeTypes.Count, biblioteca.NodeTypes.Select(t => t.Id).Distinct().Count());
        Assert.Equal(biblioteca.ConnectorTypes.Count, biblioteca.ConnectorTypes.Select(t => t.Id).Distinct().Count());
        Assert.Equal(biblioteca.GroupTypes.Count, biblioteca.GroupTypes.Select(t => t.Id).Distinct().Count());
    }

    [Fact]
    public void CreateDefault_MapaNuevo_TodosSusTiposExistenEnLaBiblioteca()
    {
        var biblioteca = StyleLibrary.CreateDefault();
        var mapa = MindMap.Create("Central", "Ana");
        var hijo = mapa.AddChild(mapa.Root.Id, "Hijo");
        var texto = mapa.AddChild(mapa.Root.Id, "Texto", NodeKind.PlainText);
        mapa.AddConnector(hijo.Id, texto.Id);
        mapa.AddGroup([hijo.Id]);

        Assert.All(mapa.Nodes, n => Assert.NotNull(biblioteca.FindNodeType(n.NodeTypeId)));
        Assert.All(mapa.Connectors, c => Assert.NotNull(biblioteca.FindConnectorType(c.ConnectorTypeId)));
        Assert.All(mapa.Groups, g => Assert.NotNull(biblioteca.FindGroupType(g.GroupTypeId)));
    }

    [Fact]
    public void FindNodeType_IdDesconocido_DevuelveNull()
    {
        Assert.Null(StyleLibrary.CreateDefault().FindNodeType("no.existe"));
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
