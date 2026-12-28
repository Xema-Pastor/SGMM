using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Core.Templates;
using SGMM.Core.Tests.Model;
using static SGMM.Core.Tests.Templates.NodeTemplateTests;

namespace SGMM.Core.Tests.Commands;

public class PlantillasCommandTests
{
    private readonly ArbolDePrueba _arbol = new();
    private readonly UndoRedoStack _historial = new();

    private MindMap Mapa => _arbol.Mapa;

    private void Comprobar(IUndoableCommand comando)
    {
        var antes = EstadoDelMapa.De(Mapa);
        _historial.Execute(comando);
        var despues = EstadoDelMapa.De(Mapa);
        Assert.NotEqual(antes, despues);

        for (var i = 0; i < 2; i++)
        {
            _historial.Undo();
            Assert.Equal(antes, EstadoDelMapa.De(Mapa));
            _historial.Redo();
            Assert.Equal(despues, EstadoDelMapa.De(Mapa));
        }
    }

    // ───────────── Añadir y quitar ─────────────

    [Fact]
    public void AddNodeTemplate_ExecuteUndoRedo_DejaElMapaExactamenteIgual()
    {
        var plantilla = Riesgo();

        Comprobar(new AddNodeTemplateCommand(Mapa, plantilla));

        Assert.Same(plantilla, Assert.Single(Mapa.NodeTemplates));
    }

