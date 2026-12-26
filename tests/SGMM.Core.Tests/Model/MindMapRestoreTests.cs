using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Core.Tests.Model.DescripcionDeMapa;

namespace SGMM.Core.Tests.Model;

public class MindMapRestoreTests
{
    private static MindMap MapaCompleto()
    {
        var arbol = new ArbolDePrueba();
        var mapa = arbol.Mapa;
        mapa.Settings = new GeneralSettings { Background = new ColorRgba(1, 2, 3, 4), Grid = new GridSettings { IsVisible = true, Spacing = 12.5 }, MenuTheme = MenuTheme.Dark };
        mapa.Palette.AddNodeType(new NodeType { Id = "nodo.aviso", Name = "Aviso", Shape = ShapeIds.Hexagon, Fill = new ColorRgba(255, 200, 0) });
        arbol.A.NodeTypeId = "nodo.aviso";
        arbol.A.Position = new Point2D(-10.25, 300);
        arbol.A.Size = NodeSize.Fixed(new Size2D(120, 40));
        arbol.A.StyleOverride = new NodeStyleOverride { IsBold = true, FontSize = 18 };
        arbol.A.Icon = new IconRef("prioridad.alta");
        arbol.A.IsCollapsed = true;
        arbol.A.Notes = "Notas\r\ncon dos líneas";
        mapa.AddLink(arbol.A1.Id, LinkRef.ToNode(arbol.B.Id, "ver B"));
        mapa.AddLink(arbol.A1.Id, LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com"));
        var conexion = mapa.AddConnector(arbol.A2.Id, arbol.B.Id, label: "depende de");
        conexion.ControlPointList.Add(new Point2D(5, 6));
        conexion.StyleOverride = new ConnectorStyleOverride { Color = ColorRgba.Black, EndCap = LineCap.Circle };
        var rama = mapa.FindHierarchicalConnector(arbol.B.Id)!;
        rama.Label = "rama B";
        rama.ControlPointList.Add(new Point2D(1, 2));
        mapa.AddGroup([arbol.A1.Id, arbol.B.Id]);
        return mapa;
    }

    [Fact]
    public void ToSnapshot_RestoreEstricto_MapaEquivalente()
    {
        var original = MapaCompleto();
        var descripcion = original.ToSnapshot();

        var restaurado = MindMap.Restore(descripcion);

        Assert.Equal(Describir(descripcion), Describir(restaurado.ToSnapshot()));
        Assert.Equal(original.Nodes.Count, restaurado.Nodes.Count);
        Assert.Equal(original.Connectors.Count, restaurado.Connectors.Count);
    }

    [Fact]
    public void Restore_MapaCompleto_CumpleLasInvariantes()
    {
        var restaurado = MindMap.Restore(MapaCompleto().ToSnapshot());

        Assert.Single(restaurado.Nodes, n => n.IsRoot);
        foreach (var nodo in restaurado.Nodes.Where(n => !n.IsRoot))
        {
            var rama = Assert.Single(restaurado.Connectors, c => c.IsHierarchical && c.TargetId == nodo.Id);
            Assert.Equal(nodo.ParentId, rama.SourceId);
            Assert.Contains(nodo, restaurado.GetChildren(nodo.ParentId!.Value));
        }

        Assert.Equal(["A", "B"], ArbolDePrueba.Textos(restaurado.GetChildren(restaurado.Root.Id)));
    }

    [Fact]
    public void Restore_MapaRestaurado_SePuedeSeguirModificando()
    {
        var restaurado = MindMap.Restore(MapaCompleto().ToSnapshot());
        var b = restaurado.Nodes.Single(n => n.Text == "B");

        var hijo = restaurado.AddChild(b.Id, "B1");
        var borrado = restaurado.RemoveNode(b.Id);

        Assert.Equal([b, hijo], borrado.Nodes);
        Assert.DoesNotContain(b.Id, restaurado.Groups.SelectMany(g => g.MemberIds));
    }

    [Fact]
    public void Restore_ArbolMuyProfundo_NoAgotaLaPila()
    {
        const int profundidad = 20_000;
        var hoja = Nodo($"n{profundidad}");
        for (var i = profundidad - 1; i >= 1; i--)
        {
            hoja = Nodo($"n{i}", hoja);
        }

        var mapa = MindMap.Restore(Mapa(hoja));
        var ultimo = mapa.Nodes.Single(n => n.Text == $"n{profundidad}");

        Assert.Equal(profundidad, mapa.GetDepth(ultimo.Id));
        Assert.Equal(profundidad + 1, mapa.ToSnapshot() is { } s ? CuentaNodos(s.Root) : 0);
    }

    [Fact]
    public void Restore_Estricto_EstiloDeNodoInexistente_LanzaExcepcion()
    {
        var descripcion = Mapa(Nodo("A") with { NodeTypeId = "no.existe" });

        Assert.Throws<ArgumentException>(() => MindMap.Restore(descripcion));
    }

    [Fact]
    public void Restore_Tolerante_EstiloDeNodoInexistente_AsignaElIntegradoYAvisa()
    {
        var descripcion = Mapa(Nodo("A") with { NodeTypeId = "no.existe" }, Nodo("T") with { Kind = NodeKind.PlainText, NodeTypeId = "tampoco" });
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Equal(BuiltInStyleIds.MainNode, mapa.Nodes.Single(n => n.Text == "A").NodeTypeId);
        Assert.Equal(BuiltInStyleIds.PlainTextNode, mapa.Nodes.Single(n => n.Text == "T").NodeTypeId);
        Assert.Equal(2, avisos.Count);
        Assert.Contains("no.existe", avisos[0], StringComparison.Ordinal);
    }

    [Fact]
    public void Restore_Tolerante_FaltanEstilosIntegrados_LosAnadeYAvisa()
    {
        var descripcion = Mapa() with { NodeTypes = [], ConnectorTypes = [], GroupTypes = [] };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.NotNull(mapa.Palette.FindNodeType(BuiltInStyleIds.CentralNode));
        Assert.NotNull(mapa.Palette.FindConnectorType(BuiltInStyleIds.FreeConnector));
        Assert.NotNull(mapa.Palette.FindGroupType(BuiltInStyleIds.DefaultGroup));
        Assert.NotNull(mapa.Palette.FindNodeType(BuiltInStyleIds.MainNode));
        Assert.Equal(7, avisos.Count);
    }

    [Fact]
    public void Restore_Tolerante_EstiloRepetido_ConservaElPrimero()
    {
        var basica = Mapa();
        var descripcion = basica with
        {
            NodeTypes = [.. basica.NodeTypes, new NodeType { Id = BuiltInStyleIds.SecondaryNode, Name = "Duplicado" }],
        };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Equal("Secundario", mapa.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode)!.Name);
        Assert.Single(avisos);
    }

