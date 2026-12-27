using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace SGMM.App.Export;

/// <summary>Contenido de una página impresa.</summary>
/// <param name="Scene">Mapa.</param>
/// <param name="Plan">Reparto en páginas.</param>
/// <param name="Page">Página.</param>
/// <param name="HeaderLeft">Texto de la izquierda del encabezado (el título); vacío si no lleva.</param>
/// <param name="HeaderRight">Texto de la derecha del encabezado (la fecha); vacío si no lleva.</param>
/// <param name="Footer">Texto del pie (el número de página); vacío si no lleva.</param>
public sealed record PrintPageContent(MapScene Scene, PrintPlan Plan, PrintPage Page, string HeaderLeft, string HeaderRight, string Footer);

/// <summary>
/// Dibuja una página impresa: su parte del mapa, recortada a la zona del mapa, y el encabezado y el
/// pie. Es la misma pieza en la vista previa y en el <see cref="FixedDocument"/> que se imprime.
/// </summary>
public sealed class PrintPageVisual : FrameworkElement
{
    /// <summary>Contenido de la página.</summary>
    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content),
        typeof(PrintPageContent),
        typeof(PrintPageVisual),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush BandText = Frozen(new SolidColorBrush(Color.FromRgb(0x44, 0x44, 0x44)));
    private static readonly Pen BandLine = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0xC8, 0xC8, 0xC8))), 0.75));
    private static readonly Typeface BandTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    /// <summary>Tamaño de la letra del encabezado y el pie (9 puntos).</summary>
    private const double BandFontSize = 12;

    /// <summary>Contenido de la página.</summary>
    public PrintPageContent? Content
    {
        get => (PrintPageContent?)GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Crea un documento con las páginas, para imprimirlo.</summary>
    /// <param name="pages">Páginas.</param>
    public static FixedDocument CreateDocument(IReadOnlyList<PrintPageContent> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        var document = new FixedDocument();
        foreach (var content in pages)
        {
            var size = content.Plan.PageSize;
            var page = new FixedPage { Width = size.Width, Height = size.Height };
            page.Children.Add(new PrintPageVisual { Content = content, Width = size.Width, Height = size.Height });
            page.Measure(size);
            page.Arrange(new Rect(size));
            page.UpdateLayout();
            document.Pages.Add(new PageContent { Child = page });
        }

        document.DocumentPaginator.PageSize = pages.Count > 0 ? pages[0].Plan.PageSize : new Size(816, 1056);
        return document;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize) => Content?.Plan.PageSize ?? new Size(0, 0);

    /// <inheritdoc />
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        if (Content is not { } content)
        {
            return;
        }

        var plan = content.Plan;
        drawingContext.DrawRectangle(Brushes.White, null, new Rect(plan.PageSize));
        DrawMap(drawingContext, content);

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if (!plan.HeaderArea.IsEmpty)
        {
            var area = plan.HeaderArea;
            DrawBandText(drawingContext, content.HeaderLeft, area, TextAlignment.Left, pixelsPerDip, area.Width * 0.7);
            DrawBandText(drawingContext, content.HeaderRight, area, TextAlignment.Right, pixelsPerDip, area.Width * 0.3);
            drawingContext.DrawLine(BandLine, new Point(area.Left, area.Bottom - 6), new Point(area.Right, area.Bottom - 6));
        }

        if (!plan.FooterArea.IsEmpty)
        {
            DrawBandText(drawingContext, content.Footer, plan.FooterArea, TextAlignment.Center, pixelsPerDip, plan.FooterArea.Width);
        }
    }

    private static void DrawMap(DrawingContext dc, PrintPageContent content)
    {
        var plan = content.Plan;
        var scene = content.Scene;
        var viewport = content.Page.Viewport;
        var area = plan.MapArea;
        dc.PushClip(new RectangleGeometry(area));

        // De coordenadas del lienzo a la página: se lleva la esquina de la parte de esta página a la de la zona del mapa.
        var transform = new MatrixTransform(
            plan.Scale,
            0,
            0,
            plan.Scale,
            area.X - ((scene.Bounds.X + viewport.X) * plan.Scale),
            area.Y - ((scene.Bounds.Y + viewport.Y) * plan.Scale));
        dc.PushTransform(transform);
        if (scene.Background is { } background && background != Colors.White)
        {
            dc.DrawRectangle(new SolidColorBrush(background), null, scene.Bounds);
        }

        dc.DrawDrawing(scene.Drawing);
        dc.Pop();
        dc.Pop();
    }

    private static void DrawBandText(DrawingContext dc, string text, Rect area, TextAlignment alignment, double pixelsPerDip, double maxWidth)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var formatted = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, BandTypeface, BandFontSize, BandText, pixelsPerDip)
        {
            MaxTextWidth = Math.Max(10, maxWidth),
            MaxLineCount = 1,
            Trimming = TextTrimming.CharacterEllipsis,
        };
        var x = alignment switch
        {
            TextAlignment.Right => area.Right - formatted.Width,
            TextAlignment.Center => area.Left + ((area.Width - formatted.Width) / 2),
            _ => area.Left,
        };
        dc.DrawText(formatted, new Point(x, area.Top + ((area.Height - formatted.Height) / 2)));
    }

    private static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
