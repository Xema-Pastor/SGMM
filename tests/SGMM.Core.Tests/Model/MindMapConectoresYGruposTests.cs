using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Tests.Model;

public class MindMapConectoresYGruposTests
{
    private readonly ArbolDePrueba _arbol = new();

    [Fact]
    public void AddConnector_NodosValidos_CreaConexionLibre()
    {
        var conector = _arbol.Mapa.AddConnector(_arbol.A2.Id, _arbol.B.Id, label: "depende de");

        Assert.False(conector.IsHierarchical);
        Assert.Equal(_arbol.A2.Id, conector.SourceId);
        Assert.Equal(_arbol.B.Id, conector.TargetId);
        Assert.Equal("depende de", conector.Label);
        Assert.Equal(BuiltInStyleIds.FreeConnector, conector.ConnectorTypeId);
        Assert.Empty(conector.ControlPoints);
        Assert.Contains(conector, _arbol.Mapa.GetConnectorsOf(_arbol.B.Id));
    }

    [Fact]
    public void AddConnector_MismoNodo_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.AddConnector(_arbol.B.Id, _arbol.B.Id));
    }

    [Fact]
    public void AddConnector_NodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.AddConnector(_arbol.B.Id, Guid.NewGuid()));
    }

    [Fact]
    public void AddGroup_MiembrosValidos_CreaElGrupo()
    {
        var grupo = _arbol.Mapa.AddGroup([_arbol.A.Id, _arbol.B.Id]);

        Assert.Equal([_arbol.A.Id, _arbol.B.Id], grupo.MemberIds);
        Assert.Equal(BuiltInStyleIds.DefaultGroup, grupo.GroupTypeId);
        Assert.Equal([grupo], _arbol.Mapa.GetGroupsOf(_arbol.A.Id));
    }

    [Fact]
    public void AddGroup_SinMiembros_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.AddGroup([]));
        Assert.Empty(_arbol.Mapa.Groups);
    }

    [Fact]
    public void AddGroup_MiembroRepetido_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => _arbol.Mapa.AddGroup([_arbol.A.Id, _arbol.A.Id]));
    }

    [Fact]
    public void AddGroup_MiembroInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.AddGroup([_arbol.A.Id, Guid.NewGuid()]));
        Assert.Empty(_arbol.Mapa.Groups);
    }

    [Fact]
    public void AddFreeElement_ImagenNueva_SeAnadeAlMapa()
    {
        var imagen = new FreeImage(Guid.NewGuid(), new Point2D(100, 50), new ImageRef("logo.png"), new Size2D(64, 32));

        _arbol.Mapa.AddFreeElement(imagen);

        Assert.Same(imagen, Assert.Single(_arbol.Mapa.FreeElements));
    }

    [Fact]
    public void AddFreeElement_IdRepetido_LanzaExcepcion()
    {
        var icono = new FreeIcon(_arbol.A.Id, Point2D.Origin, new IconRef("basicos", "estrella"), new Size2D(16, 16));

        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.AddFreeElement(icono));
        Assert.Empty(_arbol.Mapa.FreeElements);
    }
}
