using System.Globalization;
using System.Windows;
using SGMM.App.Export;
using SGMM.App.ViewModels;

namespace SGMM.App.Tests.ViewModels;

public sealed class ExportDialogViewModelTests
{
    private static readonly Size Mapa = new(960, 480);
    private static readonly Size Seleccion = new(96, 48);

    private static ExportDialogViewModel Crear(Size? seleccion = null, ExportOptions? anteriores = null) => new(Mapa, seleccion, anteriores);

    private static Option<ExportFormat> Formato(ExportFormat formato) => ExportDialogViewModel.Formats.Single(f => f.Value == formato);

    [Fact]
    public void Constructor_SinOpcionesAnteriores_PngA150PppDeTodoElMapa()
    {
        var modelo = Crear();

        Assert.Equal(ExportFormat.Png, modelo.SelectedFormat.Value);
        Assert.Equal(150, modelo.Dpi);
        Assert.True(modelo.WholeMap);
        Assert.True(modelo.IsRaster);
        Assert.True(modelo.CanBeTransparent);
        Assert.Null(modelo.Error);
    }

    [Fact]
    public void Summary_Imagen_MuestraElTamanoEnPixeles()
    {
        var modelo = Crear();

        modelo.DpiText = "192";

        Assert.Contains(string.Format(CultureInfo.CurrentCulture, "{0:N0} × {1:N0}", 1920, 960), modelo.Summary, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("10")]
    [InlineData("5000")]
    public void DpiText_NoValido_ImpideExportar(string texto)
    {
        var modelo = Crear();

        modelo.DpiText = texto;

        Assert.Null(modelo.Dpi);
        Assert.NotNull(modelo.Error);
        Assert.False(modelo.AcceptCommand.CanExecute(null));
    }

    [Fact]
    public void Error_ImagenDemasiadoGrande_ImpideExportarPeroNoEnPdf()
    {
        var modelo = new ExportDialogViewModel(new Size(20000, 20000), null);

        modelo.DpiText = "600";
        Assert.Contains("demasiado grande", modelo.Error, StringComparison.Ordinal);
        Assert.False(modelo.AcceptCommand.CanExecute(null));

        modelo.SelectedFormat = Formato(ExportFormat.Pdf);
        Assert.Null(modelo.Error);
        Assert.True(modelo.AcceptCommand.CanExecute(null));
    }

    [Fact]
    public void SelectionOnly_SinSeleccion_SeQuedaEnTodoElMapa()
    {
        var modelo = Crear();

        modelo.SelectionOnly = true;

        Assert.False(modelo.HasSelection);
        Assert.False(modelo.SelectionOnly);
        Assert.False(modelo.ToOptions().SelectionOnly);
    }

    [Fact]
    public void SelectionOnly_ConSeleccion_ElResumenUsaSuTamano()
    {
        var modelo = Crear(Seleccion);
        modelo.DpiText = "96";

        modelo.SelectionOnly = true;

        Assert.False(modelo.WholeMap);
        Assert.Contains(string.Format(CultureInfo.CurrentCulture, "{0:N0} × {1:N0}", 96, 48), modelo.Summary, StringComparison.Ordinal);
        Assert.True(modelo.ToOptions().SelectionOnly);
    }

    [Theory]
    [InlineData(ExportFormat.Png, true)]
    [InlineData(ExportFormat.Svg, true)]
    [InlineData(ExportFormat.Jpeg, false)]
    [InlineData(ExportFormat.Pdf, false)]
    public void ToOptions_FondoTransparente_SoloEnLosFormatosQueLoAdmiten(ExportFormat formato, bool transparente)
    {
        var modelo = Crear();
        modelo.Transparent = true;

        modelo.SelectedFormat = Formato(formato);

        Assert.Equal(transparente, modelo.CanBeTransparent);
        Assert.Equal(transparente, modelo.ToOptions().Transparent);
    }

    [Fact]
    public void Summary_Pdf_IndicaPaginaOrientacionYEscala()
    {
        var modelo = Crear();

        modelo.SelectedFormat = Formato(ExportFormat.Pdf);
        modelo.SelectedPaper = PaperSize.A3;

        Assert.True(modelo.IsPdf);
        Assert.False(modelo.IsRaster);
        Assert.Contains("A3", modelo.Summary, StringComparison.Ordinal);
        Assert.Contains("horizontal", modelo.Summary, StringComparison.Ordinal);
        Assert.Contains("100 %", modelo.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void MarginMm_FueraDeRango_ImpideExportarEnPdf()
    {
        var modelo = Crear();
        modelo.SelectedFormat = Formato(ExportFormat.Pdf);

        modelo.MarginMm = 80;

        Assert.NotNull(modelo.Error);
    }

    [Fact]
    public void Constructor_ConOpcionesAnteriores_LasRecupera()
    {
        var anteriores = new ExportOptions(ExportFormat.Svg, true, 300, true, true, PaperSize.A3, PaperOrientation.Landscape, 5);

        var opciones = Crear(Seleccion, anteriores).ToOptions();

        Assert.Equal(anteriores, opciones);
    }

    [Fact]
    public void AcceptCommand_PideCerrarAceptando()
    {
        var modelo = Crear();
        bool? aceptado = null;
        modelo.CloseRequested += (_, a) => aceptado = a;

        modelo.AcceptCommand.Execute(null);

        Assert.True(aceptado);
    }
}
