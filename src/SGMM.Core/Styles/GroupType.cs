namespace SGMM.Core.Styles;

/// <summary>
/// Tipo visual de grupo (el contorno que rodea a sus miembros). Por ahora es solo un contenedor de datos.
/// </summary>
public sealed record GroupType
{
    /// <summary>Identificador estable dentro de la biblioteca de estilos.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Forma del contorno.</summary>
    public ShapeRef Shape { get; init; } = ShapeRef.RoundedRectangle;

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
