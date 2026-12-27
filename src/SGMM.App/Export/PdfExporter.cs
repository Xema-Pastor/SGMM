using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace SGMM.App.Export;

/// <summary>Opciones de la exportación a PDF.</summary>
/// <param name="Paper">Tamaño de la página (A4 o A3).</param>
/// <param name="Orientation">Orientación; la automática elige la que deja el mapa más grande.</param>
/// <param name="MarginMm">Margen de la página, en milímetros.</param>
/// <param name="Transparent">Si no se pinta el fondo del mapa.</param>
public sealed record PdfExportOptions(PaperSize Paper, PaperOrientation Orientation, double MarginMm, bool Transparent = false)
{
    /// <summary>Margen máximo, en milímetros.</summary>
    public const double MaxMarginMm = 50;
}

/// <summary>Dónde queda el mapa en la página del PDF.</summary>
/// <param name="PageWidth">Ancho de la página, en puntos.</param>
/// <param name="PageHeight">Alto de la página, en puntos.</param>
/// <param name="Scale">Puntos por unidad del lienzo (0,75 es el tamaño real).</param>
/// <param name="OffsetX">Posición horizontal del mapa en la página, en puntos.</param>
/// <param name="OffsetY">Posición vertical del mapa en la página, en puntos.</param>
public sealed record PdfPlacement(double PageWidth, double PageHeight, double Scale, double OffsetX, double OffsetY)
{
    /// <summary>Rectángulo de la página (en puntos, con el origen arriba a la izquierda) que ocupa un rectángulo del mapa.</summary>
    /// <param name="rect">Rectángulo en coordenadas del lienzo.</param>
    /// <param name="origin">Esquina superior izquierda de la zona exportada, en coordenadas del lienzo.</param>
    public Rect ToPage(Rect rect, Point origin) =>
        new(OffsetX + ((rect.X - origin.X) * Scale), OffsetY + ((rect.Y - origin.Y) * Scale), rect.Width * Scale, rect.Height * Scale);
}

/// <summary>
/// Exporta una <see cref="MapScene"/> a un PDF vectorial de una página con PDFsharp (véase el ADR 0006):
/// el mapa se ajusta a la página sin pasar de su tamaño real, y los vínculos se pueden pulsar.
/// </summary>
/// <remarks>
/// El texto se escribe como texto del PDF (se puede buscar y copiar) con la fuente incrustada; cada
/// palabra va en la posición que le dio WPF. Los vínculos a webs y archivos abren su destino y los
/// vínculos a otro nodo llevan a su posición en la página.
/// </remarks>
public static class PdfExporter
{
    /// <summary>Escala máxima: el tamaño real del mapa (1 unidad del lienzo = 1/96 de pulgada = 0,75 puntos).</summary>
    public const double MaxScale = 72.0 / 96.0;

    /// <summary>Coloca el mapa en la página: centrado y ajustado al área sin márgenes.</summary>
    /// <param name="content">Tamaño de la zona exportada, en unidades del lienzo.</param>
    /// <param name="options">Opciones.</param>
    public static PdfPlacement Place(Size content, PdfExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var page = options.Paper.SizeInMm(PaperSize.IsLandscape(options.Orientation, content));
        var width = page.Width * PaperSize.PointsPerMm;
        var height = page.Height * PaperSize.PointsPerMm;
        var maxMargin = Math.Min(PdfExportOptions.MaxMarginMm, Math.Min(page.Width, page.Height) / 4);
        var margin = (double.IsFinite(options.MarginMm) ? Math.Clamp(options.MarginMm, 0, maxMargin) : 10) * PaperSize.PointsPerMm;
        var areaWidth = width - (2 * margin);
        var areaHeight = height - (2 * margin);
        var scale = Math.Min(MaxScale, Math.Min(areaWidth / Math.Max(1, content.Width), areaHeight / Math.Max(1, content.Height)));
        return new PdfPlacement(width, height, scale, margin + ((areaWidth - (content.Width * scale)) / 2), margin + ((areaHeight - (content.Height * scale)) / 2));
    }

    /// <summary>Exporta la escena.</summary>
    /// <param name="scene">Escena.</param>
    /// <param name="options">Opciones.</param>
    /// <param name="output">Flujo en el que se escribe.</param>
    public static void Export(MapScene scene, PdfExportOptions options, Stream output)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(output);
        var placement = Place(scene.Bounds.Size, options);

        using var document = new PdfDocument();
        document.Info.Title = scene.Title;
        document.Info.Creator = "SGMM " + (typeof(PdfExporter).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty);
        var page = document.AddPage();
        page.Width = XUnit.FromPoint(placement.PageWidth);
        page.Height = XUnit.FromPoint(placement.PageHeight);

