namespace SGMM.Core.Styles;

/// <summary>
/// Identificadores de las formas de contorno de nodos y grupos.
/// </summary>
/// <remarks>
/// La lista de formas es <b>abierta</b>: el modelo guarda solo el identificador y no comprueba que
/// la forma exista. Quien dibuja (la aplicación) tiene un registro de formas en el que se pueden
/// añadir bibliotecas nuevas (diagrama de flujo, imágenes…) sin cambiar el modelo ni el formato de
/// archivo. Una forma que no está registrada se dibuja como un rectángulo y se conserva al guardar.
/// </remarks>
public static class ShapeIds
{
    /// <summary>Longitud máxima de un identificador.</summary>
    public const int MaxLength = 64;

    /// <summary>Rectángulo.</summary>
    public const string Rectangle = "rectangle";

    /// <summary>Rectángulo con esquinas redondeadas (radio en <see cref="NodeType.CornerRadius"/>).</summary>
    public const string RoundedRectangle = "roundedRectangle";

    /// <summary>Elipse que ocupa todo el nodo.</summary>
    public const string Ellipse = "ellipse";

    /// <summary>Círculo: el nodo tiene el mismo ancho que alto.</summary>
    public const string Circle = "circle";

    /// <summary>Hexágono con los vértices a izquierda y derecha.</summary>
    public const string Hexagon = "hexagon";

    /// <summary>Rombo.</summary>
    public const string Diamond = "diamond";

    /// <summary>Paralelogramo inclinado hacia la derecha.</summary>
    public const string Parallelogram = "parallelogram";

    /// <summary>Cápsula: rectángulo con los extremos semicirculares.</summary>
    public const string Capsule = "capsule";

    /// <summary>Solo una línea debajo del texto.</summary>
    public const string Underline = "underline";

    /// <summary>Sin borde: solo el fondo (si no es transparente) y el texto.</summary>
    public const string None = "none";

    /// <summary>
    /// Envolvente ajustada: solo para grupos. El contorno rodea de cerca a los miembros (su envolvente
    /// convexa, separada por el margen) en lugar de ser un rectángulo o una elipse.
    /// </summary>
    public const string Hull = "hull";

    /// <summary>Formas integradas de los nodos, en el orden en que se ofrecen.</summary>
    public static IReadOnlyList<string> BuiltIn { get; } =
        [Rectangle, RoundedRectangle, Ellipse, Circle, Hexagon, Diamond, Parallelogram, Capsule, Underline, None];

    /// <summary>Formas del contorno de los grupos, en el orden en que se ofrecen.</summary>
    public static IReadOnlyList<string> GroupShapes { get; } = [Rectangle, RoundedRectangle, Ellipse, Hull];

    /// <summary>
    /// Indica si el texto sirve como identificador de forma: de 1 a <see cref="MaxLength"/> caracteres
    /// ASCII entre letras, dígitos, <c>.</c>, <c>_</c> y <c>-</c>. No comprueba que la forma exista.
    /// </summary>
    /// <param name="id">Identificador.</param>
    public static bool IsValid(string? id) =>
        !string.IsNullOrEmpty(id)
        && id.Length <= MaxLength
        && id.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-');
}
