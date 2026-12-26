using System.IO;
using SGMM.Core.Geometry;

namespace SGMM.App.Services;

/// <summary>Lee el tamaño natural de una imagen, sin que el ViewModel dependa de WPF.</summary>
public interface IImageInspector
{
    /// <summary>Tamaño natural de una imagen.</summary>
    /// <param name="content">Contenido del archivo.</param>
    /// <param name="extension">Extensión, con o sin punto.</param>
    /// <exception cref="FormatException">Si no es una imagen que se pueda leer.</exception>
    Size2D GetNaturalSize(byte[] content, string extension);
}

/// <summary>Formatos de imagen admitidos.</summary>
public static class ImageFormats
{
    /// <summary>Extensiones admitidas, en minúscula y con punto.</summary>
    public static IReadOnlyList<string> Extensions { get; } = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".svg"];

    /// <summary>Filtro para el diálogo de abrir.</summary>
    public const string OpenFilter = "Imágenes (*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.svg)|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.svg";

    /// <summary>Si la extensión es de un formato admitido.</summary>
    /// <param name="extension">Extensión, con o sin punto.</param>
    public static bool IsSupported(string? extension) => Extensions.Contains(Normalize(extension));

    /// <summary>Si la extensión es de SVG.</summary>
    /// <param name="extension">Extensión, con o sin punto.</param>
    public static bool IsSvg(string? extension) => Normalize(extension) == ".svg";

    /// <summary>Extensión en minúscula y con punto (<c>.jpeg</c> pasa a <c>.jpg</c>).</summary>
    /// <param name="extension">Extensión, con o sin punto, o ruta o nombre de archivo.</param>
    public static string Normalize(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return string.Empty;
        }

        var e = extension.Contains('.', StringComparison.Ordinal) ? Path.GetExtension(extension) : "." + extension;
        e = e.ToLowerInvariant();
        return e == ".jpeg" ? ".jpg" : e;
    }
}
