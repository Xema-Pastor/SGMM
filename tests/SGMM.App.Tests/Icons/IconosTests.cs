using System.IO;
using System.Text;
using SGMM.App.Icons;
using SGMM.App.Svg;

namespace SGMM.App.Tests.Icons;

public sealed class TablerIconProviderTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "sgmm-iconos-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    [Fact]
    public void Constructor_SinDescarga_CargaElSubconjuntoIncluido()
    {
        var tabler = new TablerIconProvider(_carpeta);

        Assert.Equal(250, tabler.Icons.Count);
        Assert.Equal(250, tabler.IncludedCount);
        Assert.False(tabler.IsFullSetAvailable);
        Assert.All(tabler.Icons, i => Assert.NotEmpty(i.Shapes));
        Assert.Equal(tabler.Icons.Count, tabler.Icons.Select(i => i.Name).Distinct().Count());
    }

    [Fact]
    public void Subconjunto_TodosLosTrazados_SeConviertenEnGeometria()
    {
        var tabler = new TablerIconProvider(_carpeta);

        foreach (var icon in tabler.Icons)
        {
            foreach (var shape in icon.Shapes)
            {
                var geometry = SvgPathParser.Parse(shape.PathData);
                Assert.True(geometry.Figures.Count > 0, $"{icon.Name}: «{shape.PathData}»");
                Assert.True(geometry.Bounds.Right <= 24.5 && geometry.Bounds.Bottom <= 24.5, $"{icon.Name} se sale de la caja");
            }
        }
    }

    [Fact]
    public void Find_PorNombre_DaElIconoConCategoriaEnEspanol()
    {
        var tabler = new TablerIconProvider(_carpeta);

        var home = tabler.Find("home");

        Assert.NotNull(home);
        Assert.Equal("tabler:home", home.Key);
        Assert.Equal("Edificios", home.Category);
        Assert.Contains("casa", home.Keywords);
        Assert.Null(tabler.Find("no-existe"));
    }

    [Fact]
    public void TryLoadDownloaded_ArchivoAlterado_NoLoCarga()
    {
        var folder = Path.Combine(_carpeta, "tabler", TablerIconProvider.Version);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "tabler-nodes-outline.json"), """{"home":[["path",{"d":"M0 0L1 1"}]]}""");
        File.WriteAllText(Path.Combine(folder, "icons.json"), "{}");

        var tabler = new TablerIconProvider(_carpeta);

        Assert.False(tabler.IsFullSetAvailable);
        Assert.Equal(250, tabler.Icons.Count);
    }

    [Fact]
    public void ParseFullSet_FormatoDelPaquete_LeeTrazadosRellenosYMetadatos()
    {
        var nodes = Encoding.UTF8.GetBytes("""
            {
              "uno": [["path", {"d": "M0 0L1 1"}], ["path", {"d": "M2 2L3 3", "fill": "currentColor", "stroke": "none"}]],
              "vacio": [],
              "raro": [["circle", {"r": "2"}]]
            }
            """);
        var metadata = Encoding.UTF8.GetBytes("""{"uno": {"category": "Weather", "tags": ["sol", 7]}}""");

        var icons = TablerIconProvider.ParseFullSet(nodes, metadata);

        var uno = Assert.Single(icons);
        Assert.Equal("Tiempo", uno.Category);
        Assert.Equal(["sol", "7"], uno.Keywords);
        Assert.False(uno.Shapes[0].Filled);
        Assert.True(uno.Shapes[1].Filled);
        Assert.False(uno.Shapes[1].Stroked);
    }

    [Fact]
    public void TranslateCategory_Desconocida_SeQuedaComoEsta()
    {
        Assert.Equal("Flechas", TablerIconProvider.TranslateCategory("Arrows"));
        Assert.Equal("Nueva", TablerIconProvider.TranslateCategory("Nueva"));
        Assert.Equal("Otros", TablerIconProvider.TranslateCategory(""));
    }

    [Fact]
    public void DownloadFiles_ApuntanALaVersionFijadaDeJsDelivr()
    {
        Assert.Equal("https://cdn.jsdelivr.net/npm/@tabler/icons@3.62.0/", TablerIconProvider.CdnBase);
        Assert.All(TablerIconProvider.DownloadFiles, f => Assert.Equal(64, f.Sha256.Length));
    }
}

public sealed class IconCatalogTests
{
    private static IconDefinition Icono(string library, string name, string category = "", params string[] keywords) => new()
    {
        Library = library,
        Name = name,
        Category = category,
        Keywords = keywords,
        Shapes = [new IconShape("M0 0L1 1")],
    };

    private sealed class Biblioteca(string id, params IconDefinition[] icons) : IIconProvider
    {
        public string Id => id;

