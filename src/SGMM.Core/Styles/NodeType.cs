namespace SGMM.Core.Styles;

/// <summary>Relleno del fondo de un nodo.</summary>
public enum FillStyle
{
    /// <summary>Color sólido (<see cref="NodeType.Fill"/>).</summary>
    Solid = 0,

    /// <summary>Degradado de arriba (<see cref="NodeType.Fill"/>) abajo (<see cref="NodeType.FillEnd"/>).</summary>
    VerticalGradient = 1,

    /// <summary>Degradado de izquierda (<see cref="NodeType.Fill"/>) a derecha (<see cref="NodeType.FillEnd"/>).</summary>
    HorizontalGradient = 2,
}

/// <summary>Alineación horizontal del texto dentro del nodo.</summary>
public enum TextAlign
{
    /// <summary>A la izquierda.</summary>
    Left = 0,

    /// <summary>Centrado.</summary>
    Center = 1,

    /// <summary>A la derecha.</summary>
    Right = 2,
}

/// <summary>
/// Tipo de nodo de la paleta del mapa: el aspecto que comparten todos los nodos que lo usan. Al
/// cambiar el tipo cambian todos esos nodos. Cada nodo puede sobrescribir localmente parte de él con
/// un <see cref="NodeStyleOverride"/>.
/// </summary>
/// <remarks>
/// Las medidas están en unidades lógicas del lienzo (1/96 de pulgada) y el tamaño de letra, en
/// puntos. El modelo no limita los valores; quien dibuja debe acotarlos (por ejemplo, un grosor negativo).
/// </remarks>
public sealed record NodeType
{
    /// <summary>Identificador estable dentro de la paleta del mapa.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Forma del contorno: un identificador de <see cref="ShapeIds"/> o de una biblioteca de formas.</summary>
    public string Shape { get; init; } = ShapeIds.RoundedRectangle;

    /// <summary>Radio de las esquinas de <see cref="ShapeIds.RoundedRectangle"/>.</summary>
    public double CornerRadius { get; init; } = 6;

    /// <summary>Color del fondo; en un degradado, el color inicial.</summary>
    public ColorRgba Fill { get; init; } = ColorRgba.White;

    /// <summary>Tipo de relleno: sólido o degradado.</summary>
    public FillStyle FillStyle { get; init; } = FillStyle.Solid;

    /// <summary>Color final del degradado; no se usa con un relleno sólido.</summary>
    public ColorRgba FillEnd { get; init; } = ColorRgba.White;

    /// <summary>Color del borde.</summary>
    public ColorRgba BorderColor { get; init; } = ColorRgba.Black;

    /// <summary>Grosor del borde; 0 para no dibujarlo.</summary>
    public double BorderThickness { get; init; } = 1;

    /// <summary>Trazo del borde.</summary>
    public LineStyle BorderStyle { get; init; } = LineStyle.Solid;

    /// <summary>Si el nodo proyecta una sombra.</summary>
    public bool HasShadow { get; init; }

    /// <summary>Margen interior entre el borde y el texto, igual en los cuatro lados.</summary>
    public double Padding { get; init; } = 8;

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

    /// <summary>Alineación del texto.</summary>
    public TextAlign TextAlignment { get; init; } = TextAlign.Center;

    /// <summary>Ancho mínimo del nodo.</summary>
    public double MinWidth { get; init; } = 40;

    /// <summary>Alto mínimo del nodo.</summary>
    public double MinHeight { get; init; }

    /// <summary>
    /// Ancho máximo del nodo: un texto más largo continúa en la línea siguiente (ajuste de línea).
    /// </summary>
    public double MaxWidth { get; init; } = 260;

    /// <summary>
    /// Devuelve el estilo resultante de aplicar los valores locales de <paramref name="styleOverride"/>.
    /// Las propiedades que el cambio local no indica conservan el valor de este estilo.
    /// </summary>
    /// <param name="styleOverride">Cambios locales; <see langword="null"/> para no cambiar nada.</param>
    public NodeType With(NodeStyleOverride? styleOverride) => styleOverride is null ? this : this with
    {
        Shape = styleOverride.Shape ?? Shape,
        CornerRadius = styleOverride.CornerRadius ?? CornerRadius,
        Fill = styleOverride.Fill ?? Fill,
        FillStyle = styleOverride.FillStyle ?? FillStyle,
        FillEnd = styleOverride.FillEnd ?? FillEnd,
        BorderColor = styleOverride.BorderColor ?? BorderColor,
        BorderThickness = styleOverride.BorderThickness ?? BorderThickness,
        BorderStyle = styleOverride.BorderStyle ?? BorderStyle,
        HasShadow = styleOverride.HasShadow ?? HasShadow,
        Padding = styleOverride.Padding ?? Padding,
        FontFamily = styleOverride.FontFamily ?? FontFamily,
        FontSize = styleOverride.FontSize ?? FontSize,
        IsBold = styleOverride.IsBold ?? IsBold,
        IsItalic = styleOverride.IsItalic ?? IsItalic,
        TextColor = styleOverride.TextColor ?? TextColor,
        TextAlignment = styleOverride.TextAlignment ?? TextAlignment,
        MinWidth = styleOverride.MinWidth ?? MinWidth,
        MinHeight = styleOverride.MinHeight ?? MinHeight,
        MaxWidth = styleOverride.MaxWidth ?? MaxWidth,
    };
}

/// <summary>
/// Cambios locales de estilo de un nodo concreto. Cada propiedad con valor sustituye a la de su
/// <see cref="NodeType"/>; las que son <see langword="null"/> se heredan del tipo.
/// </summary>
public sealed record NodeStyleOverride
{
    private static readonly NodeStyleOverride Empty = new();

    /// <summary>Indica si no cambia ninguna propiedad.</summary>
    public bool IsEmpty => this == Empty;

    /// <summary>Forma del contorno.</summary>
    public string? Shape { get; init; }

    /// <summary>Radio de las esquinas.</summary>
    public double? CornerRadius { get; init; }

    /// <summary>Color del fondo.</summary>
    public ColorRgba? Fill { get; init; }

    /// <summary>Tipo de relleno.</summary>
    public FillStyle? FillStyle { get; init; }

    /// <summary>Color final del degradado.</summary>
    public ColorRgba? FillEnd { get; init; }

    /// <summary>Color del borde.</summary>
    public ColorRgba? BorderColor { get; init; }

    /// <summary>Grosor del borde.</summary>
    public double? BorderThickness { get; init; }

    /// <summary>Trazo del borde.</summary>
    public LineStyle? BorderStyle { get; init; }

    /// <summary>Sombra.</summary>
    public bool? HasShadow { get; init; }

    /// <summary>Margen interior.</summary>
    public double? Padding { get; init; }

    /// <summary>Familia tipográfica.</summary>
    public string? FontFamily { get; init; }

    /// <summary>Tamaño de letra en puntos.</summary>
    public double? FontSize { get; init; }

    /// <summary>Texto en negrita.</summary>
    public bool? IsBold { get; init; }

    /// <summary>Texto en cursiva.</summary>
    public bool? IsItalic { get; init; }

    /// <summary>Color del texto.</summary>
    public ColorRgba? TextColor { get; init; }

    /// <summary>Alineación del texto.</summary>
    public TextAlign? TextAlignment { get; init; }

    /// <summary>Ancho mínimo.</summary>
    public double? MinWidth { get; init; }

    /// <summary>Alto mínimo.</summary>
    public double? MinHeight { get; init; }

    /// <summary>Ancho máximo (ajuste de línea).</summary>
    public double? MaxWidth { get; init; }
}
