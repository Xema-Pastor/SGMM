namespace SGMM.Core.Styles;

/// <summary>
/// Forma del contorno de un nodo o de un grupo. La lista es cerrada: SGMM no usa bibliotecas de formas.
/// </summary>
public enum ShapeKind
{
    /// <summary>Rectángulo.</summary>
    Rectangle = 0,

    /// <summary>Rectángulo con esquinas redondeadas.</summary>
    RoundedRectangle = 1,

    /// <summary>Elipse; es un círculo si el ancho y el alto coinciden.</summary>
    Ellipse = 2,

    /// <summary>Hexágono.</summary>
    Hexagon = 3,

    /// <summary>Sin contorno: solo se dibuja el contenido.</summary>
    None = 4,
}
