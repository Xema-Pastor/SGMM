using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Core.Tests.Model.DescripcionDeMapa;

namespace SGMM.Core.Tests.Model;

public class MindMapNodosLibresTests
{
    private readonly ArbolDePrueba _arbol = new();

    [Fact]
    public void AddFloatingNode_TextoSimple_EsLibreSinRamaConTipoTextoPlano()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Nota");

        Assert.True(libre.IsFloating);
        Assert.False(libre.IsRoot);
        Assert.Null(libre.ParentId);
        Assert.Equal(NodeKind.PlainText, libre.Kind);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, libre.NodeTypeId);
        Assert.Null(_arbol.Mapa.FindHierarchicalConnector(libre.Id));
        Assert.Equal([libre], _arbol.Mapa.FloatingNodes);
        Assert.Equal(0, _arbol.Mapa.GetDepth(libre.Id));
    }

    [Fact]
    public void AddFloatingNode_Estandar_TipoPrincipal()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Idea", NodeKind.Standard);

        Assert.Equal(BuiltInStyleIds.MainNode, libre.NodeTypeId);
    }

    [Fact]
    public void Central_NoEsLibre()
    {
        Assert.True(_arbol.Central.IsRoot);
        Assert.False(_arbol.Central.IsFloating);
        Assert.False(_arbol.A.IsFloating);
        Assert.Empty(_arbol.Mapa.FloatingNodes);
    }

    [Fact]
    public void AddChild_DeUnNodoLibre_ColgaConRama()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre", NodeKind.Standard);
        var hijo = _arbol.Mapa.AddChild(libre.Id, "Hijo");

        Assert.Equal(libre.Id, hijo.ParentId);
        Assert.NotNull(_arbol.Mapa.FindHierarchicalConnector(hijo.Id));
        Assert.Equal([libre, hijo], _arbol.Mapa.GetPathToRoot(hijo.Id).Reverse());
    }

    [Fact]
    public void RemoveNode_NodoLibreConHijos_LoQuitaYRestoreRemovalLoDevuelveAlMismoSitio()
    {
        var primero = _arbol.Mapa.AddFloatingNode("Primero");
        var libre = _arbol.Mapa.AddFloatingNode("Libre", NodeKind.Standard);
        _arbol.Mapa.AddFloatingNode("Tercero");
        _arbol.Mapa.AddChild(libre.Id, "Hijo");
        var antes = DescripcionDeMapa.Describir(_arbol.Mapa.ToSnapshot());

        var borrado = _arbol.Mapa.RemoveNode(libre.Id);

        Assert.Null(borrado.ParentId);
        Assert.Equal(1, borrado.IndexInParent);
        Assert.Equal(2, _arbol.Mapa.FloatingNodes.Count);
        Assert.False(_arbol.Mapa.ContainsNode(libre.Id));

        _arbol.Mapa.RestoreRemoval(borrado);
        Assert.Equal(antes, DescripcionDeMapa.Describir(_arbol.Mapa.ToSnapshot()));
        Assert.Equal(primero, _arbol.Mapa.FloatingNodes[0]);
    }

    [Fact]
    public void Detach_YAttachFloating_DejanElMapaComoEstaba()
    {
        var antes = DescripcionDeMapa.Describir(_arbol.Mapa.ToSnapshot());

        var (padre, indice, rama, indiceRama) = _arbol.Mapa.Detach(_arbol.A1.Id);

        Assert.True(_arbol.A1.IsFloating);
        Assert.Equal(_arbol.A.Id, padre);
        Assert.Equal(0, indice);
        Assert.Null(_arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id));
        Assert.Equal(["A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
        Assert.Equal(_arbol.A1.Id, _arbol.A1a.ParentId);

        _arbol.Mapa.AttachFloating(_arbol.A1.Id, padre, indice, rama, indiceRama);
        Assert.Equal(antes, DescripcionDeMapa.Describir(_arbol.Mapa.ToSnapshot()));
    }

    [Fact]
    public void AttachFloating_ADescendientePropio_Lanza()
    {
        _arbol.Mapa.Detach(_arbol.A1.Id);
        var rama = new Connector(Guid.NewGuid(), _arbol.A1a.Id, _arbol.A1.Id, BuiltInStyleIds.HierarchicalConnector, isHierarchical: true);

        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.AttachFloating(_arbol.A1.Id, _arbol.A1a.Id, null, rama));
    }

    [Fact]
    public void Detach_NodoCentral_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.Detach(_arbol.Central.Id));
    }

    [Fact]
    public void CanReparent_NodoLibre_Verdadero()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Libre");

        Assert.True(_arbol.Mapa.CanReparent(libre.Id, _arbol.B.Id));
    }

    [Fact]
    public void ToSnapshotYRestore_ConNodosLibres_IdaYVueltaExacta()
    {
        var libre = _arbol.Mapa.AddFloatingNode("Nota");
        libre.Position = new Point2D(300, -40);
        var otro = _arbol.Mapa.AddFloatingNode("Otro", NodeKind.Standard);
        _arbol.Mapa.AddChild(otro.Id, "Hijo del libre");
        var descripcion = _arbol.Mapa.ToSnapshot();

        var restaurado = MindMap.Restore(descripcion);

        Assert.Equal(2, descripcion.FloatingNodes.Count);
        Assert.Null(descripcion.FloatingNodes[0].Branch);
        Assert.Equal(DescripcionDeMapa.Describir(descripcion), DescripcionDeMapa.Describir(restaurado.ToSnapshot()));
        Assert.True(restaurado.GetNode(libre.Id).IsFloating);
        Assert.True(restaurado.Root.IsRoot);
    }

    [Fact]
    public void Restore_NodoLibreConRama_DescartaLaRamaYAvisa()
    {
        var libre = Nodo("Libre");
        var avisos = new List<string>();

        var mapa = MindMap.Restore(Mapa() with { FloatingNodes = [libre] }, avisos);

        Assert.True(mapa.GetNode(libre.Id).IsFloating);
        Assert.Empty(mapa.Connectors);
        Assert.Contains(avisos, a => a.Contains("libre", StringComparison.Ordinal));
    }

    [Fact]
    public void Restore_NodoLibreConIdRepetido_LeAsignaOtroYAvisa()
    {
        var a = Nodo("A");
        var libre = new NodeSnapshot { Id = a.Id, Text = "Libre", NodeTypeId = BuiltInStyleIds.PlainTextNode, Kind = NodeKind.PlainText };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(Mapa(a) with { FloatingNodes = [libre] }, avisos);

        Assert.Single(mapa.FloatingNodes);
        Assert.NotEqual(a.Id, mapa.FloatingNodes[0].Id);
        Assert.NotEmpty(avisos);
    }
}
