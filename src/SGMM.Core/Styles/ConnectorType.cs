namespace SGMM.Core.Styles;

/// <summary>Trazo de una línea.</summary>
public enum LineStyle
{
    /// <summary>Continuo.</summary>
    Solid,

    /// <summary>Discontinuo.</summary>
    Dashed,

    /// <summary>Punteado.</summary>
    Dotted,
}

/// <summary>Forma del recorrido de un conector.</summary>
public enum ConnectorRouting
{
    /// <summary>Línea recta.</summary>
    Straight,

    /// <summary>Curva suave.</summary>
    Curved,

    /// <summary>Tramos horizontales y verticales.</summary>
    Orthogonal,
}

/// <summary>Remate de un extremo de conector.</summary>
public enum LineCap
{
    /// <summary>Sin remate.</summary>
    None,

    /// <summary>Punta de flecha.</summary>
    Arrow,

    /// <summary>Círculo.</summary>
    Circle,
}

/// <summary>
/// Tipo visual de conector. Por ahora es solo un contenedor de datos.
/// </summary>
public sealed record ConnectorType
{
    /// <summary>Identificador estable dentro de la biblioteca de estilos.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Color de la línea.</summary>
    public ColorRgba Color { get; init; } = ColorRgba.Black;

    /// <summary>Grosor de la línea en unidades lógicas.</summary>
    public double Thickness { get; init; } = 1.5;

    /// <summary>Trazo.</summary>
    public LineStyle LineStyle { get; init; } = LineStyle.Solid;

    /// <summary>Recorrido.</summary>
    public ConnectorRouting Routing { get; init; } = ConnectorRouting.Curved;

    /// <summary>Remate en el origen.</summary>
    public LineCap StartCap { get; init; } = LineCap.None;

    /// <summary>Remate en el destino.</summary>
    public LineCap EndCap { get; init; } = LineCap.None;
}
