using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Shapes;

/// <summary>Pinceles con los que se dibuja una forma, ya calculados a partir del tipo de nodo.</summary>
/// <param name="Fill">Fondo; <see langword="null"/> si es transparente.</param>
/// <param name="Border">Borde; <see langword="null"/> si no se dibuja.</param>
/// <param name="Shadow">Color de la sombra; <see langword="null"/> si no tiene.</param>
/// <param name="CornerRadius">Radio de las esquinas, para las formas que lo usan.</param>
public sealed record ShapePaint(Brush? Fill, Pen? Border, Brush? Shadow, double CornerRadius);

/// <summary>
/// Dibuja una forma de contorno de nodo. Cada forma tiene un identificador estable, que es lo que
/// guarda el modelo (<see cref="Core.Styles.NodeType.Shape"/>).
/// </summary>
/// <remarks>
/// Las formas se registran en un <see cref="ShapeRegistry"/>. Para añadir una biblioteca de formas
/// (diagrama de flujo, imágenes…) basta con implementar esta interfaz y registrar las formas nuevas:
/// no hay que tocar el dibujo de los nodos, el modelo ni el formato de archivo.
/// </remarks>
public interface IShapeRenderer
{
    /// <summary>Identificador que se guarda en el archivo (por ejemplo, <c>roundedRectangle</c> o <c>flujo.decision</c>).</summary>
    string Id { get; }

    /// <summary>Nombre para el usuario.</summary>
    string DisplayName { get; }

    /// <summary>
    /// Tamaño que necesita la forma para que quepa dentro un contenido rectangular (texto más márgenes).
    /// Por ejemplo, una elipse es más grande que el rectángulo que contiene.
    /// </summary>
    /// <param name="content">Tamaño del contenido.</param>
    Size GetOuterSize(Size content);

    /// <summary>Zona de la forma donde se coloca el contenido; la inversa de <see cref="GetOuterSize(Size)"/>.</summary>
    /// <param name="bounds">Rectángulo de la forma.</param>
    Rect GetContentBounds(Rect bounds);

    /// <summary>Contorno de la forma, para dibujarla, recortar su contenido o resaltarla.</summary>
    /// <param name="bounds">Rectángulo de la forma.</param>
    /// <param name="cornerRadius">Radio de las esquinas, para las formas que lo usan.</param>
    Geometry CreateOutline(Rect bounds, double cornerRadius);

    /// <summary>Dibuja la sombra, el fondo y el borde.</summary>
    /// <param name="dc">Contexto de dibujo.</param>
    /// <param name="bounds">Rectángulo de la forma.</param>
    /// <param name="paint">Pinceles.</param>
    void Draw(DrawingContext dc, Rect bounds, ShapePaint paint);
}
