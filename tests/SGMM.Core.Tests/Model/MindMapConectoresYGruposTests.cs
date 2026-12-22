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
        Assert.Null(conector.StyleOverride);
        Assert.Empty(conector.ControlPoints);
        Assert.Contains(conector, _arbol.Mapa.GetConnectorsOf(_arbol.B.Id));
        Assert.Same(conector, _arbol.Mapa.FindConnector(conector.Id));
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
    public void AddConnector_EstiloQueNoEstaEnLaPaleta_LanzaExcepcion()
    {
        var conectoresAntes = _arbol.Mapa.Connectors.Count;

        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.AddConnector(_arbol.A2.Id, _arbol.B.Id, "no.existe"));
        Assert.Equal(conectoresAntes, _arbol.Mapa.Connectors.Count);
    }

    [Fact]
    public void AddGroup_NodosValidos_CreaElGrupo()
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
    public void AddGroup_MiembroQueNoEsUnNodo_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.AddGroup([_arbol.A.Id, Guid.NewGuid()]));
        Assert.Empty(_arbol.Mapa.Groups);
    }

    [Fact]
    public void AddGroup_EstiloQueNoEstaEnLaPaleta_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.AddGroup([_arbol.A.Id], "no.existe"));
        Assert.Empty(_arbol.Mapa.Groups);
    }

    [Fact]
    public void AddLink_ANodoExistente_SeAnadeAlFinal()
    {
        var externo = LinkRef.ToExternal(LinkKind.File, @"C:\proyectos\informe.docx");
        var aNodo = LinkRef.ToNode(_arbol.B.Id, "ver B");

        _arbol.Mapa.AddLink(_arbol.A.Id, externo);
        _arbol.Mapa.AddLink(_arbol.A.Id, aNodo);

        Assert.Equal([externo, aNodo], _arbol.A.Links);
    }

    [Fact]
    public void AddLink_ANodoInexistente_LanzaExcepcion()
    {
        Assert.Throws<KeyNotFoundException>(() => _arbol.Mapa.AddLink(_arbol.A.Id, LinkRef.ToNode(Guid.NewGuid())));
        Assert.Empty(_arbol.A.Links);
    }

    [Fact]
    public void AddLink_ASiMismo_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(() => _arbol.Mapa.AddLink(_arbol.A.Id, LinkRef.ToNode(_arbol.A.Id)));
        Assert.Empty(_arbol.A.Links);
    }
}
