namespace SGMM.Core.Styles;

/// <summary>
/// Estilo de grupo de la paleta del mapa (el contorno que rodea a sus nodos).
/// </summary>
public sealed record GroupType
{
    /// <summary>Identificador estable dentro de la paleta del mapa.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>
    /// Forma del contorno: uno de <see cref="ShapeIds.GroupShapes"/> (rectángulo, redondeado, elipse o
    /// envolvente ajustada). Una forma desconocida se dibuja como un rectángulo.
    /// </summary>
    public string Shape { get; init; } = ShapeIds.RoundedRectangle;

    /// <summary>Radio de las esquinas si la forma es un rectángulo redondeado.</summary>
    public double CornerRadius { get; init; } = 10;

    /// <summary>Color de relleno.</summary>
    public ColorRgba Fill { get; init; } = new(230, 240, 255, 128);

    /// <summary>Color del borde.</summary>
    public ColorRgba BorderColor { get; init; } = new(100, 140, 200);

    /// <summary>Grosor del borde en unidades lógicas.</summary>
    public double BorderThickness { get; init; } = 1;

    /// <summary>Trazo del borde.</summary>
    public LineStyle BorderStyle { get; init; } = LineStyle.Dashed;

    /// <summary>Separación entre los miembros y el contorno.</summary>
    public double Padding { get; init; } = 12;

    /// <summary>Familia de letra del título del grupo.</summary>
    public string TitleFontFamily { get; init; } = "Segoe UI";

    /// <summary>Tamaño de letra del título del grupo, en puntos lógicos.</summary>
    public double TitleFontSize { get; init; } = 12;

    /// <summary>Indica si el título del grupo va en negrita.</summary>
    public bool TitleIsBold { get; init; } = true;

    /// <summary>Color del título del grupo.</summary>
    public ColorRgba TitleColor { get; init; } = new(60, 90, 140);
}
