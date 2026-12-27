using System.Windows;

namespace SGMM.App.Export;

/// <summary>Configuración de página de la impresión.</summary>
/// <param name="Paper">Tamaño del papel.</param>
/// <param name="Orientation">Orientación.</param>
/// <param name="MarginsMm">Márgenes izquierdo, superior, derecho e inferior, en milímetros.</param>
/// <param name="FitToPage">Si el mapa se ajusta a una página; si no, se usa <paramref name="ScalePercent"/> y se reparte en las páginas que hagan falta.</param>
/// <param name="ScalePercent">Escala manual, en tanto por ciento del tamaño real.</param>
/// <param name="ShowHeader">Si se imprime el encabezado (título y fecha).</param>
/// <param name="ShowFooter">Si se imprime el pie (número de página).</param>
public sealed record PageSetup(PaperSize Paper, PaperOrientation Orientation, Thickness MarginsMm, bool FitToPage, double ScalePercent, bool ShowHeader, bool ShowFooter)
{
    /// <summary>Escala manual mínima, en tanto por ciento.</summary>
    public const double MinScalePercent = 5;

    /// <summary>Escala manual máxima, en tanto por ciento.</summary>
    public const double MaxScalePercent = 1000;

    /// <summary>Margen máximo de cada lado, en milímetros.</summary>
    public const double MaxMarginMm = 100;

    /// <summary>Configuración por defecto: A4 con orientación automática, márgenes de 10 mm, ajustado a una página, con encabezado y pie.</summary>
    public static PageSetup Default { get; } = new(PaperSize.A4, PaperOrientation.Automatic, new Thickness(10), true, 100, true, true);
}

/// <summary>Una página impresa: qué parte del mapa lleva.</summary>
/// <param name="Number">Número de la página (desde 1).</param>
/// <param name="Row">Fila (desde 0).</param>
/// <param name="Column">Columna (desde 0).</param>
/// <param name="Viewport">Parte del mapa, en coordenadas relativas a la esquina de la zona exportada.</param>
public sealed record PrintPage(int Number, int Row, int Column, Rect Viewport);

/// <summary>Reparto del mapa en páginas (todas las medidas de página en unidades del lienzo, 1/96 de pulgada).</summary>
/// <param name="PageSize">Tamaño de la página, ya orientada.</param>
/// <param name="IsLandscape">Si la página va en horizontal.</param>
/// <param name="MapArea">Zona de la página para el mapa (sin márgenes, encabezado ni pie).</param>
/// <param name="HeaderArea">Zona del encabezado; vacía si no se imprime.</param>
/// <param name="FooterArea">Zona del pie; vacía si no se imprime.</param>
/// <param name="Scale">Escala del mapa (1 = tamaño real).</param>
/// <param name="Columns">Páginas a lo ancho.</param>
/// <param name="Rows">Páginas a lo alto.</param>
/// <param name="Pages">Páginas, por filas (de izquierda a derecha y de arriba abajo).</param>
public sealed record PrintPlan(Size PageSize, bool IsLandscape, Rect MapArea, Rect HeaderArea, Rect FooterArea, double Scale, int Columns, int Rows, IReadOnlyList<PrintPage> Pages);

/// <summary>
/// Calcula cómo se reparte el mapa en las páginas: ajustado a una página (sin pasar del tamaño real)
/// o a una escala manual dividido en filas y columnas de páginas. El mapa queda centrado en el
/// conjunto de páginas.
/// </summary>
public static class PrintLayout
{
    /// <summary>Alto del encabezado y del pie, en unidades del lienzo (unos 7 mm).</summary>
    public const double BandHeight = 26;

    /// <summary>Lado mínimo de la zona del mapa, en unidades del lienzo.</summary>
    private const double MinArea = 20;

    /// <summary>Número máximo de páginas (evita trabajos de impresión enormes por una escala absurda).</summary>
    public const int MaxPages = 500;