        public string DisplayName => id;

        public IReadOnlyList<IconDefinition> Icons => icons;

        public event EventHandler? IconsChanged;

        public IconDefinition? Find(string name) => icons.FirstOrDefault(i => i.Name == name);

        public void Cambiar() => IconsChanged?.Invoke(this, EventArgs.Empty);
    }

    [Fact]
    public void Constructor_IdentificadorRepetido_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new IconCatalog([new Biblioteca("a"), new Biblioteca("a")]));
    }

    [Fact]
    public void Find_PorClave_BuscaEnLaBibliotecaDeLaClave()
    {
        var catalogo = new IconCatalog([new Biblioteca("a", Icono("a", "sol")), new Biblioteca("b", Icono("b", "sol"))]);

        Assert.Equal("b", catalogo.Find("b:sol")!.Library);
        Assert.Null(catalogo.Find("c:sol"));
        Assert.Null(catalogo.Find(null));
    }

    [Fact]
    public void Search_SinTildesNiMayusculas_EncuentraPorPalabrasClave()
    {
        var catalogo = new IconCatalog([new Biblioteca("a", Icono("a", "alert-triangle", "Sistema", "atención", "peligro"), Icono("a", "home", "Edificios", "casa"))]);

        Assert.Equal(["alert-triangle"], catalogo.Search("ATENCION", null).Select(i => i.Name));
        Assert.Equal(["alert-triangle"], catalogo.Search("alert triangle", null).Select(i => i.Name));
        Assert.Equal(["home"], catalogo.Search("", "Edificios").Select(i => i.Name));
        Assert.Empty(catalogo.Search("casa", "Sistema"));
        Assert.Equal(2, catalogo.Search("  ", null).Count());
    }

    [Fact]
    public void IconsChanged_DeUnaBiblioteca_AumentaLaVersion()
    {
        var biblioteca = new Biblioteca("a");
        var catalogo = new IconCatalog([biblioteca]);
        var avisos = 0;
        catalogo.IconsChanged += (_, _) => avisos++;

        biblioteca.Cambiar();

        Assert.Equal(1, catalogo.Version);
        Assert.Equal(1, avisos);
    }

    [Fact]
    public void Categories_SinRepetirYOrdenadas()
    {
        var catalogo = new IconCatalog([new Biblioteca("a", Icono("a", "x", "Zeta"), Icono("a", "y", "Alfa"), Icono("a", "z", "Zeta"), Icono("a", "w"))]);

        Assert.Equal(["Alfa", "Zeta"], catalogo.Categories);
    }
}

public sealed class IconSvgFormatTests
{
    [Fact]
    public void WriteRead_IdaYVuelta_ConservaTrazadosYAtributos()
    {
        var original = new IconDefinition
        {
            Library = "tabler",
            Name = "sol",
            Category = "Tiempo",
            Shapes = [new IconShape("M0 0L24 24"), new IconShape("M2 2h4v4z", Filled: true, Stroked: false)],
        };

        var leido = IconSvgFormat.Read("tabler:sol", IconSvgFormat.Write(original));

        Assert.NotNull(leido);
        Assert.Equal(original.Key, leido.Key);
        Assert.Equal(original.Category, leido.Category);
        Assert.Equal(original.Shapes, leido.Shapes);
        Assert.Equal(24, leido.ViewBoxSize);
        Assert.Equal(2, leido.StrokeWidth);
    }

    [Theory]
    [InlineData("tabler:home", "icons/tabler/home.svg")]
    [InlineData("prioridad.alta", null)]
    [InlineData("tabler:../../x", null)]
    [InlineData("tabler:a/b", null)]
    public void AssetName_SoloClavesSeguras(string key, string? expected)
    {
        Assert.Equal(expected, IconSvgFormat.AssetName(key));
    }

    [Theory]
    [InlineData("icons/tabler/home.svg", "tabler:home")]
    [InlineData("icons/tabler/home.png", null)]
    [InlineData("images/abc.svg", null)]
    [InlineData("icons/a/b/c.svg", null)]
    public void KeyFromAssetName_SoloRecursosDeIconos(string asset, string? expected)
    {
        Assert.Equal(expected, IconSvgFormat.KeyFromAssetName(asset));
    }

    [Fact]
    public void Read_SinTrazados_DaNull()
    {
        Assert.Null(IconSvgFormat.Read("a:b", Encoding.UTF8.GetBytes("""<svg xmlns="http://www.w3.org/2000/svg"><circle r="2"/></svg>""")));
        Assert.Null(IconSvgFormat.Read("a:b", Encoding.UTF8.GetBytes("no es xml")));
    }
}
