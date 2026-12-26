using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>Una opción de una lista desplegable: valor y nombre visible.</summary>
/// <typeparam name="T">Tipo del valor.</typeparam>
/// <param name="Value">Valor.</param>
/// <param name="Name">Nombre visible.</param>
public sealed record Option<T>(T Value, string Name)
{
    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>
/// Opciones de estilo que dependen del equipo o de la vista: formas registradas y fuentes instaladas.
/// La vista las crea (con el registro de formas y las fuentes de Windows) y los ViewModels las usan
/// para llenar las listas del editor de tipos.
/// </summary>
/// <param name="shapes">Formas disponibles (Id y nombre visible).</param>
/// <param name="fontFamilies">Fuentes instaladas.</param>
public sealed class StyleOptions(IReadOnlyList<Option<string>> shapes, IReadOnlyList<string> fontFamilies)
{
    /// <summary>Formas disponibles, en el orden en que se muestran.</summary>
    public IReadOnlyList<Option<string>> Shapes { get; } = shapes ?? throw new ArgumentNullException(nameof(shapes));

    /// <summary>Fuentes instaladas, por orden alfabético.</summary>
    public IReadOnlyList<string> FontFamilies { get; } = fontFamilies ?? throw new ArgumentNullException(nameof(fontFamilies));

    /// <summary>Estilos de relleno.</summary>
    public static IReadOnlyList<Option<FillStyle>> FillStyles { get; } =
    [
        new(FillStyle.Solid, "Sólido"),
        new(FillStyle.VerticalGradient, "Degradado vertical"),
        new(FillStyle.HorizontalGradient, "Degradado horizontal"),
    ];

    /// <summary>Estilos de borde.</summary>
    public static IReadOnlyList<Option<LineStyle>> BorderStyles { get; } =
    [
        new(LineStyle.Solid, "Continuo"),
        new(LineStyle.Dashed, "Discontinuo"),
        new(LineStyle.Dotted, "Punteado"),
    ];

    /// <summary>Recorridos de los conectores.</summary>
    public static IReadOnlyList<Option<ConnectorRouting>> Routings { get; } =
    [
        new(ConnectorRouting.Straight, "Recto"),
        new(ConnectorRouting.Curved, "Curvo (Bézier)"),
        new(ConnectorRouting.Orthogonal, "En ángulo"),
        new(ConnectorRouting.OrgChart, "Organigrama"),
    ];

    /// <summary>Terminaciones de los conectores.</summary>
    public static IReadOnlyList<Option<LineCap>> LineCaps { get; } =
    [
        new(LineCap.None, "Ninguna"),
        new(LineCap.OpenArrow, "Flecha abierta"),
        new(LineCap.ClosedArrow, "Flecha cerrada"),
        new(LineCap.Circle, "Círculo"),
        new(LineCap.Diamond, "Rombo"),
        new(LineCap.Square, "Cuadrado"),
    ];

    /// <summary>Alineaciones del texto.</summary>
    public static IReadOnlyList<Option<TextAlign>> TextAlignments { get; } =
    [
        new(TextAlign.Left, "Izquierda"),
        new(TextAlign.Center, "Centro"),
        new(TextAlign.Right, "Derecha"),
    ];

    /// <summary>Temas de la interfaz.</summary>
    public static IReadOnlyList<Option<MenuTheme>> Themes { get; } =
    [
        new(MenuTheme.System, "Como Windows"),
        new(MenuTheme.Light, "Claro"),
        new(MenuTheme.Dark, "Oscuro"),
    ];

    /// <summary>Opciones con las formas integradas y unas pocas fuentes habituales (para pruebas).</summary>
    public static StyleOptions Minimal { get; } = new(
        [.. ShapeIds.BuiltIn.Select(id => new Option<string>(id, id))],
        ["Arial", "Calibri", "Segoe UI"]);

    /// <summary>
    /// Nombre visible de una forma; si no está registrada (un archivo con una biblioteca de formas que
    /// este equipo no tiene), su Id.
    /// </summary>
    /// <param name="shapeId">Id de la forma.</param>
    public string ShapeName(string shapeId) => Shapes.FirstOrDefault(s => s.Value == shapeId)?.Name ?? shapeId;
}