        using (var gfx = XGraphics.FromPdfPage(page))
        {
            var state = gfx.Save();
            gfx.TranslateTransform(placement.OffsetX, placement.OffsetY);
            gfx.ScaleTransform(placement.Scale);
            gfx.TranslateTransform(-scene.Bounds.X, -scene.Bounds.Y);
            if (!options.Transparent)
            {
                gfx.DrawRectangle(new XSolidBrush(ToXColor(scene.OpaqueBackground)), new XRect(scene.Bounds.X, scene.Bounds.Y, scene.Bounds.Width, scene.Bounds.Height));
            }

            new Renderer(gfx).Draw(scene.Drawing);
            gfx.Restore(state);
        }

        AddLinks(page, scene, placement);
        document.Save(output, closeStream: false);
    }

    private static void AddLinks(PdfPage page, MapScene scene, PdfPlacement placement)
    {
        var origin = scene.Bounds.TopLeft;
        foreach (var link in scene.Links)
        {
            var area = placement.ToPage(link.Area, origin);

            // Las anotaciones del PDF van en el espacio de la página, con el origen abajo a la izquierda.
            var rect = new PdfRectangle(new XPoint(area.Left, placement.PageHeight - area.Bottom), new XPoint(area.Right, placement.PageHeight - area.Top));
            if (link.Target.Uri is { } uri)
            {
                page.AddWebLink(rect, uri);
            }
            else if (link.Target.Point is Point target)
            {
                var point = placement.ToPage(new Rect(target, new Size(0, 0)), origin);
                page.AddDocumentLink(rect, 1, new XPoint(point.X, placement.PageHeight - point.Y));
            }
        }
    }

    private static XColor ToXColor(Color color) => XColor.FromArgb(color.A, color.R, color.G, color.B);

    /// <summary>Dibuja un <see cref="Drawing"/> de WPF con <see cref="XGraphics"/>.</summary>
    private sealed class Renderer(XGraphics gfx)
    {
        private readonly Dictionary<BitmapSource, XImage> _images = new(ReferenceEqualityComparer.Instance);
        private readonly Dictionary<(string, FontWeight, bool, double), XFont> _fonts = [];

        public void Draw(Drawing drawing)
        {
            switch (drawing)
            {
                case DrawingGroup group:
                    DrawGroup(group);
                    break;
                case GeometryDrawing geometry when geometry.Geometry is not null:
                    DrawGeometry(geometry.Geometry, geometry.Brush, geometry.Pen);
                    break;
                case GlyphRunDrawing text when text.GlyphRun is not null:
                    DrawText(text.GlyphRun, text.ForegroundBrush);
                    break;
                case ImageDrawing image when image.ImageSource is not null:
                    DrawImage(image.ImageSource, image.Rect);
                    break;
            }
        }

        private void DrawGroup(DrawingGroup group)
        {
            // La opacidad de los grupos no se traslada: el lienzo no la usa.
            var transform = !DrawingParts.IsIdentity(group.Transform);
            var clip = group.ClipGeometry;
            var state = transform || clip is not null ? gfx.Save() : null;
            if (transform)
            {
                var m = group.Transform!.Value;
                gfx.MultiplyTransform(new XMatrix(m.M11, m.M12, m.M21, m.M22, m.OffsetX, m.OffsetY), XMatrixOrder.Prepend);
            }

            if (clip is not null)
            {
                gfx.IntersectClip(PathOf(DrawingParts.ToPath(clip)));
            }

            foreach (var child in group.Children)
            {
                Draw(child);
            }

            if (state is not null)
            {
                gfx.Restore(state);
            }
        }

        private void DrawGeometry(Geometry geometry, Brush? brush, Pen? pen)
        {
            var path = DrawingParts.ToPath(geometry);
            if (path.Figures.Count == 0)
            {
                return;
            }

            var fill = BrushOf(brush, path.Bounds);
            var stroke = PenOf(pen);
            if (fill is null && stroke is null)
            {
                return;
            }

            var xpath = PathOf(path);
            if (fill is not null && stroke is not null)
            {
                gfx.DrawPath(stroke, fill, xpath);
            }
            else if (fill is not null)
            {
                gfx.DrawPath(fill, xpath);
            }
            else
            {
                gfx.DrawPath(stroke!, xpath);
            }
        }

        private void DrawText(GlyphRun run, Brush? brush)
        {
            if (DrawingParts.FlatColor(brush) is not { } color)
            {
                return;
            }

            var text = DrawingParts.TextOf(run);
            if (text.Text.Length == 0)
            {
                return;
            }

            var xbrush = new XSolidBrush(ToXColor(color));
            try
            {
                var font = FontOf(text);
                foreach (var (word, x) in text.Words())
                {
                    gfx.DrawString(word, font, xbrush, new XPoint(x, text.BaselineY), XStringFormats.BaseLineLeft);
                }
            }
            catch (Exception e) when (e is InvalidOperationException or ArgumentException or NotSupportedException)
            {
                // Fuente que PDFsharp no puede incrustar: el texto se dibuja como trazados, igual que se ve.
                DrawGeometry(run.BuildGeometry(), brush, null);
            }
        }

        private void DrawImage(ImageSource source, Rect rect)
        {
            if (rect.IsEmpty || rect.Width <= 0 || rect.Height <= 0)
            {
                return;
            }

            switch (source)
            {
                case DrawingImage { Drawing: { } drawing }:
                    var b = drawing.Bounds;
                    if (b.IsEmpty || b.Width <= 0 || b.Height <= 0)
                    {
                        return;
                    }

                    var sx = rect.Width / b.Width;
                    var sy = rect.Height / b.Height;
                    var state = gfx.Save();
                    gfx.MultiplyTransform(new XMatrix(sx, 0, 0, sy, rect.X - (b.X * sx), rect.Y - (b.Y * sy)), XMatrixOrder.Prepend);
                    Draw(drawing);
                    gfx.Restore(state);
                    break;

                case BitmapSource bitmap:
                    if (!_images.TryGetValue(bitmap, out var image))
                    {
                        var converted = bitmap.Format == PixelFormats.Bgra32 ? bitmap : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
                        image = XImage.FromBitmapSource(converted);
                        _images[bitmap] = image;
                    }

                    gfx.DrawImage(image, new XRect(rect.X, rect.Y, rect.Width, rect.Height));
                    break;
            }
        }

        private XFont FontOf(GlyphText text)
        {
            var key = (text.Family, text.Weight, text.IsItalic, text.EmSize);
            if (!_fonts.TryGetValue(key, out var font))
            {
                var typeface = new Typeface(new FontFamily(text.Family), text.IsItalic ? FontStyles.Italic : FontStyles.Normal, text.Weight, FontStretches.Normal);
                font = new XFont(typeface, text.EmSize);
                _fonts[key] = font;
            }

            return font;
        }

        private static XGraphicsPath PathOf(PathGeometry path) =>
            new(path) { FillMode = path.FillRule == FillRule.EvenOdd ? XFillMode.Alternate : XFillMode.Winding };

        private static XBrush? BrushOf(Brush? brush, Rect bounds)
        {
            if (brush is LinearGradientBrush { GradientStops.Count: > 1 } linear && !bounds.IsEmpty)
            {
                var stops = linear.GradientStops.OrderBy(s => s.Offset).ToList();
                var start = linear.StartPoint;
                var end = linear.EndPoint;
                if (linear.MappingMode == BrushMappingMode.RelativeToBoundingBox)
                {
                    start = new Point(bounds.X + (start.X * bounds.Width), bounds.Y + (start.Y * bounds.Height));
                    end = new Point(bounds.X + (end.X * bounds.Width), bounds.Y + (end.Y * bounds.Height));
                }

                return new XLinearGradientBrush(new XPoint(start.X, start.Y), new XPoint(end.X, end.Y), WithOpacity(stops[0].Color, linear.Opacity), WithOpacity(stops[^1].Color, linear.Opacity));
            }

            return DrawingParts.FlatColor(brush) is { } color ? new XSolidBrush(ToXColor(color)) : null;
        }

        private static XPen? PenOf(Pen? pen)
        {
            if (pen is not { Thickness: > 0 } || DrawingParts.FlatColor(pen.Brush) is not { } color)
            {
                return null;
            }

            var dashes = pen.DashStyle?.Dashes;
            var dashed = dashes is { Count: > 0 } && dashes.Sum() > 0;
            var cap = dashed ? pen.DashCap : pen.StartLineCap;
            var result = new XPen(ToXColor(color), pen.Thickness)
            {
                LineCap = cap switch
                {
                    PenLineCap.Round => XLineCap.Round,
                    PenLineCap.Square => XLineCap.Square,
                    _ => XLineCap.Flat,
                },
                LineJoin = pen.LineJoin switch
                {
                    PenLineJoin.Round => XLineJoin.Round,
                    PenLineJoin.Bevel => XLineJoin.Bevel,
                    _ => XLineJoin.Miter,
                },
                MiterLimit = Math.Max(1, pen.MiterLimit),
            };

            if (dashed)
            {
                // Como en WPF, el patrón va en múltiplos del grosor.
                result.DashPattern = [.. dashes!.Select(d => Math.Max(0, d))];
                result.DashOffset = pen.DashStyle!.Offset;
            }

            return result;
        }

        private static XColor WithOpacity(Color color, double opacity) =>
            XColor.FromArgb((int)Math.Round(color.A * Math.Clamp(opacity, 0, 1)), color.R, color.G, color.B);
    }
}
