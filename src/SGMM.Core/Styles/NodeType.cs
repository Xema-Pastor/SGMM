namespace SGMM.Core.Styles;

/// <summary>
/// Estilo de nodo de la paleta del mapa: el aspecto que comparten todos los nodos que lo usan.
/// Cada nodo puede sobrescribir localmente parte de él con un <see cref="NodeStyleOverride"/>.
/// </summary>
public sealed record NodeType
{
    /// <summary>Identificador estable dentro de la paleta del mapa.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Forma del contorno.</summary>
    public ShapeKind Shape { get; init; } = ShapeKind.RoundedRectangle;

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

    /// <summary>
    /// Devuelve el estilo resultante de aplicar los valores locales de <paramref name="styleOverride"/>.
    /// Las propiedades que el cambio local no indica conservan el valor de este estilo.
    /// </summary>
    /// <param name="styleOverride">Cambios locales; <see langword="null"/> para no cambiar nada.</param>
    public NodeType With(NodeStyleOverride? styleOverride) => styleOverride is null ? this : this with
    {
        Shape = styleOverride.Shape ?? Shape,
        Fill = styleOverride.Fill ?? Fill,
        BorderColor = styleOverride.BorderColor ?? BorderColor,
        BorderThickness = styleOverride.BorderThickness ?? BorderThickness,
        FontFamily = styleOverride.FontFamily ?? FontFamily,
        FontSize = styleOverride.FontSize ?? FontSize,
        IsBold = styleOverride.IsBold ?? IsBold,
        IsItalic = styleOverride.IsItalic ?? IsItalic,
        TextColor = styleOverride.TextColor ?? TextColor,
        Padding = styleOverride.Padding ?? Padding,
    };
}

/// <summary>
/// Cambios locales de estilo de un nodo concreto. Cada propiedad con valor sustituye a la de su
/// <see cref="NodeType"/>; las que son <see langword="null"/> se heredan del estilo.
/// </summary>
public sealed record NodeStyleOverride
{
    /// <summary>Forma del contorno.</summary>
    public ShapeKind? Shape { get; init; }

    /// <summary>Color de relleno.</summary>
    public ColorRgba? Fill { get; init; }

    /// <summary>Color del borde.</summary>
    public ColorRgba? BorderColor { get; init; }

    /// <summary>Grosor del borde.</summary>
    public double? BorderThickness { get; init; }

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

    /// <summary>Margen interior.</summary>
    public double? Padding { get; init; }
}
