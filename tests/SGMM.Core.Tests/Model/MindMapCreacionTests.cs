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
    public void Create_MapaNuevo_NoTieneConectoresGruposNiElementosLibres()
    {
        var mapa = MindMap.Create("Proyecto", "Ana");

        Assert.Empty(mapa.Connectors);
        Assert.Empty(mapa.Groups);
        Assert.Empty(mapa.FreeElements);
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
    public void Create_MapaNuevo_ReferenciaLaBibliotecaPredeterminada()
    {
        var mapa = MindMap.Create("Proyecto", "Ana");

        Assert.Equal(StyleLibrary.DefaultId, mapa.StyleLibraryId);
    }

    [Fact]
    public void Create_DosMapas_TienenIdsDistintos()
    {
        var uno = MindMap.Create("Uno", "Ana");
        var otro = MindMap.Create("Otro", "Ana");

        Assert.NotEqual(uno.Id, otro.Id);
        Assert.NotEqual(uno.Root.Id, otro.Root.Id);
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
    [InlineData(NodeKind.Standard, BuiltInStyleIds.StandardNode)]
    [InlineData(NodeKind.PlainText, BuiltInStyleIds.PlainTextNode)]
    public void AddChild_SegunClase_AsignaElTipoVisualPredeterminado(NodeKind clase, string tipoEsperado)
    {
        var mapa = MindMap.Create("Central", "Ana");

        var hijo = mapa.AddChild(mapa.Root.Id, "Hijo", clase);

        Assert.Equal(clase, hijo.Kind);
        Assert.Equal(tipoEsperado, hijo.NodeTypeId);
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
