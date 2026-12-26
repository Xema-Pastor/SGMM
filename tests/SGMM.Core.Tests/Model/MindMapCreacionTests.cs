using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Tests.Model;

public class MindMapCreacionTests
{
    [Fact]
    public void Create_MapaNuevo_TieneUnUnicoNodoCentral()
    {
        var mapa = MindMap.Create("Proyecto", "Ana");

        var nodo = Assert.Single(mapa.Nodes);
        Assert.Same(mapa.Root, nodo);
        Assert.True(nodo.IsRoot);
        Assert.Null(nodo.ParentId);
    }

    [Fact]
    public void Create_MapaNuevo_NoTieneConectoresNiGrupos()
    {
        var mapa = MindMap.Create("Proyecto", "Ana");

        Assert.Empty(mapa.Connectors);
        Assert.Empty(mapa.Groups);
    }

    [Fact]
    public void Create_NodoCentral_TieneElTituloYElTipoCentral()
    {
        var mapa = MindMap.Create("Proyecto", "Ana");

        Assert.Equal("Proyecto", mapa.Root.Text);
        Assert.Equal(NodeKind.Standard, mapa.Root.Kind);
        Assert.Equal(BuiltInStyleIds.CentralNode, mapa.Root.NodeTypeId);
        Assert.True(mapa.Root.Size.IsAuto);
        Assert.Empty(mapa.Root.Links);
    }

    [Fact]
    public void Create_ConReloj_RellenaMetadatos()
    {
        var ahora = new DateTimeOffset(2026, 12, 22, 10, 30, 0, TimeSpan.Zero);

        var mapa = MindMap.Create("Proyecto", "Ana", new RelojFijo(ahora));

        Assert.Equal("Proyecto", mapa.Title);
        Assert.Equal(new MapMetadata("Ana", ahora, ahora), mapa.Metadata);
    }

    [Fact]
    public void Create_MapaNuevo_TienePaletaInicialYAjustesPorDefecto()
    {
        var mapa = MindMap.Create("Proyecto", "Ana");

        Assert.NotNull(mapa.Palette.FindNodeType(BuiltInStyleIds.CentralNode));
        Assert.Equal(new GeneralSettings(), mapa.Settings);
    }

    [Fact]
    public void Create_DosMapas_TienenIdsYPaletasDistintos()
    {
        var uno = MindMap.Create("Uno", "Ana");
        var otro = MindMap.Create("Otro", "Ana");

        Assert.NotEqual(uno.Id, otro.Id);
        Assert.NotEqual(uno.Root.Id, otro.Root.Id);
        Assert.NotSame(uno.Palette, otro.Palette);
    }

    [Fact]
    public void AddChild_ConEstiloDeLaPaleta_LoAsigna()
    {
        var mapa = MindMap.Create("Central", "Ana");
        mapa.Palette.AddNodeType(new NodeType { Id = "nodo.riesgo", Name = "Riesgo", Shape = ShapeIds.Hexagon });

        var hijo = mapa.AddChild(mapa.Root.Id, "Riesgo", nodeTypeId: "nodo.riesgo");

        Assert.Equal("nodo.riesgo", hijo.NodeTypeId);
    }

    [Fact]
    public void AddChild_EstiloQueNoEstaEnLaPaleta_LanzaExcepcion()
    {
        var mapa = MindMap.Create("Central", "Ana");

        Assert.Throws<KeyNotFoundException>(() => mapa.AddChild(mapa.Root.Id, "Hijo", nodeTypeId: "no.existe"));
        Assert.Single(mapa.Nodes);
    }

