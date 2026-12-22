namespace SGMM.Core.Tests.Model;

public class MindMapConsultasTests
{
    private readonly ArbolDePrueba _arbol = new();

    [Fact]
    public void GetChildren_NodoConHijos_DevuelveLosHijosDirectosEnOrden()
    {
        var hijos = _arbol.Mapa.GetChildren(_arbol.A.Id);

        Assert.Equal(["A1", "A2"], ArbolDePrueba.Textos(hijos));
    }

    [Fact]
    public void GetChildren_Hoja_DevuelveListaVacia()
    {
        Assert.Empty(_arbol.Mapa.GetChildren(_arbol.B.Id));
    }

    [Fact]
    public void GetChildren_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.GetChildren(Guid.NewGuid()));
    }

    [Fact]
    public void GetDescendants_Central_DevuelveTodosEnPreorden()
    {
        var descendientes = _arbol.Mapa.GetDescendants(_arbol.Central.Id);

        Assert.Equal(["A", "A1", "A1a", "A2", "B"], ArbolDePrueba.Textos(descendientes));
    }

    [Fact]
    public void GetDescendants_NodoIntermedio_NoIncluyeElPropioNodo()
    {
        var descendientes = _arbol.Mapa.GetDescendants(_arbol.A.Id);

        Assert.Equal(["A1", "A1a", "A2"], ArbolDePrueba.Textos(descendientes));
    }

    [Fact]
    public void GetDescendants_Hoja_DevuelveListaVacia()
    {
        Assert.Empty(_arbol.Mapa.GetDescendants(_arbol.A1a.Id));
    }

    [Fact]
    public void GetPathToRoot_NodoProfundo_VaDelNodoAlCentral()
    {
        var ruta = _arbol.Mapa.GetPathToRoot(_arbol.A1a.Id);

        Assert.Equal(["A1a", "A1", "A", "Central"], ArbolDePrueba.Textos(ruta));
    }

    [Fact]
    public void GetPathToRoot_Central_SoloContieneElCentral()
    {
        var ruta = _arbol.Mapa.GetPathToRoot(_arbol.Central.Id);

        Assert.Same(_arbol.Central, Assert.Single(ruta));
    }

    [Fact]
    public void GetDepth_SegunNivel_DevuelveLaProfundidad()
    {
        Assert.Equal(0, _arbol.Mapa.GetDepth(_arbol.Central.Id));
        Assert.Equal(1, _arbol.Mapa.GetDepth(_arbol.B.Id));
        Assert.Equal(2, _arbol.Mapa.GetDepth(_arbol.A2.Id));
        Assert.Equal(3, _arbol.Mapa.GetDepth(_arbol.A1a.Id));
    }

    [Fact]
    public void GetDepth_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.GetDepth(Guid.NewGuid()));
    }

    [Fact]
    public void IsDescendantOf_SegunRelacion_DevuelveElResultadoCorrecto()
    {
        Assert.True(_arbol.Mapa.IsDescendantOf(_arbol.A1a.Id, _arbol.A.Id));
        Assert.True(_arbol.Mapa.IsDescendantOf(_arbol.A1a.Id, _arbol.Central.Id));
        Assert.False(_arbol.Mapa.IsDescendantOf(_arbol.A.Id, _arbol.A1a.Id));
        Assert.False(_arbol.Mapa.IsDescendantOf(_arbol.B.Id, _arbol.A.Id));
        Assert.False(_arbol.Mapa.IsDescendantOf(_arbol.A.Id, _arbol.A.Id));
    }

    [Fact]
    public void GetNode_IdExistente_DevuelveElNodo()
    {
        Assert.Same(_arbol.A2, _arbol.Mapa.GetNode(_arbol.A2.Id));
        Assert.True(_arbol.Mapa.TryGetNode(_arbol.A2.Id, out var nodo));
        Assert.Same(_arbol.A2, nodo);
    }

    [Fact]
    public void GetNode_IdInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.GetNode(Guid.NewGuid()));
        Assert.False(_arbol.Mapa.TryGetNode(Guid.NewGuid(), out _));
    }
}
