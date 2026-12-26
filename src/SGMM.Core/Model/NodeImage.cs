using SGMM.Core.Geometry;

namespace SGMM.Core.Model;

/// <summary>
/// Imagen que muestra un nodo, encima de su texto. El contenido de la imagen está incrustado en el
/// archivo del mapa como adjunto; aquí solo se guarda su nombre y el tamaño con el que se dibuja.
/// </summary>
/// <remarks>
/// Un nodo de texto simple sin texto y con imagen se ve como una imagen suelta: así se representan las
/// imágenes «como nodo propio» y, si el nodo es libre, las imágenes libres en el lienzo.
/// </remarks>
public sealed record NodeImage
{
    /// <summary>Lado mínimo con el que se dibuja una imagen, en unidades del lienzo.</summary>
    public const double MinSide = 8;

    /// <summary>Lado máximo con el que se dibuja una imagen, en unidades del lienzo.</summary>
    public const double MaxSide = 4000;

    /// <summary>Crea la referencia a una imagen.</summary>
    /// <param name="assetName">Nombre del adjunto con el contenido de la imagen.</param>
    /// <param name="naturalSize">Tamaño original de la imagen, que da su proporción.</param>
    /// <param name="size">Tamaño con el que se dibuja.</param>
    /// <exception cref="ArgumentException">Si el nombre está vacío.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si algún tamaño tiene un lado nulo o infinito.</exception>
    public NodeImage(string assetName, Size2D naturalSize, Size2D size)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetName);
        if (!IsUsable(naturalSize))
        {
            throw new ArgumentOutOfRangeException(nameof(naturalSize), naturalSize, "El tamaño original de una imagen debe tener ancho y alto mayores que cero.");
        }

        if (!IsUsable(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "El tamaño de una imagen debe tener ancho y alto mayores que cero.");
        }

        AssetName = assetName;
        NaturalSize = naturalSize;
        Size = size;
    }

    /// <summary>Nombre del adjunto con el contenido de la imagen (relativo a la carpeta de adjuntos).</summary>
    public string AssetName { get; }

    /// <summary>Tamaño original de la imagen, en unidades del lienzo (1/96 de pulgada). Da la proporción.</summary>
    public Size2D NaturalSize { get; }

    /// <summary>Tamaño con el que se dibuja, en unidades del lienzo.</summary>
    public Size2D Size { get; }

    /// <summary>Proporción de la imagen original: ancho entre alto.</summary>
    public double AspectRatio => NaturalSize.Width / NaturalSize.Height;

    /// <summary>
    /// Crea una imagen con su tamaño inicial: el original, reducido si hace falta para que el lado mayor
    /// no pase de <paramref name="maxSide"/>.
    /// </summary>
    /// <param name="assetName">Nombre del adjunto.</param>
    /// <param name="naturalSize">Tamaño original.</param>
    /// <param name="maxSide">Lado mayor permitido.</param>
    public static NodeImage Create(string assetName, Size2D naturalSize, double maxSide)
    {
        var image = new NodeImage(assetName, naturalSize, naturalSize);
        var longest = Math.Max(naturalSize.Width, naturalSize.Height);
        var width = longest > maxSide ? naturalSize.Width * maxSide / longest : naturalSize.Width;
        return image.WithWidth(width);
    }

    /// <summary>
    /// La misma imagen con el ancho indicado y el alto que mantiene la proporción. El tamaño se acota
    /// para que ningún lado quede por debajo de <see cref="MinSide"/> ni por encima de <see cref="MaxSide"/>.
    /// </summary>
    /// <param name="width">Ancho deseado.</param>
    public NodeImage WithWidth(double width)
    {
        var ratio = AspectRatio;

        // Límites del ancho para que el alto (ancho / proporción) también quede dentro.
        var minWidth = Math.Max(MinSide, MinSide * ratio);
        var maxWidth = Math.Min(MaxSide, MaxSide * ratio);
        if (minWidth > maxWidth)
        {
            // Proporción tan extrema que no cabe en los límites: se prioriza el máximo.
            minWidth = maxWidth;
        }

        var clamped = double.IsFinite(width) ? Math.Clamp(width, minWidth, maxWidth) : Size.Width;
        return new NodeImage(AssetName, NaturalSize, new Size2D(clamped, clamped / ratio));
    }

    /// <summary>La misma imagen con su tamaño original (acotado como en <see cref="WithWidth"/>).</summary>
    public NodeImage WithNaturalSize() => WithWidth(NaturalSize.Width);

    /// <summary>La misma imagen con otro adjunto y otro tamaño original, conservando el ancho actual.</summary>
    /// <param name="assetName">Nombre del nuevo adjunto.</param>
    /// <param name="naturalSize">Tamaño original de la nueva imagen.</param>
    public NodeImage WithAsset(string assetName, Size2D naturalSize) =>
        new NodeImage(assetName, naturalSize, naturalSize).WithWidth(Size.Width);

    private static bool IsUsable(Size2D size) =>
        size.Width > 0 && size.Height > 0 && double.IsFinite(size.Width) && double.IsFinite(size.Height);
}
