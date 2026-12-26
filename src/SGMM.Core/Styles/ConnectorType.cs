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
    /// <summary>Línea recta (o quebrada, si tiene puntos de control).</summary>
    Straight = 0,

    /// <summary>Curva de Bézier.</summary>
    Curved = 1,

    /// <summary>
    /// En ángulo: tramos horizontales y verticales, con las esquinas redondeadas según
    /// <see cref="ConnectorType.CornerRadius"/>.
    /// </summary>
    Orthogonal = 2,

    /// <summary>
    /// Organigrama: sale hacia abajo del origen, recorre una barra horizontal y baja al destino. Las
    /// esquinas se redondean según <see cref="ConnectorType.CornerRadius"/>.
    /// </summary>
    OrgChart = 3,
}

/// <summary>Terminación de un extremo de conector.</summary>
public enum LineCap
{
    /// <summary>Sin terminación.</summary>
    None = 0,

    /// <summary>Flecha cerrada (triángulo relleno).</summary>
    ClosedArrow = 1,

    /// <summary>Círculo relleno.</summary>
    Circle = 2,

    /// <summary>Flecha abierta (dos trazos).</summary>
    OpenArrow = 3,

    /// <summary>Rombo relleno.</summary>
    Diamond = 4,

    /// <summary>Cuadrado relleno.</summary>
    Square = 5,
}

/// <summary>
/// Tipo de conector de la paleta del mapa (rama padre-hijo o conexión libre): el aspecto que comparten
/// todos los conectores que lo usan. Es independiente del tipo de los nodos que une. Cada conector
/// puede sobrescribir localmente parte de él con un <see cref="ConnectorStyleOverride"/>.
/// </summary>
/// <remarks>
/// Las medidas están en unidades lógicas del lienzo (1/96 de pulgada) y el tamaño de letra de la
/// etiqueta, en puntos. El modelo no limita los valores; quien dibuja debe acotarlos.
/// </remarks>
public sealed record ConnectorType
{
    /// <summary>Identificador estable dentro de la paleta del mapa.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Color de la línea (y de las terminaciones).</summary>
    public ColorRgba Color { get; init; } = ColorRgba.Black;

    /// <summary>Grosor de la línea en unidades lógicas.</summary>
    public double Thickness { get; init; } = 1.5;

    /// <summary>Patrón del trazo.</summary>
    public LineStyle LineStyle { get; init; } = LineStyle.Solid;

    /// <summary>Recorrido.</summary>
    public ConnectorRouting Routing { get; init; } = ConnectorRouting.Curved;

    /// <summary>
    /// Radio de las esquinas de los recorridos <see cref="ConnectorRouting.Orthogonal"/> y
    /// <see cref="ConnectorRouting.OrgChart"/>; 0 para esquinas en ángulo recto.
    /// </summary>
    public double CornerRadius { get; init; } = 6;

    /// <summary>Terminación en el origen.</summary>
    public LineCap StartCap { get; init; } = LineCap.None;

    /// <summary>Largo de la terminación del origen, en unidades lógicas.</summary>
    public double StartCapSize { get; init; } = 10;

    /// <summary>Terminación en el destino.</summary>
    public LineCap EndCap { get; init; } = LineCap.None;

    /// <summary>Largo de la terminación del destino, en unidades lógicas.</summary>
    public double EndCapSize { get; init; } = 10;

    /// <summary>Familia tipográfica de la etiqueta.</summary>
    public string LabelFontFamily { get; init; } = "Segoe UI";

    /// <summary>Tamaño de letra de la etiqueta, en puntos.</summary>
    public double LabelFontSize { get; init; } = 9;

    /// <summary>Etiqueta en negrita.</summary>
    public bool LabelIsBold { get; init; }

    /// <summary>Etiqueta en cursiva.</summary>
    public bool LabelIsItalic { get; init; }

    /// <summary>Color del texto de la etiqueta.</summary>
    public ColorRgba LabelColor { get; init; } = new(64, 64, 64);

    /// <summary>Fondo de la etiqueta; transparente para no dibujarlo.</summary>
    public ColorRgba LabelBackground { get; init; } = ColorRgba.White;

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
        CornerRadius = styleOverride.CornerRadius ?? CornerRadius,
        StartCap = styleOverride.StartCap ?? StartCap,
        StartCapSize = styleOverride.StartCapSize ?? StartCapSize,
        EndCap = styleOverride.EndCap ?? EndCap,
        EndCapSize = styleOverride.EndCapSize ?? EndCapSize,
        LabelFontFamily = styleOverride.LabelFontFamily ?? LabelFontFamily,
        LabelFontSize = styleOverride.LabelFontSize ?? LabelFontSize,
        LabelIsBold = styleOverride.LabelIsBold ?? LabelIsBold,
        LabelIsItalic = styleOverride.LabelIsItalic ?? LabelIsItalic,
        LabelColor = styleOverride.LabelColor ?? LabelColor,
        LabelBackground = styleOverride.LabelBackground ?? LabelBackground,
    };
}

/// <summary>
/// Cambios locales de estilo de un conector concreto. Cada propiedad con valor sustituye a la de su
/// <see cref="ConnectorType"/>; las que son <see langword="null"/> se heredan del estilo.
/// </summary>
public sealed record ConnectorStyleOverride
{
    private static readonly ConnectorStyleOverride Empty = new();

    /// <summary>Indica si no cambia ninguna propiedad.</summary>
    public bool IsEmpty => this == Empty;

    /// <summary>Color de la línea.</summary>
    public ColorRgba? Color { get; init; }

    /// <summary>Grosor de la línea.</summary>
    public double? Thickness { get; init; }

    /// <summary>Patrón del trazo.</summary>
    public LineStyle? LineStyle { get; init; }

    /// <summary>Recorrido.</summary>
    public ConnectorRouting? Routing { get; init; }

    /// <summary>Radio de las esquinas.</summary>
    public double? CornerRadius { get; init; }

    /// <summary>Terminación en el origen.</summary>
    public LineCap? StartCap { get; init; }

    /// <summary>Largo de la terminación del origen.</summary>
    public double? StartCapSize { get; init; }

    /// <summary>Terminación en el destino.</summary>
    public LineCap? EndCap { get; init; }

    /// <summary>Largo de la terminación del destino.</summary>
    public double? EndCapSize { get; init; }

    /// <summary>Familia tipográfica de la etiqueta.</summary>
    public string? LabelFontFamily { get; init; }

    /// <summary>Tamaño de letra de la etiqueta.</summary>
    public double? LabelFontSize { get; init; }

    /// <summary>Etiqueta en negrita.</summary>
    public bool? LabelIsBold { get; init; }

    /// <summary>Etiqueta en cursiva.</summary>
    public bool? LabelIsItalic { get; init; }

    /// <summary>Color del texto de la etiqueta.</summary>
    public ColorRgba? LabelColor { get; init; }

    /// <summary>Fondo de la etiqueta.</summary>
    public ColorRgba? LabelBackground { get; init; }
}
