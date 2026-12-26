using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SGMM.App.Services;
using SGMM.App.Svg;
using SGMM.Core.Geometry;

namespace SGMM.App.Views;

/// <summary>
/// Lee imágenes PNG, JPG, BMP, GIF (primer fotograma) y SVG básico con WPF: su tamaño natural, para
/// insertarlas, y la imagen, para dibujarla.
/// </summary>
public sealed class ImageDecoder : IImageInspector
{
    /// <inheritdoc />
    public Size2D GetNaturalSize(byte[] content, string extension)
    {
        var image = Decode(content, extension);
        return new Size2D(image.Width, image.Height);
    }

    /// <summary>Lee una imagen.</summary>
    /// <param name="content">Contenido del archivo.</param>
    /// <param name="extension">Extensión, con o sin punto (decide si se lee como SVG).</param>
    /// <returns>La imagen, congelada. Su ancho y alto son los naturales (un píxel por unidad del lienzo).</returns>
    /// <exception cref="FormatException">Si no es una imagen que se pueda leer.</exception>
    public static ImageSource Decode(byte[] content, string extension)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(extension);
        if (ImageFormats.IsSvg(extension))
        {
            var svg = SvgImageReader.Read(content);
            var drawing = new DrawingImage(svg.Drawing);
            drawing.Freeze();
            return drawing;
        }

        try
        {
            using var stream = new MemoryStream(content, writable: false);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0)
            {
                throw new FormatException("La imagen no tiene ningún fotograma.");
            }

            // Un GIF animado se ve con su primer fotograma. Se ignoran los PPP del archivo: un píxel por
            // unidad del lienzo, como en el resto de programas de dibujo.
            BitmapSource frame = decoder.Frames[0];
            if (Math.Abs(frame.DpiX - 96) > 0.01 || Math.Abs(frame.DpiY - 96) > 0.01)
            {
                var pixels = new byte[((frame.PixelWidth * frame.Format.BitsPerPixel) + 7) / 8 * frame.PixelHeight];
                var stride = ((frame.PixelWidth * frame.Format.BitsPerPixel) + 7) / 8;
                frame.CopyPixels(pixels, stride, 0);
                frame = BitmapSource.Create(frame.PixelWidth, frame.PixelHeight, 96, 96, frame.Format, frame.Palette, pixels, stride);
            }

            frame.Freeze();
            return frame;
        }
        catch (Exception e) when (e is NotSupportedException or FileFormatException or ArgumentException or InvalidOperationException or OverflowException)
        {
            throw new FormatException($"No se puede leer la imagen: {e.Message}", e);
        }
    }
}
