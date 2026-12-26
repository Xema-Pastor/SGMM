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

    /// <summary>Forma del contorno: un identificador de <see cref="ShapeIds"/>.</summary>
    public string Shape { get; init; } = ShapeIds.RoundedRectangle;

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
}