    [Fact]
    public void Restore_Tolerante_IdDeNodoRepetido_AsignaUnIdNuevo()
    {
        var a = Nodo("A");
        var descripcion = Mapa(a, Nodo("B") with { Id = a.Id });
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Equal(3, mapa.Nodes.Count);
        Assert.Equal(a.Id, mapa.Nodes.Single(n => n.Text == "A").Id);
        Assert.NotEqual(a.Id, mapa.Nodes.Single(n => n.Text == "B").Id);
        Assert.Single(avisos);
    }

    [Fact]
    public void Restore_Estricto_IdDeNodoRepetido_LanzaExcepcion()
    {
        var a = Nodo("A");

        Assert.Throws<ArgumentException>(() => MindMap.Restore(Mapa(a, Nodo("B") with { Id = a.Id })));
    }

    [Fact]
    public void Restore_Tolerante_IdDeConectorRepetido_AsignaUnIdNuevo()
    {
        var a = Nodo("A");
        var descripcion = Mapa(a, Nodo("B") with { Branch = Rama() with { Id = a.Branch!.Id } });
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Equal(2, mapa.Connectors.Select(c => c.Id).Distinct().Count());
        Assert.Single(avisos);
    }

    [Fact]
    public void Restore_Tolerante_NodoSinRama_CreaUnaRamaPredeterminada()
    {
        var descripcion = Mapa(Nodo("A") with { Branch = null });
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        var a = mapa.Nodes.Single(n => n.Text == "A");
        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, mapa.FindHierarchicalConnector(a.Id)!.ConnectorTypeId);
        Assert.Single(avisos);
    }

    [Fact]
    public void Restore_Estricto_NodoSinRama_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => MindMap.Restore(Mapa(Nodo("A") with { Branch = null })));
    }

    [Fact]
    public void Restore_Tolerante_RamaConEstiloInexistente_UsaElDeRama()
    {
        var descripcion = Mapa(Nodo("A") with { Branch = Rama() with { ConnectorTypeId = "no.existe" } });
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Equal(BuiltInStyleIds.HierarchicalConnector, Assert.Single(mapa.Connectors).ConnectorTypeId);
        Assert.Single(avisos);
    }

    [Fact]
    public void Restore_Tolerante_RamaEnElNodoCentral_SeDescarta()
    {
        var basica = Mapa();
        var descripcion = basica with { Root = basica.Root with { Branch = Rama() } };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Empty(mapa.Connectors);
        Assert.Single(avisos);
    }

    [Fact]
    public void Restore_Tolerante_DisposicionEnElNodoCentral_SeDescarta()
    {
        var basica = Mapa(Nodo("A"));
        var descripcion = basica with { Root = basica.Root with { BranchLayout = LayoutKind.Radial } };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Null(mapa.Root.BranchLayout);
        Assert.Single(avisos);
        Assert.Throws<ArgumentException>(() => MindMap.Restore(descripcion));
    }

    [Fact]
    public void Restore_Tolerante_DisposicionesDesconocidasYSeparacionesFueraDeRango_SeCorrigen()
    {
        var a = Nodo("A") with { BranchLayout = (LayoutKind)77 };
        var descripcion = Mapa(a) with { Layout = new LayoutSettings { Kind = (LayoutKind)50, HorizontalSpacing = 9999, VerticalSpacing = 10 } };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        Assert.Equal(new LayoutSettings { Kind = LayoutKind.Free, HorizontalSpacing = LayoutSettings.MaxSpacing, VerticalSpacing = 10 }, mapa.Layout);
        Assert.Null(mapa.GetNode(a.Id).BranchLayout);
        Assert.Equal(3, avisos.Count);
    }

    [Fact]
    public void Restore_DisposicionDelMapaYDeLasRamas_SeConservan()
    {
        var a = Nodo("A") with { BranchLayout = LayoutKind.Fishbone };
        var layout = new LayoutSettings { Kind = LayoutKind.VerticalTree, HorizontalSpacing = 12.5, VerticalSpacing = 80 };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(Mapa(a) with { Layout = layout }, avisos);

        Assert.Equal(layout, mapa.Layout);
        Assert.Equal(LayoutKind.Fishbone, mapa.GetNode(a.Id).BranchLayout);
        Assert.Empty(avisos);
        Assert.Equal(layout, mapa.ToSnapshot().Layout);
    }

    [Fact]
    public void Restore_Tolerante_EnlacesANodosInexistentesOAlPropioNodo_SeDescartan()
    {
        var b = Nodo("B");
        var a = Nodo("A");
        a = a with { Links = [LinkRef.ToNode(Guid.NewGuid()), LinkRef.ToNode(a.Id), LinkRef.ToNode(b.Id, "bueno")] };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(Mapa(a, b), avisos);

        var enlace = Assert.Single(mapa.GetNode(a.Id).Links);
        Assert.Equal("bueno", enlace.Label);
        Assert.Equal(2, avisos.Count);
    }

    [Fact]
    public void Restore_Tolerante_ConexionesInvalidas_SeDescartan()
    {
        var a = Nodo("A");
        var b = Nodo("B");
        var descripcion = Mapa(a, b) with
        {
            FreeConnectors =
            [
                new ConnectorSnapshot { Id = Guid.NewGuid(), SourceId = a.Id, TargetId = Guid.NewGuid(), ConnectorTypeId = BuiltInStyleIds.FreeConnector },
                new ConnectorSnapshot { Id = Guid.NewGuid(), SourceId = a.Id, TargetId = a.Id, ConnectorTypeId = BuiltInStyleIds.FreeConnector },
                new ConnectorSnapshot { Id = Guid.NewGuid(), SourceId = a.Id, TargetId = b.Id, ConnectorTypeId = "no.existe" },
            ],
        };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        var libre = Assert.Single(mapa.Connectors, c => !c.IsHierarchical);
        Assert.Equal(BuiltInStyleIds.FreeConnector, libre.ConnectorTypeId);
        Assert.Equal(3, avisos.Count);
    }

    [Fact]
    public void Restore_Tolerante_GruposInvalidos_SeCorrigen()
    {
        var a = Nodo("A");
        var b = Nodo("B");
        var descripcion = Mapa(a, b) with
        {
            Groups =
            [
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [a.Id, Guid.NewGuid(), a.Id, b.Id], GroupTypeId = "no.existe" },
                new GroupSnapshot { Id = Guid.NewGuid(), MemberIds = [Guid.NewGuid()], GroupTypeId = BuiltInStyleIds.DefaultGroup },
            ],
        };
        var avisos = new List<string>();

        var mapa = MindMap.Restore(descripcion, avisos);

        var grupo = Assert.Single(mapa.Groups);
        Assert.Equal([a.Id, b.Id], grupo.MemberIds);
        Assert.Equal(BuiltInStyleIds.DefaultGroup, grupo.GroupTypeId);
        Assert.Equal(5, avisos.Count);
    }

    [Fact]
    public void Restore_DescripcionValida_NoAnadeAvisos()
    {
        var avisos = new List<string>();

        MindMap.Restore(MapaCompleto().ToSnapshot(), avisos);

        Assert.Empty(avisos);
    }

    [Fact]
    public void ToSnapshot_CambiosPosterioresEnElMapa_NoAfectanALaDescripcion()
    {
        var arbol = new ArbolDePrueba();
        var descripcion = arbol.Mapa.ToSnapshot();

        arbol.Mapa.AddChild(arbol.Central.Id, "C");
        arbol.Mapa.AddLink(arbol.B.Id, LinkRef.ToNode(arbol.A.Id));

        Assert.Equal(2, descripcion.Root.Children.Count);
        Assert.Empty(descripcion.Root.Children[1].Links);
    }

    private static int CuentaNodos(NodeSnapshot raiz)
    {
        var total = 0;
        var pendientes = new Stack<NodeSnapshot>([raiz]);
        while (pendientes.TryPop(out var n))
        {
            total++;
            foreach (var hijo in n.Children)
            {
                pendientes.Push(hijo);
            }
        }

        return total;
    }
}
