using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Core.Tests.Model;

public class MindMapBorradoTests
{
    private readonly ArbolDePrueba _arbol = new();

    [Fact]
    public void RemoveNode_NodoCentral_LanzaExcepcionYNoCambiaNada()
    {
        var nodosAntes = _arbol.Mapa.Nodes.Count;

        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.RemoveNode(_arbol.Central.Id));

        Assert.Equal(nodosAntes, _arbol.Mapa.Nodes.Count);
        Assert.True(_arbol.Mapa.ContainsNode(_arbol.Central.Id));
    }

    [Fact]
    public void RemoveNode_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.RemoveNode(Guid.NewGuid()));
    }

    [Fact]
    public void RemoveNode_NodoConDescendientes_BorraTodoElSubarbol()
    {
        _arbol.Mapa.RemoveNode(_arbol.A.Id);

        Assert.Equal(["B", "Central"], ArbolDePrueba.Textos(_arbol.Mapa.Nodes).Order());
        Assert.False(_arbol.Mapa.ContainsNode(_arbol.A1a.Id));
        Assert.Equal(["B"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.Central.Id)));
    }

    [Fact]
    public void RemoveNode_Hoja_SoloBorraEseNodo()
    {
        _arbol.Mapa.RemoveNode(_arbol.A2.Id);

        Assert.Equal(5, _arbol.Mapa.Nodes.Count);
        Assert.False(_arbol.Mapa.ContainsNode(_arbol.A2.Id));
        Assert.Equal(["A1"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
    }

    [Fact]
    public void RemoveNode_NodoConDescendientes_BorraSusConectoresJerarquicos()
    {
        _arbol.Mapa.RemoveNode(_arbol.A.Id);

        var conector = Assert.Single(_arbol.Mapa.Connectors);
        Assert.Equal(_arbol.B.Id, conector.TargetId);
    }

    [Fact]
    public void RemoveNode_ConectorLibreHaciaUnDescendiente_TambienSeBorra()
    {
        var libreAlDescendiente = _arbol.Mapa.AddConnector(_arbol.B.Id, _arbol.A1a.Id);
        var libreAjeno = _arbol.Mapa.AddConnector(_arbol.B.Id, _arbol.Central.Id);

        _arbol.Mapa.RemoveNode(_arbol.A.Id);

        Assert.DoesNotContain(libreAlDescendiente, _arbol.Mapa.Connectors);
        Assert.Contains(libreAjeno, _arbol.Mapa.Connectors);
    }

    [Fact]
    public void RemoveNode_GrupoQueSeQuedaVacio_SeBorra()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A1.Id, _arbol.A1a.Id]);

        _arbol.Mapa.RemoveNode(_arbol.A.Id);

        Assert.DoesNotContain(grupo, _arbol.Mapa.Groups);
    }

    [Fact]
    public void RemoveNode_GrupoConOtrosMiembros_SeConservaSinLosBorrados()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A2.Id, _arbol.B.Id]);

        _arbol.Mapa.RemoveNode(_arbol.A.Id);

        Assert.Contains(grupo, _arbol.Mapa.Groups);
        Assert.Equal([_arbol.B.Id], grupo.MemberIds);
    }

    [Fact]
    public void RemoveNode_GrupoConElementoLibre_SeConservaConElElemento()
    {
        var icono = new FreeIcon(Guid.NewGuid(), Point2D.Origin, new IconRef("basicos", "estrella"), new Size2D(16, 16));
        _arbol.Mapa.AddFreeElement(icono);
        var grupo = _arbol.Mapa.AddGroup([_arbol.B.Id, icono.Id]);

        _arbol.Mapa.RemoveNode(_arbol.B.Id);

        Assert.Equal([icono.Id], grupo.MemberIds);
        Assert.Contains(icono, _arbol.Mapa.FreeElements);
    }

    [Fact]
    public void RemoveNode_GrupoAjeno_NoSeToca()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.B.Id]);

        _arbol.Mapa.RemoveNode(_arbol.A.Id);

        Assert.Equal([_arbol.B.Id], grupo.MemberIds);
    }

    [Fact]
    public void RemoveNode_Resultado_DescribeTodoLoQueSeHaBorrado()
    {
        var libre = _arbol.Mapa.AddConnector(_arbol.B.Id, _arbol.A1a.Id);
        var grupoVacio = _arbol.Mapa.AddGroup([_arbol.A1.Id]);
        var grupoReducido = _arbol.Mapa.AddGroup([_arbol.A2.Id, _arbol.B.Id]);

        var borrado = _arbol.Mapa.RemoveNode(_arbol.A.Id);

        Assert.Equal(_arbol.Central.Id, borrado.ParentId);
        Assert.Equal(0, borrado.IndexInParent);
        Assert.Equal(["A", "A1", "A1a", "A2"], ArbolDePrueba.Textos(borrado.Nodes));
        Assert.Equal(5, borrado.Connectors.Count);
        Assert.Contains(libre, borrado.Connectors);
        Assert.Equal([grupoVacio], borrado.RemovedGroups);
        Assert.Equal([grupoReducido.Id], borrado.ShrunkGroupIds);
    }
}