    [Fact]
    public void AddChild_Nodo_CreaConectorJerarquicoDesdeElPadre()
    {
        var mapa = MindMap.Create("Central", "Ana");

        var hijo = mapa.AddChild(mapa.Root.Id, "Hijo");

        Assert.Equal(mapa.Root.Id, hijo.ParentId);
        var conector = Assert.Single(mapa.Connectors);
        Assert.True(conector.IsHierarchical);
        Assert.Equal(mapa.Root.Id, conector.SourceId);
        Assert.Equal(hijo.Id, conector.TargetId);
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, conector.ConnectorTypeId);
        Assert.Same(conector, mapa.FindHierarchicalConnector(hijo.Id));
    }

    [Theory]
    [InlineData(NodeKind.Standard, BuiltInStyleIds.MainNode, BuiltInStyleIds.SecondaryNode)]
    [InlineData(NodeKind.PlainText, BuiltInStyleIds.PlainTextNode, BuiltInStyleIds.PlainTextNode)]
    public void AddChild_SegunClaseYNivel_AsignaElTipoPredeterminado(NodeKind clase, string tipoNivel1, string tipoNivel2)
    {
        var mapa = MindMap.Create("Central", "Ana");

        var hijo = mapa.AddChild(mapa.Root.Id, "Hijo", clase);
        var nieto = mapa.AddChild(hijo.Id, "Nieto", clase);

        Assert.Equal(clase, hijo.Kind);
        Assert.Equal(tipoNivel1, hijo.NodeTypeId);
        Assert.Equal(tipoNivel2, nieto.NodeTypeId);
        Assert.Equal(tipoNivel1, mapa.GetDefaultNodeTypeId(mapa.Root.Id, clase));
        Assert.Equal(tipoNivel2, mapa.GetDefaultNodeTypeId(hijo.Id, clase));
    }

    [Fact]
    public void Create_Paleta_TieneLosCuatroTiposPorDefectoEnOrden()
    {
        var mapa = MindMap.Create("Central", "Ana");

        Assert.Equal(["Central", "Principal", "Secundario", "Texto plano"], mapa.Palette.NodeTypes.Select(t => t.Name));
        Assert.Equal(
            [BuiltInStyleIds.CentralNode, BuiltInStyleIds.MainNode, BuiltInStyleIds.SecondaryNode, BuiltInStyleIds.PlainTextNode],
            mapa.Palette.NodeTypes.Select(t => t.Id));
        Assert.All(mapa.Palette.NodeTypes, t => Assert.True(BuiltInStyleIds.IsBuiltInNodeType(t.Id)));
    }

    [Fact]
    public void CountNodesOfType_CuentaLosNodosQueUsanElTipo()
    {
        var arbol = new ArbolDePrueba();

        Assert.Equal(1, arbol.Mapa.CountNodesOfType(BuiltInStyleIds.CentralNode));
        Assert.Equal(2, arbol.Mapa.CountNodesOfType(BuiltInStyleIds.MainNode));
        Assert.Equal(3, arbol.Mapa.CountNodesOfType(BuiltInStyleIds.SecondaryNode));
        Assert.Equal(0, arbol.Mapa.CountNodesOfType("no.existe"));
    }

    [Fact]
    public void AddChild_ConPosicion_InsertaEntreLosHermanos()
    {
        var mapa = MindMap.Create("Central", "Ana");
        mapa.AddChild(mapa.Root.Id, "Primero");
        mapa.AddChild(mapa.Root.Id, "Tercero");

        mapa.AddChild(mapa.Root.Id, "Segundo", index: 1);

        Assert.Equal(["Primero", "Segundo", "Tercero"], ArbolDePrueba.Textos(mapa.GetChildren(mapa.Root.Id)));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void AddChild_PosicionFueraDeRango_LanzaExcepcion(int posicion)
    {
        var mapa = MindMap.Create("Central", "Ana");

        Assert.Throws<ArgumentOutOfRangeException>(() => mapa.AddChild(mapa.Root.Id, "Hijo", index: posicion));
        Assert.Single(mapa.Nodes);
    }

    [Fact]
    public void AddChild_PadreInexistente_LanzaExcepcion()
    {
        var mapa = MindMap.Create("Central", "Ana");

        Assert.Throws<KeyNotFoundException>(() => mapa.AddChild(Guid.NewGuid(), "Huérfano"));
        Assert.Single(mapa.Nodes);
        Assert.Empty(mapa.Connectors);
    }
}
