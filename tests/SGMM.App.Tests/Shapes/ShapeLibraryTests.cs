using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using SGMM.App.Services;
using SGMM.App.Shapes;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.Shapes;

public sealed class ShapeLibraryTests
{
    private static readonly string[] FormasDeFlujo = ["flujo.inicio-fin", "flujo.proceso", "flujo.decision", "flujo.entrada-salida"];

    private static ShapeLibrary Leer(string json) => ShapeLibrary.Load(new MemoryStream(Encoding.UTF8.GetBytes(json)), "prueba.sgmmshapes");

    private static string Biblioteca(params string[] formas) =>
        $$"""{ "format": "sgmm.shapes", "version": 1, "name": "Prueba", "shapes": [{{string.Join(",", formas)}}] }""";

    private const string Rombo = """{ "id": "prueba.rombo", "name": "Rombo", "outline": "M 0.5,0 L 1,0.5 L 0.5,1 L 0,0.5 Z", "content": [0.25, 0.25, 0.75, 0.75] }""";

    // ───────────── Biblioteca de diagrama de flujo ─────────────

    [Fact]
    public void LoadFlowchart_TieneLasCuatroFormasSinAvisos()
    {
        var biblioteca = ExperimentalShapes.LoadFlowchart();

        Assert.Empty(biblioteca.Warnings);
        Assert.Equal(FormasDeFlujo, biblioteca.Shapes.Select(s => s.Id));
        Assert.Equal(["Inicio / fin", "Proceso", "Decisión", "Entrada / salida"], biblioteca.Shapes.Select(s => s.DisplayName));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void FormasDeFlujo_ElContenidoCabeDentroDelContorno(int indice)
    {
        var forma = ExperimentalShapes.LoadFlowchart().Shapes[indice];
        var contenido = new Size(120, 40);

        var exterior = forma.GetOuterSize(contenido);
        var limites = new Rect(new Point(10, 20), exterior);
        var zona = forma.GetContentBounds(limites);
        var contorno = forma.CreateOutline(limites, 0);

        Assert.Equal(contenido.Width, zona.Width, 6);
        Assert.Equal(contenido.Height, zona.Height, 6);
        // Los trazados guardan los puntos en precisión simple.
        Assert.Equal(limites.Left, contorno.Bounds.Left, 3);
        Assert.Equal(limites.Top, contorno.Bounds.Top, 3);
        Assert.Equal(limites.Width, contorno.Bounds.Width, 3);
        Assert.Equal(limites.Height, contorno.Bounds.Height, 3);

        // Las esquinas del contenido, apenas hacia dentro, quedan dentro del contorno.
        var dentro = zona;
        dentro.Inflate(-0.01, -0.01);
        Assert.All(
            new[] { dentro.TopLeft, dentro.TopRight, dentro.BottomLeft, dentro.BottomRight },
            p => Assert.True(contorno.FillContains(p), $"{forma.Id}: {p} fuera del contorno"));
    }

    [Fact]
    public void FormasDeFlujo_SeDibujanConSombraFondoYBorde()
    {
        var grupo = new DrawingGroup();
        using (var dc = grupo.Open())
        {
            foreach (var forma in ExperimentalShapes.LoadFlowchart().Shapes)
            {
                forma.Draw(dc, new Rect(0, 0, 100, 50), new ShapePaint(Brushes.White, new Pen(Brushes.Black, 1), Brushes.Gray, 0));
            }
        }

        // La sombra se desplaza ShapeRenderer.ShadowOffset hacia abajo y a la derecha.
        Assert.True(grupo.Bounds.Right >= 100 + ShapeRenderer.ShadowOffset);
        Assert.True(grupo.Bounds.Bottom >= 50 + ShapeRenderer.ShadowOffset);
        Assert.True(grupo.Bounds.Left <= 0);
    }

    // ───────────── Opción experimental ─────────────

    [Fact]
    public void Register_OpcionDesactivada_NoAnadeNingunaForma()
    {
        var registro = ShapeRegistry.CreateWithBuiltIns();

        var avisos = ExperimentalShapes.Register(registro, new AppPreferences());

        Assert.Empty(avisos);
        Assert.Equal(ShapeIds.BuiltIn, registro.All.Select(s => s.Id));
        Assert.Same(registro.Fallback, registro.Get("flujo.decision"));
    }

    [Fact]
    public void Register_OpcionActivada_AnadeLasFormasDetrasDeLasIntegradas()
    {
        var registro = ShapeRegistry.CreateWithBuiltIns();

        var avisos = ExperimentalShapes.Register(registro, new AppPreferences { ExperimentalFlowchartShapes = true });

        Assert.Empty(avisos);
        Assert.Equal([.. ShapeIds.BuiltIn, .. FormasDeFlujo], registro.All.Select(s => s.Id));
        Assert.IsType<PathShape>(registro.Get("flujo.decision"));
    }

    [Fact]
    public void Default_NoTieneLasFormasExperimentales()
    {
        Assert.DoesNotContain(ShapeRegistry.Default.All, s => s.Id.StartsWith("flujo.", StringComparison.Ordinal));
    }

    // ───────────── Registro de bibliotecas ─────────────

    [Fact]
    public void RegisterLibrary_IdDeUnaFormaIntegrada_SeOmiteConUnAvisoYNoLaSustituye()
    {
        var registro = ShapeRegistry.CreateWithBuiltIns();
        var elipse = registro.Get(ShapeIds.Ellipse);
        var biblioteca = Leer(Biblioteca(Rombo, Rombo.Replace("prueba.rombo", ShapeIds.Ellipse, StringComparison.Ordinal)));

        var avisos = registro.RegisterLibrary(biblioteca);

        Assert.Single(avisos);
        Assert.Same(elipse, registro.Get(ShapeIds.Ellipse));
        Assert.True(registro.Contains("prueba.rombo"));
    }

    // ───────────── Lectura ─────────────

    [Fact]
    public void Load_FormaCorrecta_CreaUnaPathShape()
    {
        var biblioteca = Leer(Biblioteca(Rombo));

        Assert.Equal("Prueba", biblioteca.Name);
        Assert.Empty(biblioteca.Warnings);
        var forma = Assert.IsType<PathShape>(Assert.Single(biblioteca.Shapes));
        Assert.Equal(new Rect(0.25, 0.25, 0.5, 0.5), forma.UnitContent);
        Assert.Equal(new Size(200, 80), forma.GetOuterSize(new Size(100, 40)));
        Assert.True(forma.CreateOutline(new Rect(0, 0, 10, 10), 0).IsFrozen);
    }

    [Fact]
    public void Load_SinZonaDeContenido_UsaTodoElCuadrado()
    {
        var forma = (PathShape)Leer(Biblioteca("""{ "id": "a", "outline": "M 0,0 L 1,0 L 1,1 Z" }""")).Shapes[0];

        Assert.Equal(new Rect(0, 0, 1, 1), forma.UnitContent);
        Assert.Equal("a", forma.DisplayName);
    }

    public static TheoryData<string> FormasNoValidas() =>
    [
        "42",
        """{ "outline": "M 0,0 L 1,1 L 0,1 Z" }""",
        """{ "id": "con espacio", "outline": "M 0,0 L 1,1 L 0,1 Z" }""",
        """{ "id": "a" }""",
        """{ "id": "a", "outline": "esto no es un trazado" }""",
        """{ "id": "a", "outline": "M 0,0 L 2,0 L 2,1 Z" }""",
        """{ "id": "a", "outline": "M 0,0 L 1,0" }""",
        """{ "id": "a", "outline": "M 0,0 L 1,1 L 0,1 Z", "content": [0, 0, 1] }""",
        """{ "id": "a", "outline": "M 0,0 L 1,1 L 0,1 Z", "content": [0.5, 0, 0.55, 1] }""",
        """{ "id": "a", "outline": "M 0,0 L 1,1 L 0,1 Z", "content": [-0.1, 0, 1, 1] }""",
        """{ "id": "a", "outline": "M 0,0 L 1,1 L 0,1 Z", "content": ["0", 0, 1, 1] }""",
    ];

    [Theory]
    [MemberData(nameof(FormasNoValidas))]
    public void Load_FormaNoValida_SeOmiteConUnAvisoYSeLeenLasDemas(string forma)
    {
        var biblioteca = Leer(Biblioteca(forma, Rombo));

        Assert.Single(biblioteca.Warnings);
        Assert.Equal("prueba.rombo", Assert.Single(biblioteca.Shapes).Id);
    }

    [Fact]
    public void Load_IdRepetido_SeConservaLaPrimera()
    {
        var biblioteca = Leer(Biblioteca(Rombo, Rombo.Replace("\"Rombo\"", "\"Otro\"", StringComparison.Ordinal)));

        Assert.Equal("Rombo", Assert.Single(biblioteca.Shapes).DisplayName);
        Assert.Single(biblioteca.Warnings);
    }

    [Fact]
    public void Load_DemasiadasFormas_SeOmitenLasQueSobran()
    {
        var formas = Enumerable.Range(0, ShapeLibrary.MaxShapes + 5)
            .Select(i => Rombo.Replace("prueba.rombo", $"f{i}", StringComparison.Ordinal))
            .ToArray();

        var biblioteca = Leer(Biblioteca(formas));

        Assert.Equal(ShapeLibrary.MaxShapes, biblioteca.Shapes.Count);
        Assert.Single(biblioteca.Warnings);
    }

    [Theory]
    [InlineData("esto no es JSON")]
    [InlineData("[]")]
    [InlineData("""{ "format": "otro", "version": 1, "shapes": [] }""")]
    [InlineData("""{ "format": "sgmm.shapes", "shapes": [] }""")]
    [InlineData("""{ "format": "sgmm.shapes", "version": 2, "shapes": [] }""")]
    public void Load_ArchivoQueNoEsUnaBibliotecaValida_Lanza(string json)
    {
        Assert.Throws<ShapeLibraryException>(() => Leer(json));
    }

    [Fact]
    public void Load_ArchivoDemasiadoGrande_Lanza()
    {
        var json = Biblioteca(Rombo) + new string(' ', ShapeLibrary.MaxFileBytes);

        Assert.Throws<ShapeLibraryException>(() => Leer(json));
    }

    [Fact]
    public void LoadFile_ArchivoQueNoExiste_Lanza()
    {
        Assert.Throws<ShapeLibraryException>(() => ShapeLibrary.LoadFile(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ShapeLibrary.FileExtension)));
    }

    [Fact]
    public void PathShape_ZonaDeContenidoFueraDelCuadrado_Lanza()
    {
        Assert.Throws<ArgumentException>(() => new PathShape("a", "A", Geometry.Parse("M 0,0 L 1,1 L 0,1 Z"), new Rect(0.5, 0, 1, 1)));
    }
}
