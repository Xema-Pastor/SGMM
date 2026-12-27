using System.Printing;
using System.Windows.Controls;
using SGMM.App.Export;

namespace SGMM.App.Services;

/// <summary>
/// Envía las páginas a la impresora. Separado para que la vista previa se pueda probar sin imprimir.
/// </summary>
public interface IMapPrinter
{
    /// <summary>Muestra el diálogo de impresión de Windows e imprime si el usuario acepta.</summary>
    /// <param name="pages">Páginas (todas del mismo tamaño y orientación).</param>
    /// <param name="paper">Papel elegido, para preseleccionarlo en la impresora.</param>
    /// <param name="description">Nombre del trabajo en la cola de impresión.</param>
    /// <returns><see langword="true"/> si se ha enviado a la impresora; <see langword="false"/> si el usuario cancela.</returns>
    bool Print(IReadOnlyList<PrintPageContent> pages, PaperSize paper, string description);
}

/// <summary>Imprime con <see cref="PrintDialog"/> y un <see cref="System.Windows.Documents.FixedDocument"/>.</summary>
public sealed class WpfMapPrinter : IMapPrinter
{
    /// <inheritdoc />
    public bool Print(IReadOnlyList<PrintPageContent> pages, PaperSize paper, string description)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(paper);
        if (pages.Count == 0)
        {
            return false;
        }

        var dialog = new PrintDialog { UserPageRangeEnabled = true, MinPage = 1, MaxPage = (uint)pages.Count };
        var landscape = pages[0].Plan.IsLandscape;
        try
        {
            // El papel y la orientación de la vista previa se proponen en el diálogo.
            dialog.PrintTicket.PageMediaSize = new PageMediaSize(MediaNameOf(paper), paper.WidthMm * PaperSize.DipsPerMm, paper.HeightMm * PaperSize.DipsPerMm);
            dialog.PrintTicket.PageOrientation = landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
        }
        catch (PrintQueueException)
        {
            // Sin impresora predeterminada: el diálogo deja elegir una.
        }

        if (dialog.ShowDialog() != true)
        {
            return false;
        }

        var selected = pages;
        if (dialog.PageRangeSelection == PageRangeSelection.UserPages)
        {
            var range = dialog.PageRange;
            selected = [.. pages.Where(p => p.Page.Number >= range.PageFrom && p.Page.Number <= Math.Max(range.PageFrom, range.PageTo))];
        }

        var document = PrintPageVisual.CreateDocument(selected);
        dialog.PrintDocument(document.DocumentPaginator, description);
        return true;
    }

    private static PageMediaSizeName MediaNameOf(PaperSize paper) => (paper.WidthMm, paper.HeightMm) switch
    {
        (210, 297) => PageMediaSizeName.ISOA4,
        (297, 420) => PageMediaSizeName.ISOA3,
        (148, 210) => PageMediaSizeName.ISOA5,
        (420, 594) => PageMediaSizeName.ISOA2,
        (215.9, 279.4) => PageMediaSizeName.NorthAmericaLetter,
        (215.9, 355.6) => PageMediaSizeName.NorthAmericaLegal,
        (279.4, 431.8) => PageMediaSizeName.NorthAmericaTabloid,
        _ => PageMediaSizeName.Unknown,
    };
}
