using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Shapes;

/// <summary>
/// Forma definida por datos, no por código: un contorno dibujado en un cuadrado unidad (de 0,0 a 1,1)
/// que se estira hasta el tamaño del nodo, y la zona del cuadrado donde va el contenido. Es la forma que
/// crean las bibliotecas de formas (<see cref="ShapeLibrary"/>).
/// </summary>
public sealed class PathShape : ShapeRenderer
{
    private readonly Geometry _unitOutline;

    /// <summary>Crea la forma.</summary>
    /// <param name="id">Identificador.</param>
    /// <param name="displayName">Nombre para el usuario.</param>
    /// <param name="unitOutline">Contorno dentro del cuadrado unidad; se congela.</param>
    /// <param name="content">Zona del contenido dentro del cuadrado unidad, con ancho y alto mayores que cero.</param>
    /// <exception cref="ArgumentException">Si la zona del contenido no está dentro del cuadrado unidad o no tiene superficie.</exception>
    public PathShape(string id, string displayName, Geometry unitOutline, Rect content)
        : base(id, displayName)
    {
        ArgumentNullException.ThrowIfNull(unitOutline);
        if (content.IsEmpty || content.Width <= 0 || content.Height <= 0
            || content.Left < 0 || content.Top < 0 || content.Right > 1 || content.Bottom > 1)
        {
            throw new ArgumentException("La zona del contenido debe estar dentro del cuadrado unidad y tener superficie.", nameof(content));
        }

        var outline = unitOutline.IsFrozen ? unitOutline : unitOutline.Clone();
        if (!outline.IsFrozen)
        {
            outline.Freeze();
        }

        _unitOutline = outline;
        UnitContent = content;
    }

    /// <summary>Zona del contenido dentro del cuadrado unidad.</summary>
    public Rect UnitContent { get; }

    /// <inheritdoc />
    public override Size GetOuterSize(Size content) => new(content.Width / UnitContent.Width, content.Height / UnitContent.Height);

    /// <inheritdoc />
    public override Rect GetContentBounds(Rect bounds) => new(
        bounds.Left + (UnitContent.Left * bounds.Width),
        bounds.Top + (UnitContent.Top * bounds.Height),
        UnitContent.Width * bounds.Width,
        UnitContent.Height * bounds.Height);

    /// <inheritdoc />
    public override Geometry CreateOutline(Rect bounds, double cornerRadius)
    {
        var outline = _unitOutline.Clone();
        outline.Transform = new MatrixTransform(bounds.Width, 0, 0, bounds.Height, bounds.Left, bounds.Top);
        outline.Freeze();
        return outline;
    }
}
