using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SGMM.App.Export;

/// <summary>Formatos de imagen de mapa de bits.</summary>
public enum RasterFormat
{
    /// <summary>PNG (admite fondo transparente).</summary>
    Png,

    /// <summary>JPEG.</summary>
    Jpeg,

    /// <summary>BMP.</summary>
    Bmp,

    /// <summary>TIFF.</summary>
    Tiff,
}

/// <summary>
/// Exporta una <see cref="MapScene"/> como imagen con <see cref="RenderTargetBitmap"/>, a los PPP
/// elegidos. Solo el PNG puede tener el fondo transparente.
/// </summary>
public static class RasterExporter
{
    /// <summary>PPP mínimos.</summary>
    public const int MinDpi = 24;

    /// <summary>PPP máximos.</summary>
    public const int MaxDpi = 1200;

    /// <summary>Lado máximo de la imagen, en píxeles.</summary>
    public const int MaxSide = 20_000;

    /// <summary>Número máximo de píxeles (unos 400 MB en memoria mientras se crea).</summary>
    public const long MaxPixels = 100_000_000;

    /// <summary>Calidad de los JPEG (de 1 a 100).</summary>
    private const int JpegQuality = 92;

    /// <summary>Tamaño en píxeles de la imagen de una zona a unos PPP.</summary>
    /// <param name="bounds">Zona, en unidades del lienzo (1/96 de pulgada).</param>
    /// <param name="dpi">Puntos por pulgada.</param>
    public static (int Width, int Height) PixelSize(Size bounds, double dpi) =>
        (Math.Max(1, (int)Math.Ceiling((bounds.Width * dpi / 96) - 1e-6)), Math.Max(1, (int)Math.Ceiling((bounds.Height * dpi / 96) - 1e-6)));

    /// <summary>Indica si una imagen de ese tamaño se puede crear (no pasa de <see cref="MaxSide"/> ni de <see cref="MaxPixels"/>).</summary>
    /// <param name="width">Ancho en píxeles.</param>
    /// <param name="height">Alto en píxeles.</param>
    public static bool IsWithinLimits(int width, int height) => width <= MaxSide && height <= MaxSide && (long)width * height <= MaxPixels;

    /// <summary>Indica si el formato admite el fondo transparente.</summary>
    /// <param name="format">Formato.</param>
    public static bool SupportsTransparency(RasterFormat format) => format == RasterFormat.Png;

    /// <summary>Dibuja la escena en un mapa de bits.</summary>
    /// <param name="scene">Escena.</param>
    /// <param name="dpi">Puntos por pulgada (de <see cref="MinDpi"/> a <see cref="MaxDpi"/>).</param>
    /// <param name="transparent">Si el fondo queda transparente en lugar de pintarse.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si los PPP están fuera de rango o la imagen sería demasiado grande.</exception>
    public static BitmapSource Render(MapScene scene, double dpi, bool transparent)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!double.IsFinite(dpi) || dpi < MinDpi || dpi > MaxDpi)
        {
            throw new ArgumentOutOfRangeException(nameof(dpi), dpi, $"Los PPP deben estar entre {MinDpi} y {MaxDpi}.");
        }

        var (width, height) = PixelSize(scene.Bounds.Size, dpi);
        if (!IsWithinLimits(width, height))
        {
            throw new ArgumentOutOfRangeException(nameof(dpi), dpi, $"La imagen sería demasiado grande ({width} × {height} píxeles).");
        }

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            // RenderTargetBitmap ya escala de unidades del lienzo a píxeles según los PPP.
            var area = new Rect(0, 0, width * 96 / dpi, height * 96 / dpi);
            if (!transparent)
            {
                dc.DrawRectangle(new SolidColorBrush(scene.OpaqueBackground), null, area);
            }

            dc.PushTransform(new TranslateTransform(-scene.Bounds.X, -scene.Bounds.Y));
            dc.DrawDrawing(scene.Drawing);
            dc.Pop();
        }

        RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        var bitmap = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Exporta la escena a una imagen.</summary>
    /// <param name="scene">Escena.</param>
    /// <param name="format">Formato.</param>
    /// <param name="dpi">Puntos por pulgada.</param>
    /// <param name="transparent">Fondo transparente (solo en PNG; en los demás formatos se ignora).</param>
    /// <param name="output">Flujo en el que se escribe.</param>
    public static void Export(MapScene scene, RasterFormat format, double dpi, bool transparent, Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        var bitmap = Render(scene, dpi, transparent && SupportsTransparency(format));
        Encode(bitmap, format, output);
    }

    /// <summary>Codifica un mapa de bits en un formato.</summary>
    /// <param name="bitmap">Imagen.</param>
    /// <param name="format">Formato.</param>
    /// <param name="output">Flujo en el que se escribe.</param>
    public static void Encode(BitmapSource bitmap, RasterFormat format, Stream output)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        ArgumentNullException.ThrowIfNull(output);
        BitmapEncoder encoder = format switch
        {
            RasterFormat.Png => new PngBitmapEncoder(),
            RasterFormat.Jpeg => new JpegBitmapEncoder { QualityLevel = JpegQuality },
            RasterFormat.Bmp => new BmpBitmapEncoder(),
            RasterFormat.Tiff => new TiffBitmapEncoder { Compression = TiffCompressOption.Lzw },
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
        };

        // Sin transparencia, se guarda en color de 24 bits: los visores no tienen que interpretar un canal alfa.
        var frame = format == RasterFormat.Png ? bitmap : new FormatConvertedBitmap(bitmap, PixelFormats.Bgr24, null, 0);
        encoder.Frames.Add(BitmapFrame.Create(frame));
        encoder.Save(output);
    }
}
