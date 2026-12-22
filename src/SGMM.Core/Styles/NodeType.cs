namespace SGMM.Core.Styles;

/// <summary>
/// Tipo visual de nodo: el estilo que comparten todos los nodos que lo referencian.
/// Por ahora es solo un contenedor de datos.
/// </summary>
public sealed record NodeType
{
    /// <summary>Identificador estable dentro de la biblioteca de estilos.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Forma del contorno.</summary>
    public ShapeRef Shape { get; init; } = ShapeRef.RoundedRectangle;

    /// <summary>Color de relleno.</summary>
    public ColorRgba Fill { get; init; } = ColorRgba.White;

    /// <summary>Color del borde.</summary>
    public ColorRgba BorderColor { get; init; } = ColorRgba.Black;

    /// <summary>Grosor del borde en unidades lógicas.</summary>
    public double BorderThickness { get; init; } = 1;

    /// <summary>Familia tipográfica.</summary>
    public string FontFamily { get; init; } = "Segoe UI";

    /// <summary>Tamaño de letra en puntos.</summary>
    public double FontSize { get; init; } = 12;

    /// <summary>Texto en negrita.</summary>
    public bool IsBold { get; init; }

    /// <summary>Texto en cursiva.</summary>
    public bool IsItalic { get; init; }

    /// <summary>Color del texto.</summary>
    public ColorRgba TextColor { get; init; } = ColorRgba.Black;

    /// <summary>Margen interior entre el borde y el texto.</summary>
    public double Padding { get; init; } = 8;
}
