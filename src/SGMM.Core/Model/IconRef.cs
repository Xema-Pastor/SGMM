using SGMM.Core.Styles;

namespace SGMM.Core.Model;

/// <summary>Lugar del icono de un nodo respecto a su texto.</summary>
public enum IconPlacement
{
    /// <summary>A la izquierda del texto.</summary>
    Left = 0,

    /// <summary>A la derecha del texto.</summary>
    Right = 1,

    /// <summary>Encima del texto.</summary>
    Top = 2,

    /// <summary>Debajo del texto.</summary>
    Bottom = 3,
}

/// <summary>
/// Icono que acompaña al texto de un nodo para darle significado (prioridad, estado, aviso…).
/// </summary>
/// <remarks>
/// Un nodo de texto simple sin texto y con icono se ve como un icono suelto: así se representan los
/// iconos «como nodo propio» y, si el nodo es libre, los iconos libres en el lienzo.
/// </remarks>
/// <param name="Key">
/// Clave del icono: <c>biblioteca:nombre</c> (por ejemplo, <c>tabler:home</c>). La aplicación busca el
/// dibujo en la biblioteca indicada.
/// </param>
public sealed record IconRef(string Key)
{
    /// <summary>Tamaño predeterminado, en unidades del lienzo.</summary>
    public const double DefaultSize = 20;

    /// <summary>Tamaño mínimo, en unidades del lienzo.</summary>
    public const double MinSize = 8;

    /// <summary>Tamaño máximo, en unidades del lienzo.</summary>
    public const double MaxSize = 512;

    /// <summary>Separador entre la biblioteca y el nombre en <see cref="Key"/>.</summary>
    public const char KeySeparator = ':';

    /// <summary>Color del icono; <see langword="null"/> para usar el color del texto del nodo.</summary>
    public ColorRgba? Color { get; init; }

    /// <summary>
    /// Lado del icono, en unidades del lienzo. El modelo no lo limita (un archivo editado a mano puede
    /// traer cualquier valor): se acota entre <see cref="MinSize"/> y <see cref="MaxSize"/> al dibujarlo.
    /// </summary>
    public double Size { get; init; } = DefaultSize;

    /// <summary>Lugar respecto al texto. En un icono sin texto no tiene efecto.</summary>
    public IconPlacement Placement { get; init; } = IconPlacement.Left;

    /// <summary>Biblioteca del icono: lo que va antes de <see cref="KeySeparator"/>; vacía si no hay separador.</summary>
    public string Library => Key.IndexOf(KeySeparator, StringComparison.Ordinal) is var i and > 0 ? Key[..i] : string.Empty;

    /// <summary>Nombre del icono dentro de su biblioteca: lo que va después de <see cref="KeySeparator"/>.</summary>
    public string Name => Key.IndexOf(KeySeparator, StringComparison.Ordinal) is var i and > 0 ? Key[(i + 1)..] : Key;

    /// <summary>Lado del icono acotado a valores que se pueden dibujar.</summary>
    public double ClampedSize => double.IsFinite(Size) ? Math.Clamp(Size, MinSize, MaxSize) : DefaultSize;

    /// <summary>Compone la clave de un icono.</summary>
    /// <param name="library">Identificador de la biblioteca (sin <see cref="KeySeparator"/>).</param>
    /// <param name="name">Nombre del icono en la biblioteca.</param>
    /// <exception cref="ArgumentException">Si alguna parte está vacía o la biblioteca contiene el separador.</exception>
    public static string MakeKey(string library, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(library);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (library.Contains(KeySeparator, StringComparison.Ordinal))
        {
            throw new ArgumentException($"El identificador de una biblioteca no puede contener «{KeySeparator}».", nameof(library));
        }

        return $"{library}{KeySeparator}{name}";
    }
}
