using System.Windows;
using SGMM.App.Export;

namespace SGMM.App.Tests.Export;

public sealed class PrintLayoutTests
{
    private static PageSetup Configuracion(PaperOrientation orientacion = PaperOrientation.Automatic, bool ajustar = true, double escala = 100, bool encabezado = false, bool pie = false, double margen = 10) =>
        new(PaperSize.A4, orientacion, new Thickness(margen), ajustar, escala, encabezado, pie);

    [Fact]
    public void Compute_AjustarAUnaPagina_UnaPaginaConElMapaDentro()
    {
        var plan = PrintLayout.Compute(new Size(3000, 1000), Configuracion());

        var pagina = Assert.Single(plan.Pages);
        Assert.True(plan.IsLandscape);
        Assert.True(plan.PageSize.Width > plan.PageSize.Height);
        Assert.True(3000 * plan.Scale <= plan.MapArea.Width + 1e-6);
        Assert.True(1000 * plan.Scale <= plan.MapArea.Height + 1e-6);
        Assert.True(pagina.Viewport.Contains(new Rect(0, 0, 3000, 1000)));
    }

    [Fact]
    public void Compute_AjustarConUnMapaPequeno_NoLoAmplia()
    {
        var plan = PrintLayout.Compute(new Size(200, 100), Configuracion());

        Assert.Equal(1, plan.Scale);
        Assert.Single(plan.Pages);
    }

    [Fact]
    public void Compute_MapaCentrado_LaPaginaTieneElMismoMargenAlrededor()
    {
        var plan = PrintLayout.Compute(new Size(200, 100), Configuracion(PaperOrientation.Portrait));

        var vista = plan.Pages[0].Viewport;
        Assert.Equal(-vista.X, vista.Right - 200, 6);
        Assert.Equal(-vista.Y, vista.Bottom - 100, 6);
    }

    [Fact]
    public void Compute_EscalaManual_RepartePorFilasYColumnas()
    {
        // A4 vertical con 10 mm de margen: zona de 190 × 277 mm (718,1 × 1046,9 unidades).
        var plan = PrintLayout.Compute(new Size(2000, 1500), Configuracion(PaperOrientation.Portrait, ajustar: false));

        Assert.Equal(1, plan.Scale);
        Assert.Equal(3, plan.Columns);
        Assert.Equal(2, plan.Rows);
        Assert.Equal(6, plan.Pages.Count);
        Assert.Equal([1, 2, 3, 4, 5, 6], plan.Pages.Select(p => p.Number));
        Assert.Equal((0, 2), (plan.Pages[2].Row, plan.Pages[2].Column));
        Assert.Equal((1, 0), (plan.Pages[3].Row, plan.Pages[3].Column));
    }

    [Fact]
    public void Compute_EscalaManual_LasPaginasCubrenTodoElMapaSinHuecos()
    {
        var plan = PrintLayout.Compute(new Size(2000, 1500), Configuracion(PaperOrientation.Portrait, ajustar: false, escala: 150));

        var union = Rect.Empty;
        foreach (var pagina in plan.Pages)
        {
            union.Union(pagina.Viewport);
        }

        Assert.True(union.Contains(new Rect(0, 0, 2000, 1500)));
        var area = plan.Pages[0].Viewport.Width * plan.Pages[0].Viewport.Height;
        Assert.Equal(union.Width * union.Height, area * plan.Pages.Count, 3);
    }

    [Fact]
    public void Compute_EscalaManualPequena_CabeEnUnaPagina()
    {
        var plan = PrintLayout.Compute(new Size(2000, 1500), Configuracion(PaperOrientation.Portrait, ajustar: false, escala: 25));

        Assert.Single(plan.Pages);
        Assert.Equal(0.25, plan.Scale);
    }

    [Fact]
    public void Compute_EncabezadoYPie_ReducenLaZonaDelMapa()
    {
        var sin = PrintLayout.Compute(new Size(1000, 1000), Configuracion(PaperOrientation.Portrait));
        var con = PrintLayout.Compute(new Size(1000, 1000), Configuracion(PaperOrientation.Portrait, encabezado: true, pie: true));

        Assert.True(sin.HeaderArea.IsEmpty);
        Assert.True(sin.FooterArea.IsEmpty);
        Assert.Equal(sin.MapArea.Height - (2 * PrintLayout.BandHeight), con.MapArea.Height, 6);
        Assert.Equal(con.HeaderArea.Bottom, con.MapArea.Top, 6);
        Assert.Equal(con.FooterArea.Top, con.MapArea.Bottom, 6);
    }

    [Fact]
    public void Compute_OrientacionVertical_SeRespetaConUnMapaAncho()
    {
        var plan = PrintLayout.Compute(new Size(3000, 1000), Configuracion(PaperOrientation.Portrait));

        Assert.False(plan.IsLandscape);
        Assert.Equal(210 * PaperSize.DipsPerMm, plan.PageSize.Width, 6);
        Assert.Equal(297 * PaperSize.DipsPerMm, plan.PageSize.Height, 6);
    }

    [Fact]
    public void Compute_Margenes_SeMidenEnMilimetros()
    {
        var plan = PrintLayout.Compute(new Size(100, 100), Configuracion(PaperOrientation.Portrait, margen: 25.4));

        Assert.Equal(96, plan.MapArea.Left, 6);
        Assert.Equal(96, plan.MapArea.Top, 6);
    }

    [Fact]
    public void Compute_MargenesQueNoDejanSitio_SeReducenHastaDejarZona()
    {
        var plan = PrintLayout.Compute(new Size(100, 100), Configuracion(PaperOrientation.Portrait, margen: 100));

        Assert.True(plan.MapArea.Width > 0);
        Assert.True(plan.MapArea.Height > 0);
        Assert.True(plan.MapArea.Right <= plan.PageSize.Width);
    }

    [Fact]
    public void Compute_EscalaEnorme_NoPasaDelMaximoDePaginas()
    {
        var plan = PrintLayout.Compute(new Size(20000, 20000), Configuracion(ajustar: false, escala: 1000));

        Assert.True(plan.Pages.Count <= PrintLayout.MaxPages);
        Assert.True(plan.Pages.Count > 100);
    }
}