    /// <summary>Calcula el reparto.</summary>
    /// <param name="content">Tamaño de la zona exportada del mapa, en unidades del lienzo.</param>
    /// <param name="setup">Configuración de página.</param>
    public static PrintPlan Compute(Size content, PageSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var width = Math.Max(1, content.Width);
        var height = Math.Max(1, content.Height);
        var landscape = PaperSize.IsLandscape(setup.Orientation, new Size(width, height));
        var mm = setup.Paper.SizeInMm(landscape);
        var page = new Size(mm.Width * PaperSize.DipsPerMm, mm.Height * PaperSize.DipsPerMm);

        var m = setup.MarginsMm;
        var left = Margin(m.Left);
        var top = Margin(m.Top);
        var right = Margin(m.Right);
        var bottom = Margin(m.Bottom);

        // Si los márgenes no dejan sitio, se reducen a la vez hasta dejar la zona mínima.
        var free = Math.Min((page.Width - MinArea) / Math.Max(1e-9, left + right), (page.Height - MinArea - (2 * BandHeight)) / Math.Max(1e-9, top + bottom));
        if (free < 1)
        {
            var factor = Math.Max(0, free);
            (left, top, right, bottom) = (left * factor, top * factor, right * factor, bottom * factor);
        }

        var printable = new Rect(left, top, page.Width - left - right, page.Height - top - bottom);
        var header = setup.ShowHeader ? new Rect(printable.Left, printable.Top, printable.Width, BandHeight) : Rect.Empty;
        var footer = setup.ShowFooter ? new Rect(printable.Left, printable.Bottom - BandHeight, printable.Width, BandHeight) : Rect.Empty;
        var mapTop = printable.Top + (setup.ShowHeader ? BandHeight : 0);
        var mapBottom = printable.Bottom - (setup.ShowFooter ? BandHeight : 0);
        var area = new Rect(printable.Left, mapTop, printable.Width, Math.Max(MinArea, mapBottom - mapTop));

        double scale;
        int columns;
        int rows;
        if (setup.FitToPage)
        {
            scale = Math.Min(1, Math.Min(area.Width / width, area.Height / height));
            columns = 1;
            rows = 1;
        }
        else
        {
            var percent = double.IsFinite(setup.ScalePercent) ? Math.Clamp(setup.ScalePercent, PageSetup.MinScalePercent, PageSetup.MaxScalePercent) : 100;
            scale = percent / 100;
            columns = PagesFor(width * scale, area.Width);
            rows = PagesFor(height * scale, area.Height);
            while ((long)columns * rows > MaxPages)
            {
                // Demasiadas páginas: se reduce la escala hasta que quepa en el máximo.
                scale *= Math.Min(0.97, Math.Sqrt(MaxPages / ((double)columns * rows)));
                columns = PagesFor(width * scale, area.Width);
                rows = PagesFor(height * scale, area.Height);
            }
        }

        // El mapa, centrado en el conjunto de páginas.
        var offsetX = ((columns * area.Width) - (width * scale)) / 2;
        var offsetY = ((rows * area.Height) - (height * scale)) / 2;
        var pages = new List<PrintPage>(columns * rows);
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var viewport = new Rect(((column * area.Width) - offsetX) / scale, ((row * area.Height) - offsetY) / scale, area.Width / scale, area.Height / scale);
                pages.Add(new PrintPage(pages.Count + 1, row, column, viewport));
            }
        }

        return new PrintPlan(page, landscape, area, header, footer, scale, columns, rows, pages);

        static double Margin(double mm) => (double.IsFinite(mm) ? Math.Clamp(mm, 0, PageSetup.MaxMarginMm) : 10) * PaperSize.DipsPerMm;
    }

    /// <summary>Páginas que hacen falta para una longitud: se tolera un pequeño exceso por redondeo.</summary>
    private static int PagesFor(double length, double area) => Math.Max(1, (int)Math.Ceiling((length / area) - 1e-6));
}
