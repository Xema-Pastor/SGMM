using SGMM.Core.Geometry;

namespace SGMM.Core.Model;

/// <summary>
/// Elemento colocado en el lienzo que no pertenece a ningún nodo.
/// </summary>
/// <remarks>
/// Punto de extensión: las futuras formas de biblioteca colocadas libremente serán un
/// nuevo derivado (por ejemplo, <c>FreeShape</c>). Solo Core puede definir derivados.
/// </remarks>
public abstract class FreeElement
{
    private protected FreeElement(Guid id, Point2D position)
    {
        Id = id;
        Position = position;
    }

    /// <summary>Identificador único.</summary>
    public Guid Id { get; }

    /// <summary>Posición de la esquina superior izquierda en el lienzo.</summary>
    public Point2D Position { get; internal set; }
}

/// <summary>Icono suelto en el lienzo.</summary>
public sealed class FreeIcon : FreeElement
{
    internal FreeIcon(Guid id, Point2D position, IconRef icon, Size2D size)
        : base(id, position)
    {
        ArgumentNullException.ThrowIfNull(icon);
        Icon = icon;
        Size = size;
    }

    /// <summary>Icono mostrado.</summary>
    public IconRef Icon { get; internal set; }

    /// <summary>Tamaño de presentación.</summary>
    public Size2D Size { get; internal set; }
}

/// <summary>Imagen suelta en el lienzo.</summary>
public sealed class FreeImage : FreeElement
{
    internal FreeImage(Guid id, Point2D position, ImageRef image, Size2D size)
        : base(id, position)
    {
        ArgumentNullException.ThrowIfNull(image);
        Image = image;
        Size = size;
    }

    /// <summary>Imagen mostrada.</summary>
    public ImageRef Image { get; internal set; }

    /// <summary>Tamaño de presentación.</summary>
    public Size2D Size { get; internal set; }
}
