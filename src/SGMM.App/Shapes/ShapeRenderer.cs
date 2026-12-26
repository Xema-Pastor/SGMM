using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Shapes;

/// <summary>
/// Base de las formas que se dibujan como una geometría cerrada: sombra desplazada, fondo y borde.
/// Las formas nuevas solo tienen que dar su contorno y, si no son rectangulares, cómo encaja el contenido.
/// </summary>
/// <param name="id">Identificador de la forma.</param>
/// <param name="displayName">Nombre para el usuario.</param>
public abstract class ShapeRenderer(string id, string displayName) : IShapeRenderer
{
    /// <summary>Desplazamiento de la sombra, en unidades del lienzo.</summary>
    public const double ShadowOffset = 3;

    /// <inheritdoc />
    public string Id { get; } = id;

    /// <inheritdoc />
    public string DisplayName { get; } = displayName;

    /// <inheritdoc />
    public virtual Size GetOuterSize(Size content) => content;

    /// <inheritdoc />
    public virtual Rect GetContentBounds(Rect bounds) => bounds;

    /// <inheritdoc />
    public abstract Geometry CreateOutline(Rect bounds, double cornerRadius);

    /// <inheritdoc />
    public virtual void Draw(DrawingContext dc, Rect bounds, ShapePaint paint)
    {
        ArgumentNullException.ThrowIfNull(dc);
        ArgumentNullException.ThrowIfNull(paint);
        var outline = CreateOutline(bounds, paint.CornerRadius);
        if (paint.Shadow is { } shadow)
        {
            dc.PushTransform(new TranslateTransform(ShadowOffset, ShadowOffset));
            dc.DrawGeometry(shadow, null, outline);
            dc.Pop();
        }

        dc.DrawGeometry(paint.Fill, paint.Border, outline);
    }

    /// <summary>Polígono cerrado con los vértices indicados.</summary>
    /// <param name="points">Vértices, en orden.</param>
    protected static Geometry Polygon(params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            context.BeginFigure(points[0], isFilled: true, isClosed: true);
            context.PolyLineTo(points[1..], isStroked: true, isSmoothJoin: true);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Rectángulo con el mismo centro y el tamaño indicado.</summary>
    /// <param name="bounds">Rectángulo original.</param>
    /// <param name="width">Ancho nuevo.</param>
    /// <param name="height">Alto nuevo.</param>
    protected static Rect Centered(Rect bounds, double width, double height) =>
        new(bounds.Left + ((bounds.Width - width) / 2), bounds.Top + ((bounds.Height - height) / 2), Math.Max(0, width), Math.Max(0, height));
}
