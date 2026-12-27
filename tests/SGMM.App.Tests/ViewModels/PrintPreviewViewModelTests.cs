using System.Windows;
using System.Windows.Media;
using SGMM.App.Export;
using SGMM.App.Services;
using SGMM.App.Tests.Export;
using SGMM.App.ViewModels;

namespace SGMM.App.Tests.ViewModels;

public sealed class PrintPreviewViewModelTests
{
    private static readonly DateTime Hoy = new(2026, 12, 27);

    private sealed class ImpresoraDePrueba : IMapPrinter
    {
        public bool Respuesta { get; set; } = true;

        public List<IReadOnlyList<PrintPageContent>> Trabajos { get; } = [];

        public bool Print(IReadOnlyList<PrintPageContent> pages, PaperSize paper, string description)
        {
            Trabajos.Add(pages);
            return Respuesta;
        }
    }

    /// <summary>Escena de 2000 × 1500 unidades sin dibujo (solo cuenta su tamaño).</summary>
    private static MapScene Escena()
    {
        var dibujo = new DrawingGroup();
        dibujo.Freeze();
        return new MapScene(dibujo, new Rect(0, 0, 2000, 1500), null, [], "Mapa de prueba");
    }

    private static void Probar(Action<PrintPreviewViewModel, ImpresoraDePrueba> prueba) => HiloSta.Ejecutar(() =>
    {
        var impresora = new ImpresoraDePrueba();
        prueba(new PrintPreviewViewModel(Escena(), impresora, null, Hoy), impresora);
    });

    [Fact]
    public void Constructor_PorDefecto_UnaPaginaA4ConEncabezadoYPie() => Probar((modelo, _) =>
    {
        var pagina = Assert.Single(modelo.Pages);

        Assert.Equal(PaperSize.A4, modelo.SelectedPaper);
        Assert.True(modelo.FitToPage);
        Assert.Equal("Mapa de prueba", pagina.HeaderLeft);
        Assert.Equal(Hoy.ToString("d", System.Globalization.CultureInfo.CurrentCulture), pagina.HeaderRight);
        Assert.Equal("Página 1 de 1", pagina.Footer);
        Assert.StartsWith("1 página", modelo.Summary, StringComparison.Ordinal);
    });

    [Fact]
    public void ScalePercent_EscalaManual_RepartePorPaginasNumeradas() => Probar((modelo, _) =>
    {
        modelo.ManualScale = true;
        modelo.SelectedOrientation = PrintPreviewViewModel.Orientations.Single(o => o.Value == PaperOrientation.Portrait);
        modelo.ScalePercent = 100;

        Assert.False(modelo.FitToPage);
        Assert.Equal(modelo.Plan.Columns * modelo.Plan.Rows, modelo.Pages.Count);
        Assert.True(modelo.Pages.Count > 1);
        Assert.Equal($"Página 2 de {modelo.Pages.Count}", modelo.Pages[1].Footer);
        Assert.Contains("páginas", modelo.Summary, StringComparison.Ordinal);
    });

    [Fact]
    public void ShowHeader_Desactivado_LasPaginasNoLlevanEncabezado() => Probar((modelo, _) =>
    {
        modelo.ShowHeader = false;
        modelo.ShowFooter = false;

        var pagina = Assert.Single(modelo.Pages);
        Assert.Equal(string.Empty, pagina.HeaderLeft);
        Assert.Equal(string.Empty, pagina.HeaderRight);
        Assert.Equal(string.Empty, pagina.Footer);
        Assert.True(modelo.Plan.HeaderArea.IsEmpty);
    });

    [Fact]
    public void ShowDate_Desactivado_ElEncabezadoSoloLlevaElTitulo() => Probar((modelo, _) =>
    {
        modelo.HeaderTitle = "Otro título";
        modelo.ShowDate = false;

        Assert.Equal("Otro título", modelo.Pages[0].HeaderLeft);
        Assert.Equal(string.Empty, modelo.Pages[0].HeaderRight);
    });

    [Fact]
    public void SelectedPaper_CambiaElTamanoDeLasPaginas() => Probar((modelo, _) =>
    {
        var a4 = modelo.Plan.PageSize;

        modelo.SelectedPaper = PaperSize.A3;

        Assert.True(modelo.Plan.PageSize.Width > a4.Width);
        Assert.Same(modelo.Plan, modelo.Pages[0].Plan);
    });

    [Fact]
    public void PrintCommand_Aceptado_EnviaLasPaginasYCierra() => Probar((modelo, impresora) =>
    {
        bool? cerrado = null;
        modelo.CloseRequested += (_, impreso) => cerrado = impreso;

        modelo.PrintCommand.Execute(null);

        Assert.Same(modelo.Pages, Assert.Single(impresora.Trabajos));
        Assert.True(cerrado);
    });

    [Fact]
    public void PrintCommand_Cancelado_NoCierraLaVistaPrevia() => Probar((modelo, impresora) =>
    {
        impresora.Respuesta = false;
        bool? cerrado = null;
        modelo.CloseRequested += (_, impreso) => cerrado = impreso;

        modelo.PrintCommand.Execute(null);

        Assert.Null(cerrado);
    });

    [Fact]
    public void ToSetup_ConservaLasOpcionesParaLaProximaVez() => HiloSta.Ejecutar(() =>
    {
        var anterior = new PageSetup(PaperSize.A3, PaperOrientation.Landscape, new Thickness(5, 6, 7, 8), false, 75, false, true);

        var modelo = new PrintPreviewViewModel(Escena(), new ImpresoraDePrueba(), anterior, Hoy);

        Assert.Equal(anterior, modelo.ToSetup());
    });
}