    [Fact]
    public void AddNodeTemplate_IdRepetidoOPlantillaNoValida_Lanza()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));

        Assert.Throws<ArgumentException>(() => new AddNodeTemplateCommand(Mapa, Riesgo()));
        Assert.Throws<ArgumentException>(() => new AddNodeTemplateCommand(Mapa, Riesgo("mal id")));
    }

    [Fact]
    public void RemoveNodeTemplate_ExecuteUndoRedo_VuelveASuPosicion()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo("a")));
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo("b")));
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo("c")));

        Comprobar(new RemoveNodeTemplateCommand(Mapa, "b"));

        Assert.Equal(["a", "c"], Mapa.NodeTemplates.Select(t => t.Id));
        _historial.Undo();
        Assert.Equal(["a", "b", "c"], Mapa.NodeTemplates.Select(t => t.Id));
    }

    [Fact]
    public void RemoveNodeTemplate_NoExiste_Lanza()
    {
        Assert.Throws<KeyNotFoundException>(() => new RemoveNodeTemplateCommand(Mapa, "nada"));
    }

    [Fact]
    public void RemoveNodeTemplate_NoQuitaLosNodosInsertadosConElla()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));
        _historial.Execute(new InsertNodeTemplateCommand(Mapa, "riesgo", _arbol.B.Id, new Point2D(0, 0)));
        var nodos = Mapa.Nodes.Count;

        _historial.Execute(new RemoveNodeTemplateCommand(Mapa, "riesgo"));

        Assert.Empty(Mapa.NodeTemplates);
        Assert.Equal(nodos, Mapa.Nodes.Count);
    }

    // ───────────── Insertar ─────────────

    [Fact]
    public void InsertNodeTemplate_ReplicaLaEstructuraConLosValoresDeLosAtributos()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));
        var comando = new InsertNodeTemplateCommand(
            Mapa, "riesgo", _arbol.B.Id, new Point2D(300, 100), new Dictionary<string, string> { ["titulo"] = "Retraso" });

        _historial.Execute(comando);

        var raiz = comando.CreatedRoot!;
        Assert.Equal(_arbol.B.Id, raiz.ParentId);
        Assert.Equal("Retraso", raiz.Text);
        Assert.Equal("Responsable: Sin asignar", raiz.Notes);
        Assert.Equal(["Probabilidad", "Medidas", "Medida de Sin asignar"], ArbolDePrueba.Textos(Mapa.GetDescendants(raiz.Id)));
        Assert.Equal(4, comando.CreatedNodes.Count);
        Assert.Equal(new Point2D(300, 100), raiz.Position);
        var medidas = Mapa.GetChildren(raiz.Id)[1];
        Assert.Equal(new Point2D(460, 130), medidas.Position);
        Assert.Equal(new Point2D(600, 130), Mapa.GetChildren(medidas.Id)[0].Position);
        Assert.All(comando.CreatedNodes, n => Assert.NotNull(Mapa.FindHierarchicalConnector(n.Id)));
    }

    [Fact]
    public void InsertNodeTemplate_CopiaClaseEstiloTamanoEIcono()
    {
        var estilo = new NodeStyleOverride();
        var plantilla = Riesgo() with
        {
            Root = new TemplateNode
            {
                Text = "x",
                Kind = NodeKind.PlainText,
                NodeTypeId = BuiltInStyleIds.CentralNode,
                StyleOverride = estilo,
                Size = NodeSize.Fixed(new Size2D(120, 60)),
                Icon = new IconRef("estrella"),
                Offset = new Point2D(10, 20),
            },
        };
        _historial.Execute(new AddNodeTemplateCommand(Mapa, plantilla));
        var comando = new InsertNodeTemplateCommand(Mapa, "riesgo", _arbol.A.Id, new Point2D(100, 100));

        _historial.Execute(comando);

        var nodo = comando.CreatedRoot!;
        Assert.Equal(NodeKind.PlainText, nodo.Kind);
        Assert.Equal(BuiltInStyleIds.CentralNode, nodo.NodeTypeId);
        Assert.Same(estilo, nodo.StyleOverride);
        Assert.Equal(NodeSize.Fixed(new Size2D(120, 60)), nodo.Size);
        Assert.Equal(new IconRef("estrella"), nodo.Icon);
        Assert.Equal(new Point2D(110, 120), nodo.Position);
    }

    [Fact]
    public void InsertNodeTemplate_EstiloQueNoEstaEnLaPaleta_UsaElQueCorresponde()
    {
        var plantilla = Riesgo() with { Root = new TemplateNode { Text = "x", NodeTypeId = "estilo.borrado" } };
        _historial.Execute(new AddNodeTemplateCommand(Mapa, plantilla));
        var comando = new InsertNodeTemplateCommand(Mapa, "riesgo", Mapa.Root.Id, default);

        _historial.Execute(comando);

        Assert.Equal(BuiltInStyleIds.MainNode, comando.CreatedRoot!.NodeTypeId);
    }

    [Fact]
    public void InsertNodeTemplate_SinPadre_CreaUnNodoLibreConSuSubarbol()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));
        var comando = new InsertNodeTemplateCommand(Mapa, "riesgo", null, new Point2D(-400, 0));

        _historial.Execute(comando);

        var raiz = comando.CreatedRoot!;
        Assert.True(raiz.IsFloating);
        Assert.Contains(raiz, Mapa.FloatingNodes);
        Assert.Null(Mapa.FindHierarchicalConnector(raiz.Id));
        Assert.Equal(3, Mapa.GetDescendants(raiz.Id).Count);
    }

    [Fact]
    public void InsertNodeTemplate_ConPosicion_LaRespetaEntreLosHermanos()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));
        var comando = new InsertNodeTemplateCommand(Mapa, "riesgo", Mapa.Root.Id, default, index: 0);

        _historial.Execute(comando);

        Assert.Equal(comando.CreatedRoot!.Id, Mapa.GetChildren(Mapa.Root.Id)[0].Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InsertNodeTemplate_ExecuteUndoRedo_DejaElMapaExactamenteIgualYConservaLosId(bool conPadre)
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));
        var comando = new InsertNodeTemplateCommand(Mapa, "riesgo", conPadre ? _arbol.A1.Id : null, new Point2D(50, 50));

        Comprobar(comando);

        var ids = comando.CreatedNodes.Select(n => n.Id).ToList();
        _historial.Undo();
        _historial.Redo();
        Assert.Equal(ids, comando.CreatedNodes.Select(n => n.Id));
        Assert.All(ids, id => Assert.True(Mapa.ContainsNode(id)));
    }

    [Fact]
    public void InsertNodeTemplate_PlantillaCambiadaDespues_InsertaLaQueHabiaAlPrepararlo()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));
        var comando = new InsertNodeTemplateCommand(Mapa, "riesgo", Mapa.Root.Id, default);
        _historial.Execute(new RemoveNodeTemplateCommand(Mapa, "riesgo"));

        _historial.Execute(comando);

        Assert.Equal("Riesgo", comando.CreatedRoot!.Text);
    }

    [Fact]
    public void InsertNodeTemplate_PlantillaOPadreQueNoExisten_Lanza()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));

        Assert.Throws<KeyNotFoundException>(() => new InsertNodeTemplateCommand(Mapa, "nada", null, default));
        Assert.Throws<KeyNotFoundException>(() => new InsertNodeTemplateCommand(Mapa, "riesgo", Guid.NewGuid(), default));
    }

    [Fact]
    public void InsertNodeTemplate_PosicionFueraDeRango_LanzaYNoDejaNodos()
    {
        _historial.Execute(new AddNodeTemplateCommand(Mapa, Riesgo()));
        var antes = EstadoDelMapa.De(Mapa);
        var comando = new InsertNodeTemplateCommand(Mapa, "riesgo", Mapa.Root.Id, default, index: 99);

        Assert.Throws<ArgumentOutOfRangeException>(() => _historial.Execute(comando));

        Assert.Equal(antes, EstadoDelMapa.De(Mapa));
    }
}
