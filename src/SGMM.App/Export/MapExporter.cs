using System.IO;

namespace SGMM.App.Export;

/// <summary>Formato al que se exporta el mapa.</summary>
public enum ExportFormat
{
    /// <summary>Imagen PNG.</summary>
    Png,

    /// <summary>Imagen JPEG.</summary>
    Jpeg,

    /// <summary>Imagen BMP.</summary>
    Bmp,

    /// <summary>Imagen TIFF.</summary>
    Tiff,

    /// <summary>Dibujo vectorial SVG.</summary>
    Svg,

    /// <summary>Documento PDF vectorial.</summary>
    Pdf,
}

/// <summary>Opciones de la exportación.</summary>
/// <param name="Format">Formato.</param>
/// <param name="SelectionOnly">Si se exporta solo la selección.</param>
/// <param name="Dpi">Puntos por pulgada de las imágenes.</param>
/// <param name="Transparent">Fondo transparente (PNG y SVG).</param>
/// <param name="TextAsPaths">Texto convertido en trazados (SVG).</param>
/// <param name="Paper">Tamaño de página (PDF).</param>
/// <param name="Orientation">Orientación de la página (PDF).</param>
/// <param name="MarginMm">Margen de la página, en milímetros (PDF).</param>
public sealed record ExportOptions(ExportFormat Format, bool SelectionOnly, int Dpi, bool Transparent, bool TextAsPaths, PaperSize Paper, PaperOrientation Orientation, double MarginMm)
{
    /// <summary>Opciones por defecto: PNG a 150 PPP de todo el mapa; PDF en A4 con orientación automática y márgenes de 10 mm.</summary>
    public static ExportOptions Default { get; } = new(ExportFormat.Png, false, 150, false, false, PaperSize.A4, PaperOrientation.Automatic, 10);
}

/// <summary>Exporta una escena con las opciones elegidas.</summary>
public static class MapExporter
{
    /// <summary>Extensión de archivo de un formato (con el punto).</summary>
    /// <param name="format">Formato.</param>
    public static string ExtensionOf(ExportFormat format) => format switch
    {
        ExportFormat.Png => ".png",
        ExportFormat.Jpeg => ".jpg",
        ExportFormat.Bmp => ".bmp",
        ExportFormat.Tiff => ".tif",
        ExportFormat.Svg => ".svg",
        ExportFormat.Pdf => ".pdf",
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };

    /// <summary>Formato de mapa de bits equivalente; <see langword="null"/> si es vectorial.</summary>
    /// <param name="format">Formato.</param>
    public static RasterFormat? RasterOf(ExportFormat format) => format switch
    {
        ExportFormat.Png => RasterFormat.Png,
        ExportFormat.Jpeg => RasterFormat.Jpeg,
        ExportFormat.Bmp => RasterFormat.Bmp,
        ExportFormat.Tiff => RasterFormat.Tiff,
        _ => null,
    };

    /// <summary>Exporta la escena a un flujo.</summary>
    /// <param name="scene">Escena.</param>
    /// <param name="options">Opciones.</param>
    /// <param name="output">Flujo en el que se escribe.</param>
    public static void Export(MapScene scene, ExportOptions options, Stream output)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(output);
        switch (options.Format)
        {
            case ExportFormat.Svg:
                SvgExporter.Export(scene, options.Transparent, options.TextAsPaths, output);
                break;
            case ExportFormat.Pdf:
                PdfExporter.Export(scene, new PdfExportOptions(options.Paper, options.Orientation, options.MarginMm), output);
                break;
            default:
                RasterExporter.Export(scene, RasterOf(options.Format)!.Value, options.Dpi, options.Transparent, output);
                break;
        }
    }

    /// <summary>
    /// Exporta la escena a un archivo. Se escribe primero en un archivo temporal junto al destino: si
    /// algo falla, el archivo que ya existía no se pierde.
    /// </summary>
    /// <param name="scene">Escena.</param>
    /// <param name="options">Opciones.</param>
    /// <param name="path">Ruta del archivo.</param>
    public static void ExportToFile(MapScene scene, ExportOptions options, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var temporary = path + ".tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                Export(scene, options, stream);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }
}
