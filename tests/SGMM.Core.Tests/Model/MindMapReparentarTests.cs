namespace SGMM.Core.Tests.Model;

public class MindMapReparentarTests
{
    private readonly ArbolDePrueba _arbol = new();

    [Fact]
    public void Reparent_NuevoPadreValido_MueveElSubarbolCompleto()
    {
        _arbol.Mapa.Reparent(_arbol.A1.Id, _arbol.B.Id);

        Assert.Equal(_arbol.B.Id, _arbol.A1.ParentId);
        Assert.Equal(["A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
        Assert.Equal(["A1", "A1a"], ArbolDePrueba.Textos(_arbol.Mapa.GetDescendants(_arbol.B.Id)));
        Assert.Equal(["A1a", "A1", "B", "Central"], ArbolDePrueba.Textos(_arbol.Mapa.GetPathToRoot(_arbol.A1a.Id)));
    }

    [Fact]
    public void Reparent_NuevoPadreValido_ActualizaElConectorJerarquico()
    {
        var conector = _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id)!;

        _arbol.Mapa.Reparent(_arbol.A1.Id, _arbol.B.Id);

        Assert.Same(conector, _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id));
        Assert.Equal(_arbol.B.Id, conector.SourceId);
        Assert.Equal(_arbol.A1.Id, conector.TargetId);
    }

    [Fact]
    public void Reparent_ADescendientePropio_LanzaExcepcionYNoCambiaNada()
    {
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.Reparent(_arbol.A.Id, _arbol.A1a.Id));

        Assert.Equal(_arbol.Central.Id, _arbol.A.ParentId);
        Assert.Equal(["A", "B"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.Central.Id)));
        Assert.Empty(_arbol.Mapa.GetChildren(_arbol.A1a.Id));
    }

    [Fact]
    public void Reparent_ASiMismo_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.Reparent(_arbol.A.Id, _arbol.A.Id));
        Assert.Equal(_arbol.Central.Id, _arbol.A.ParentId);
    }

    [Fact]
    public void Reparent_NodoCentral_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.Reparent(_arbol.Central.Id, _arbol.B.Id));
        Assert.True(_arbol.Central.IsRoot);
    }

    [Fact]
    public void Reparent_PadreInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.Reparent(_arbol.A.Id, Guid.NewGuid()));
        Assert.Equal(_arbol.Central.Id, _arbol.A.ParentId);
    }

    [Fact]
    public void Reparent_MismoPadreConPosicion_ReordenaLosHermanos()
    {
        _arbol.Mapa.Reparent(_arbol.B.Id, _arbol.Central.Id, index: 0);

        Assert.Equal(["B", "A"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.Central.Id)));
    }

    [Fact]
    public void Reparent_PosicionFueraDeRango_LanzaExcepcionYNoCambiaNada()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _arbol.Mapa.Reparent(_arbol.B.Id, _arbol.A.Id, index: 3));

        Assert.Equal(_arbol.Central.Id, _arbol.B.ParentId);
        Assert.Equal(["A1", "A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.A.Id)));
    }

    [Fact]
    public void CanReparent_SegunDestino_IndicaSiEsValido()
    {
        Assert.True(_arbol.Mapa.CanReparent(_arbol.A1.Id, _arbol.B.Id));
        Assert.True(_arbol.Mapa.CanReparent(_arbol.B.Id, _arbol.A1a.Id));
        Assert.False(_arbol.Mapa.CanReparent(_arbol.A.Id, _arbol.A1a.Id));
        Assert.False(_arbol.Mapa.CanReparent(_arbol.A.Id, _arbol.A.Id));
        Assert.False(_arbol.Mapa.CanReparent(_arbol.Central.Id, _arbol.B.Id));
        Assert.False(_arbol.Mapa.CanReparent(_arbol.A.Id, Guid.NewGuid()));
        Assert.False(_arbol.Mapa.CanReparent(Guid.NewGuid(), _arbol.A.Id));
    }
}
