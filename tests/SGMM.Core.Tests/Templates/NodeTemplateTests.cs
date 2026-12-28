using SGMM.Core.Model;
using SGMM.Core.Templates;
using SGMM.Core.Tests.Model;

namespace SGMM.Core.Tests.Templates;

public class NodeTemplateTests
{
    internal static NodeTemplate Riesgo(string id = "riesgo") => new()
    {
        Id = id,
        Name = "Riesgo",
        Description = "Riesgo con su responsable y sus medidas.",
        Attributes =
        [
            new TemplateAttribute("titulo", "Título", "Riesgo"),
            new TemplateAttribute("responsable", "Responsable", "Sin asignar"),
        ],
        Root = new TemplateNode
        {
            Text = "{titulo}",
            Notes = "Responsable: {responsable}",
            Children =
            [
                new TemplateNode { Text = "Probabilidad", Offset = new(160, -30) },
                new TemplateNode
                {
                    Text = "Medidas",
                    Offset = new(160, 30),
                    Children = [new TemplateNode { Text = "Medida de {responsable}", Offset = new(140, 0) }],
                },
            ],
        },
    };

    [Fact]
    public void Validate_PlantillaCorrecta_NoTieneProblemas()
    {
        Assert.Empty(Riesgo().Validate());
        Assert.Equal(4, Riesgo().CountNodes());
    }

    [Theory]
    [InlineData("")]
    [InlineData("con espacio")]
    [InlineData("ñandú")]
    public void Validate_IdNoValido_LoIndica(string id)
    {
        Assert.NotEmpty((Riesgo() with { Id = id }).Validate());
    }

    [Fact]
    public void Validate_SinNombre_LoIndica()
    {
        Assert.NotEmpty((Riesgo() with { Name = " " }).Validate());
    }

    [Fact]
    public void Validate_AtributoRepetidoONoValido_LoIndica()
    {
        var repetido = Riesgo() with { Attributes = [new("a", "A"), new("a", "Otra A")] };
        var noValido = Riesgo() with { Attributes = [new("con espacio", "A")] };

        Assert.Contains(repetido.Validate(), p => p.Contains("repite", StringComparison.Ordinal));
        Assert.NotEmpty(noValido.Validate());
    }

    [Fact]
    public void Validate_DemasiadosNodos_LoIndica()
    {
        var hijos = Enumerable.Range(0, NodeTemplate.MaxNodes).Select(i => new TemplateNode { Text = $"{i}" }).ToList();
        var plantilla = Riesgo() with { Root = new TemplateNode { Text = "Raíz", Children = hijos } };

        Assert.Contains(plantilla.Validate(), p => p.Contains("más de", StringComparison.Ordinal));
    }

    [Fact]
    public void Flatten_EstructuraMuyProfunda_NoAgotaLaPila()
    {
        var nodo = new TemplateNode { Text = "hoja" };
        for (var i = 0; i < 100_000; i++)
        {
            nodo = new TemplateNode { Text = $"{i}", Children = [nodo] };
        }

        Assert.Equal(100_001, nodo.Flatten().Count());
    }

    [Fact]
    public void ResolveValues_CompletaConLosPredeterminadosEIgnoraLasClavesDesconocidas()
    {
        var valores = Riesgo().ResolveValues(new Dictionary<string, string> { ["titulo"] = "Retraso", ["otra"] = "x" });

        Assert.Equal(2, valores.Count);
        Assert.Equal("Retraso", valores["titulo"]);
        Assert.Equal("Sin asignar", valores["responsable"]);
    }

    [Theory]
    [InlineData("{a} y {b}", "uno y dos")]
    [InlineData("{desconocida}", "{desconocida}")]
    [InlineData("{{a}} literal", "{a} literal")]
    [InlineData("sin cerrar {a", "sin cerrar {a")]
    [InlineData("}{a}{", "}uno{")]
    [InlineData("", "")]
    public void Fill_SustituyeLosMarcadoresConocidos(string texto, string esperado)
    {
        var valores = new Dictionary<string, string> { ["a"] = "uno", ["b"] = "dos" };

        Assert.Equal(esperado, NodeTemplate.Fill(texto, valores));
    }

    [Fact]
    public void Restore_ConservaLasPlantillasValidasYDescartaLasDemas()
    {
        var descripcion = DescripcionDeMapa.Mapa() with
        {
            NodeTemplates = [Riesgo(), Riesgo() with { Name = "Repetida" }, Riesgo("otra") with { Name = "" }, Riesgo("tarea")],
        };
        var reparaciones = new List<string>();

        var mapa = MindMap.Restore(descripcion, reparaciones);

        Assert.Equal(["riesgo", "tarea"], mapa.NodeTemplates.Select(t => t.Id));
        Assert.Equal("Riesgo", mapa.NodeTemplates[0].Name);
        Assert.Equal(2, reparaciones.Count);
    }

    [Fact]
    public void Restore_ModoEstricto_PlantillaRepetida_Lanza()
    {
        var descripcion = DescripcionDeMapa.Mapa() with { NodeTemplates = [Riesgo(), Riesgo()] };

        Assert.Throws<ArgumentException>(() => MindMap.Restore(descripcion));
    }

    [Fact]
    public void ToSnapshot_IncluyeLasPlantillasEnOrden()
    {
        var descripcion = DescripcionDeMapa.Mapa() with { NodeTemplates = [Riesgo("b"), Riesgo("a")] };

        var mapa = MindMap.Restore(descripcion);

        Assert.Equal(["b", "a"], mapa.ToSnapshot().NodeTemplates.Select(t => t.Id));
        Assert.Equal(DescripcionDeMapa.Describir(MindMap.Restore(mapa.ToSnapshot()).ToSnapshot()), DescripcionDeMapa.Describir(mapa.ToSnapshot()));
    }
}
