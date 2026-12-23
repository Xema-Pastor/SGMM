using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Commands;

public class DuplicateNodesCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    [Fact]
    public void Execute_CopiaElSubarbolDetrasDelOriginal()
    {
        var comando = new DuplicateNodesCommand(_arbol.Mapa, [_arbol.A.Id]);
        _historial.Execute(comando);

        var copia = Assert.Single(comando.Copies);
        Assert.Equal(["A", "A", "B"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.Central.Id)));
        Assert.Equal(copia.Id, _arbol.Mapa.GetChildren(_arbol.Central.Id)[1].Id);
        Assert.Equal(["A1", "A1a", "A2"], ArbolDePrueba.Textos(_arbol.Mapa.GetDescendants(copia.Id)));
        Assert.Equal(10, _arbol.Mapa.Nodes.Count);
        Assert.Equal(4, comando.NodeCount);
        Assert.NotEqual(_arbol.A.Id, copia.Id);
    }

    [Fact]
    public void Execute_CopiaLasPropiedadesYDesplazaElSubarbol()
    {
        _arbol.A.Position = new Point2D(100, 50);
        _arbol.A1.Position = new Point2D(250, 40);
        _arbol.A.NodeTypeId = BuiltInStyleIds.CentralNode;
        _arbol.A.Size = NodeSize.Fixed(new Size2D(120, 60));
        _arbol.A.Icon = new IconRef("estrella");
        _arbol.A.Notes = "Notas";
        _arbol.A.IsCollapsed = true;
        _arbol.A.StyleOverride = new NodeStyleOverride();
        _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id)!.Label = "etiqueta";
        _arbol.Mapa.FindHierarchicalConnector(_arbol.A1.Id)!.ControlPointList.Add(new Point2D(10, 10));

        var comando = new DuplicateNodesCommand(_arbol.Mapa, [_arbol.A.Id], _ => (5, 200));
        _historial.Execute(comando);

        var copia = comando.Copies[0];
        Assert.Equal(new Point2D(105, 250), copia.Position);
        Assert.Equal(BuiltInStyleIds.CentralNode, copia.NodeTypeId);
        Assert.Equal(_arbol.A.Size, copia.Size);
        Assert.Equal(_arbol.A.Icon, copia.Icon);
        Assert.Equal("Notas", copia.Notes);
        Assert.True(copia.IsCollapsed);
        Assert.Same(_arbol.A.StyleOverride, copia.StyleOverride);

        var copiaA1 = _arbol.Mapa.GetChildren(copia.Id)[0];
        Assert.Equal(new Point2D(255, 240), copiaA1.Position);
        var rama = _arbol.Mapa.FindHierarchicalConnector(copiaA1.Id)!;
        Assert.Equal("etiqueta", rama.Label);
        Assert.Equal([new Point2D(15, 210)], rama.ControlPoints);
    }

    [Fact]
    public void Execute_EnlacesYConexionesInternos_ApuntanALasCopias()
    {
        var mapa = _arbol.Mapa;
        mapa.AddLink(_arbol.A1.Id, LinkRef.ToNode(_arbol.A2.Id, "interno"));
        mapa.AddLink(_arbol.A1.Id, LinkRef.ToNode(_arbol.B.Id));
        mapa.AddLink(_arbol.A2.Id, LinkRef.ToExternal(LinkKind.Url, "https://typsa.com"));
        mapa.AddConnector(_arbol.A1a.Id, _arbol.A2.Id, label: "dentro");
        mapa.AddConnector(_arbol.A1a.Id, _arbol.B.Id);
        var libresAntes = mapa.Connectors.Count(c => !c.IsHierarchical);

        var comando = new DuplicateNodesCommand(mapa, [_arbol.A.Id]);
        _historial.Execute(comando);

        var copia = comando.Copies[0];
        var copiaA1 = mapa.GetChildren(copia.Id)[0];
        var copiaA1a = mapa.GetChildren(copiaA1.Id)[0];
        var copiaA2 = mapa.GetChildren(copia.Id)[1];
        Assert.Equal([copiaA2.Id, _arbol.B.Id], copiaA1.Links.Select(l => l.TargetNodeId!.Value));
        Assert.Equal("interno", copiaA1.Links[0].Label);
        Assert.Equal(_arbol.A2.Links, copiaA2.Links);

        var libres = mapa.Connectors.Where(c => !c.IsHierarchical).ToList();
        Assert.Equal(libresAntes + 1, libres.Count);
        var nueva = libres[^1];
        Assert.Equal((copiaA1a.Id, copiaA2.Id, "dentro"), (nueva.SourceId, nueva.TargetId, nueva.Label));
    }

    [Fact]
    public void UndoRedo_DejaElMapaExactamenteIgualYConservaLosId()
    {
        var mapa = _arbol.Mapa;
        mapa.AddLink(_arbol.A1.Id, LinkRef.ToNode(_arbol.A2.Id));
        mapa.AddConnector(_arbol.A1a.Id, _arbol.A2.Id);
        mapa.AddGroup([_arbol.A1.Id, _arbol.B.Id]);
        var antes = EstadoDelMapa.De(mapa);

        var comando = new DuplicateNodesCommand(mapa, [_arbol.A1.Id, _arbol.B.Id], id => (0, id == _arbol.B.Id ? 60 : 30));
        _historial.Execute(comando);
        var despues = EstadoDelMapa.De(mapa);
        var ids = comando.Copies.Select(c => c.Id).ToList();

        for (var i = 0; i < 2; i++)
        {
            _historial.Undo();
            Assert.Equal(antes, EstadoDelMapa.De(mapa));
            _historial.Redo();
            Assert.Equal(despues, EstadoDelMapa.De(mapa));
            Assert.Equal(ids, comando.Copies.Select(c => c.Id));
        }
    }

    [Fact]
    public void Constructor_IgnoraElCentralYLosDescendientesDeOtrosIndicados()
    {
        var comando = new DuplicateNodesCommand(_arbol.Mapa, [_arbol.Central.Id, _arbol.A1a.Id, _arbol.A.Id]);

        Assert.Equal([_arbol.A.Id], comando.NodeIds);
        Assert.Throws<ArgumentException>(() => new DuplicateNodesCommand(_arbol.Mapa, [_arbol.Central.Id]));
        Assert.Throws<KeyNotFoundException>(() => new DuplicateNodesCommand(_arbol.Mapa, [Guid.NewGuid()]));
    }

    [Fact]
    public void Execute_VariosHermanos_CadaCopiaQuedaDetrasDeSuOriginal()
    {
        _historial.Execute(new DuplicateNodesCommand(_arbol.Mapa, [_arbol.A.Id, _arbol.B.Id]));

        Assert.Equal(["A", "A", "B", "B"], ArbolDePrueba.Textos(_arbol.Mapa.GetChildren(_arbol.Central.Id)));
    }

    [Fact]
    public void Description_SegunElNumeroDeNodos()
    {
        Assert.Equal("Duplicar nodo", new DuplicateNodesCommand(_arbol.Mapa, [_arbol.B.Id]).Description);
        Assert.Equal("Duplicar nodos", new DuplicateNodesCommand(_arbol.Mapa, [_arbol.A1.Id]).Description);
    }

    [Fact]
    public void Undo_SinEjecutar_LanzaExcepcion()
    {
        Assert.Throws<InvalidOperationException>(new DuplicateNodesCommand(_arbol.Mapa, [_arbol.B.Id]).Undo);
    }
}
