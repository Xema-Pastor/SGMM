using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;
using SGMM.App.Export;
using SGMM.App.Views;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Persistence;

namespace SGMM.App.Tests.Export;

/// <summary>Dibujo del mapa para exportarlo e imprimirlo, y archivos de cada formato (en un hilo STA).</summary>
[Collection(nameof(NodeRenderer))]
public sealed class ExportacionTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";
    private static readonly XNamespace Xlink = "http://www.w3.org/1999/xlink";

    /// <summary>
    /// Central con tres hijos: A (vínculo web), B (URL en el texto) y C, plegado, con un nieto D muy
    /// lejos; A y B forman un grupo, y C tiene un vínculo a A.
    /// </summary>
    private sealed class MapaDePrueba
    {
        public MapaDePrueba()
        {
            Mapa = MindMap.Create("Central", "Pruebas");
            A = Hijo(Mapa.Root.Id, "Nodo A", new Point2D(250, -80));
            B = Hijo(Mapa.Root.Id, "Más en www.typsa.com", new Point2D(250, 40));
            C = Hijo(Mapa.Root.Id, "Nodo C", new Point2D(250, 160));
            D = Hijo(C, "Nodo D", new Point2D(5000, 5000));
            new SetNodeLinksCommand(Mapa, A, [LinkRef.ToExternal(LinkKind.Url, "https://example.com/a")], "Vínculo").Execute();
            new SetNodeLinksCommand(Mapa, C, [LinkRef.ToNode(A)], "Vínculo").Execute();
            new GroupNodesCommand(Mapa, [A, B]).Execute();
            new SetCollapsedCommand(Mapa, [C], true).Execute();
        }

        public MindMap Mapa { get; }

        public Guid A { get; }

        public Guid B { get; }

        public Guid C { get; }

        public Guid D { get; }

        public MapScene Escena(IReadOnlyCollection<Guid>? solo = null) => MapSceneBuilder.Build(Mapa, null, null, solo)!;

        private Guid Hijo(Guid padre, string texto, Point2D posicion)
        {
            var comando = new AddChildNodeCommand(Mapa, padre, texto, posicion);
            comando.Execute();
            return comando.CreatedNode!.Id;
        }
    }

    private static byte[] Exportar(MapScene escena, ExportOptions opciones)
    {
        using var flujo = new MemoryStream();
        MapExporter.Export(escena, opciones, flujo);
        return flujo.ToArray();
    }

    private static BitmapSource Leer(byte[] imagen)
    {
        using var flujo = new MemoryStream(imagen);
        var decodificador = BitmapDecoder.Create(flujo, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        return decodificador.Frames[0];
    }

    private static string RaizDelRepositorio()
    {
        var carpeta = new DirectoryInfo(AppContext.BaseDirectory);
        while (carpeta is not null && !File.Exists(Path.Combine(carpeta.FullName, "SGMM.sln")))
        {
            carpeta = carpeta.Parent;
        }

        return carpeta?.FullName ?? throw new InvalidOperationException("No se encuentra la raíz del repositorio.");
    }

    [Fact]
    public void Build_TodoElMapa_NoIncluyeLosDescendientesDeLasRamasPlegadas() => HiloSta.Ejecutar(() =>
    {
        var prueba = new MapaDePrueba();

        var escena = prueba.Escena();

        Assert.True(escena.Bounds.Contains(new Point(0, 0)));
        Assert.True(escena.Bounds.Contains(new Point(260, 170)));
        Assert.False(escena.Bounds.Contains(new Point(5000, 5000)));
        Assert.Equal("Central", escena.Title);
        Assert.True(escena.Drawing.IsFrozen);
    });

    [Fact]
    public void Build_Margen_RodeaElDibujo() => HiloSta.Ejecutar(() =>
    {
        var prueba = new MapaDePrueba();

        var sinMargen = MapSceneBuilder.Build(prueba.Mapa, null, null, margin: 0)!;
        var conMargen = MapSceneBuilder.Build(prueba.Mapa, null, null, margin: 30)!;

        Assert.Equal(sinMargen.Bounds.Width + 60, conMargen.Bounds.Width, 6);
        Assert.Equal(sinMargen.Bounds.Left - 30, conMargen.Bounds.Left, 6);
    });

    [Fact]
    public void Build_SoloLaSeleccion_LaZonaSeAjustaALosNodosElegidos() => HiloSta.Ejecutar(() =>
    {
        var prueba = new MapaDePrueba();

        var todo = prueba.Escena();
        var seleccion = prueba.Escena([prueba.A]);

        Assert.True(seleccion.Bounds.Width < todo.Bounds.Width);
        Assert.False(seleccion.Bounds.Contains(new Point(10, 10)));
        Assert.True(seleccion.Bounds.Contains(new Point(260, -70)));
    });

    [Fact]
    public void Build_SeleccionSinNodosVisibles_DevuelveNull() => HiloSta.Ejecutar(() =>
    {
        var prueba = new MapaDePrueba();

        Assert.Null(MapSceneBuilder.Build(prueba.Mapa, null, null, [prueba.D]));
        Assert.Null(MapSceneBuilder.Build(prueba.Mapa, null, null, []));
    });

    [Fact]
    public void Build_Vinculos_SeResuelvenConLaZonaDeSuNodo() => HiloSta.Ejecutar(() =>
    {
        var prueba = new MapaDePrueba();

        var escena = prueba.Escena();

        Assert.Equal(3, escena.Links.Count);
        Assert.Contains(escena.Links, l => l.Target.Uri == "https://example.com/a" && l.Area.TopLeft == new Point(250, -80));
        Assert.Contains(escena.Links, l => l.Target.Uri == "https://www.typsa.com");
        Assert.Contains(escena.Links, l => l.Target.Point == new Point(250, -80) && l.Area.TopLeft == new Point(250, 160));
    });

    [Fact]
    public void Build_VinculoAUnNodoQueNoSeExporta_NoSeIncluye() => HiloSta.Ejecutar(() =>
    {
        var prueba = new MapaDePrueba();

        var escena = prueba.Escena([prueba.C]);

        Assert.Empty(escena.Links);
    });

    [Theory]
    [InlineData(96)]
    [InlineData(150)]
    [InlineData(300)]
    public void Render_ImagenTieneElTamanoEsperado(int ppp) => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();

        var imagen = RasterExporter.Render(escena, ppp, transparent: false);

        Assert.Equal((int)Math.Ceiling(escena.Bounds.Width * ppp / 96 - 1e-6), imagen.PixelWidth);
        Assert.Equal((int)Math.Ceiling(escena.Bounds.Height * ppp / 96 - 1e-6), imagen.PixelHeight);
        Assert.Equal(ppp, imagen.DpiX, 3);
    });

    [Theory]
    [InlineData(ExportFormat.Png)]
    [InlineData(ExportFormat.Jpeg)]
    [InlineData(ExportFormat.Bmp)]
    [InlineData(ExportFormat.Tiff)]
    public void Export_Imagen_ElArchivoTieneElTamanoYLosPppElegidos(ExportFormat formato) => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();
        var (ancho, alto) = RasterExporter.PixelSize(escena.Bounds.Size, 200);

        var imagen = Leer(Exportar(escena, ExportOptions.Default with { Format = formato, Dpi = 200 }));

        Assert.Equal(ancho, imagen.PixelWidth);
        Assert.Equal(alto, imagen.PixelHeight);
        Assert.Equal(200, imagen.DpiX, 0);
    });

    [Fact]
    public void Export_PngTransparente_LaEsquinaNoTieneColor() => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();

        var transparente = Leer(Exportar(escena, ExportOptions.Default with { Transparent = true }));
        var opaca = Leer(Exportar(escena, ExportOptions.Default));

        Assert.Equal(0, Pixel(transparente)[3]);
        Assert.Equal(255, Pixel(opaca)[3]);

        static byte[] Pixel(BitmapSource imagen)
        {
            var bgra = new FormatConvertedBitmap(imagen, PixelFormats.Bgra32, null, 0);
            var pixel = new byte[4];
            bgra.CopyPixels(new Int32Rect(0, 0, 1, 1), pixel, 4, 0);
            return pixel;
        }
    });

    [Fact]
    public void Export_ImagenDemasiadoGrande_LanzaExcepcion() => HiloSta.Ejecutar(() =>
    {
        var escena = MapSceneBuilder.Build(new MapaDePrueba().Mapa, null, null, margin: 4000)!;

        Assert.Throws<ArgumentOutOfRangeException>(() => RasterExporter.Render(escena, 1200, false));
    });

    [Fact]
    public void Export_Svg_EsXmlValidoConTextoYVinculos() => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();

        var svg = XDocument.Parse(Encoding.UTF8.GetString(Exportar(escena, ExportOptions.Default with { Format = ExportFormat.Svg })));

        var raiz = svg.Root!;
        Assert.Equal(Svg + "svg", raiz.Name);
        Assert.Equal(4, raiz.Attribute("viewBox")!.Value.Split(' ').Length);
        var textos = raiz.Descendants(Svg + "text").Select(t => t.Value).ToList();
        Assert.Contains("Central", textos);
        Assert.Contains("Nodo A", textos);
        Assert.DoesNotContain("Nodo D", textos);
        var vinculos = raiz.Descendants(Svg + "a").Select(a => a.Attribute(Xlink + "href")?.Value).ToList();
        Assert.Contains("https://example.com/a", vinculos);
        Assert.Contains("https://www.typsa.com", vinculos);
        Assert.Equal("rect", raiz.Elements().First(e => e.Name != Svg + "title").Name.LocalName);
    });

    [Fact]
    public void Export_SvgConTextoEnTrazadosYFondoTransparente_NoLlevaTextoNiFondo() => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();

        var opciones = ExportOptions.Default with { Format = ExportFormat.Svg, TextAsPaths = true, Transparent = true };
        var svg = XDocument.Parse(Encoding.UTF8.GetString(Exportar(escena, opciones)));

        Assert.Empty(svg.Root!.Descendants(Svg + "text"));
        Assert.NotEqual("rect", svg.Root.Elements().First(e => e.Name != Svg + "title").Name.LocalName);
        Assert.True(svg.Root.Descendants(Svg + "path").Count() > 10);
    });

    [Fact]
    public void Export_Pdf_SeGeneraConUnaPaginaA4YVinculosPulsables() => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();

        var pdf = Exportar(escena, ExportOptions.Default with { Format = ExportFormat.Pdf, Orientation = PaperOrientation.Portrait });
        var texto = Encoding.Latin1.GetString(pdf);

        Assert.StartsWith("%PDF-", texto, StringComparison.Ordinal);
        Assert.Contains("/MediaBox[0 0 595.276 841.89]", texto, StringComparison.Ordinal);
        Assert.Contains("/URI(https://example.com/a)", texto, StringComparison.Ordinal);
        Assert.Contains("/URI(https://www.typsa.com)", texto, StringComparison.Ordinal);
        Assert.Contains("/Subtype/Link", texto, StringComparison.Ordinal);
        Assert.Contains("/Dest[", texto, StringComparison.Ordinal);
        Assert.Contains("/FontFile2", texto, StringComparison.Ordinal);
    });

    [Fact]
    public void Export_PdfA3Horizontal_TieneLaPaginaElegida() => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();

        var pdf = Exportar(escena, ExportOptions.Default with { Format = ExportFormat.Pdf, Paper = PaperSize.A3, Orientation = PaperOrientation.Landscape });

        Assert.Contains("/MediaBox[0 0 1190.551 841.89]", Encoding.Latin1.GetString(pdf), StringComparison.Ordinal);
    });

    [Fact]
    public void Place_MapaAncho_PaginaHorizontalYMapaCentradoSinPasarDelTamanoReal()
    {
        var colocacion = PdfExporter.Place(new Size(3000, 1000), new PdfExportOptions(PaperSize.A4, PaperOrientation.Automatic, 10));

        Assert.True(colocacion.PageWidth > colocacion.PageHeight);
        Assert.True(colocacion.Scale <= PdfExporter.MaxScale);
        Assert.Equal(colocacion.PageWidth - colocacion.OffsetX, colocacion.OffsetX + (3000 * colocacion.Scale), 6);
        Assert.Equal(10 * PaperSize.PointsPerMm, colocacion.OffsetX, 6);
    }

    [Fact]
    public void Place_MapaPequeno_NoSeAmplia()
    {
        var colocacion = PdfExporter.Place(new Size(100, 50), new PdfExportOptions(PaperSize.A3, PaperOrientation.Automatic, 10));

        Assert.Equal(PdfExporter.MaxScale, colocacion.Scale);
    }

    [Theory]
    [InlineData("samples/ejemplo.tmm")]
    [InlineData("samples/rendimiento-500-nodos.tmm")]
    [InlineData("tests/SGMM.Persistence.Tests/Compatibilidad/ejemplo-formato-1.4.tmm")]
    public void Export_MapasDeEjemplo_TodosLosFormatosSinErrores(string archivo) => HiloSta.Ejecutar(() =>
    {
        var documento = TmmFile.Load(Path.Combine(RaizDelRepositorio(), archivo)).Document;
        var medios = new DocumentMediaSource(nombre => documento.Assets.TryGetValue(nombre, out var contenido) ? contenido.ToArray() : null, _ => null);
        var escena = MapSceneBuilder.Build(documento.Map, medios, null)!;

        foreach (var formato in Enum.GetValues<ExportFormat>())
        {
            var dpi = RasterExporter.IsWithinLimits(RasterExporter.PixelSize(escena.Bounds.Size, 96).Width, RasterExporter.PixelSize(escena.Bounds.Size, 96).Height) ? 96 : 24;
            var bytes = Exportar(escena, ExportOptions.Default with { Format = formato, Dpi = dpi });
            Assert.True(bytes.Length > 100, formato.ToString());
        }
    });

    [Fact]
    public void ExportToFile_SobrescribeElArchivoSinDejarTemporales() => HiloSta.Ejecutar(() =>
    {
        var carpeta = Directory.CreateTempSubdirectory("sgmm-exportar-");
        try
        {
            var ruta = Path.Combine(carpeta.FullName, "mapa.png");
            File.WriteAllText(ruta, "anterior");
            var escena = new MapaDePrueba().Escena();

            MapExporter.ExportToFile(escena, ExportOptions.Default, ruta);

            Assert.Equal(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G' }, File.ReadAllBytes(ruta)[..4]);
            Assert.Single(carpeta.GetFiles());
        }
        finally
        {
            carpeta.Delete(recursive: true);
        }
    });

    [Fact]
    public void CreateDocument_UnaPaginaImpresaPorCadaPaginaDelReparto() => HiloSta.Ejecutar(() =>
    {
        var escena = new MapaDePrueba().Escena();
        var plan = PrintLayout.Compute(escena.Bounds.Size, PageSetup.Default with { FitToPage = false, ScalePercent = 400 });
        var paginas = plan.Pages.Select(p => new PrintPageContent(escena, plan, p, "Central", "27/12/2026", $"Página {p.Number}")).ToList();

        var documento = PrintPageVisual.CreateDocument(paginas);

        Assert.True(paginas.Count > 1);
        Assert.Equal(paginas.Count, documento.Pages.Count);
        Assert.Equal(plan.PageSize, documento.DocumentPaginator.PageSize);
    });
}
