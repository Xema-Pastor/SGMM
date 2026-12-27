using System.Windows;
using System.Windows.Media;
using SGMM.App.Export;
using SGMM.App.Services;
using SGMM.App.Tests.Export;
using SGMM.App.ViewModels;
using SGMM.App.Views;

namespace SGMM.App.Tests.Views;

/// <summary>Las ventanas Exportar y la vista previa de impresión se crean con su ViewModel (en un hilo STA).</summary>
[Collection(nameof(NodeRenderer))]
public sealed class VentanasDeSalidaTests
{
    private sealed class SinImpresora : IMapPrinter
    {
        public bool Print(IReadOnlyList<PrintPageContent> pages, PaperSize paper, string description) => false;
    }

    [Fact]
    public void ExportWindow_SeCreaConElViewModel() => HiloSta.Ejecutar(() =>
    {
        var ventana = new ExportWindow(new ExportDialogViewModel(new Size(800, 600), null));

        Assert.Equal("Exportar", ventana.Title);
        ventana.Close();
    });

    [Fact]
    public void PrintPreviewWindow_SeCreaYMuestraLasPaginas() => HiloSta.Ejecutar(() =>
    {
        var dibujo = new DrawingGroup();
        using (var dc = dibujo.Open())
        {
            dc.DrawRectangle(Brushes.SteelBlue, null, new Rect(0, 0, 2000, 1500));
        }

        dibujo.Freeze();
        var modelo = new PrintPreviewViewModel(new MapScene(dibujo, new Rect(0, 0, 2000, 1500), null, [], "Mapa"), new SinImpresora(), null, DateTime.Today);
        var ventana = new PrintPreviewWindow(modelo);

        ventana.Measure(new Size(1060, 720));
        ventana.Arrange(new Rect(0, 0, 1060, 720));

        Assert.Equal("Imprimir: vista previa", ventana.Title);
        ventana.Close();
    });
}
