namespace SGMM.Core.Styles;

/// <summary>Trazo de una línea.</summary>
public enum LineStyle
{
    /// <summary>Continuo.</summary>
    Solid = 0,

    /// <summary>Discontinuo.</summary>
    Dashed = 1,

    /// <summary>Punteado.</summary>
    Dotted = 2,
}

/// <summary>Forma del recorrido de un conector.</summary>
public enum ConnectorRouting
{
    /// <summary>Línea recta.</summary>
    Straight = 0,

    /// <summary>Curva suave.</summary>
    Curved = 1,

    /// <summary>Tramos horizontales y verticales.</summary>
    Orthogonal = 2,
}

/// <summary>Remate de un extremo de conector.</summary>
public enum LineCap
{
    /// <summary>Sin remate.</summary>
    None = 0,

    /// <summary>Punta de flecha.</summary>
    Arrow = 1,

    /// <summary>Círculo.</summary>
    Circle = 2,
}

/// <summary>
/// Estilo de conector (rama padre-hijo o conexión libre) de la paleta del mapa. Es independiente
/// del estilo de los nodos que une. Cada conector puede sobrescribir localmente parte de él con un
/// <see cref="ConnectorStyleOverride"/>.
/// </summary>
public sealed record ConnectorType
{
    /// <summary>Identificador estable dentro de la paleta del mapa.</summary>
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

    /// <summary>
    /// Devuelve el estilo resultante de aplicar los valores locales de <paramref name="styleOverride"/>.
    /// </summary>
    /// <param name="styleOverride">Cambios locales; <see langword="null"/> para no cambiar nada.</param>
    public ConnectorType With(ConnectorStyleOverride? styleOverride) => styleOverride is null ? this : this with
    {
        Color = styleOverride.Color ?? Color,
        Thickness = styleOverride.Thickness ?? Thickness,
        LineStyle = styleOverride.LineStyle ?? LineStyle,
        Routing = styleOverride.Routing ?? Routing,
        StartCap = styleOverride.StartCap ?? StartCap,
        EndCap = styleOverride.EndCap ?? EndCap,
    };
}

/// <summary>
/// Cambios locales de estilo de un conector concreto. Cada propiedad con valor sustituye a la de su
/// <see cref="ConnectorType"/>; las que son <see langword="null"/> se heredan del estilo.
/// </summary>
public sealed record ConnectorStyleOverride
{
    /// <summary>Color de la línea.</summary>
    public ColorRgba? Color { get; init; }

    /// <summary>Grosor de la línea.</summary>
    public double? Thickness { get; init; }

    /// <summary>Trazo.</summary>
    public LineStyle? LineStyle { get; init; }

    /// <summary>Recorrido.</summary>
    public ConnectorRouting? Routing { get; init; }

    /// <summary>Remate en el origen.</summary>
    public LineCap? StartCap { get; init; }

    /// <summary>Remate en el destino.</summary>
    public LineCap? EndCap { get; init; }
}
