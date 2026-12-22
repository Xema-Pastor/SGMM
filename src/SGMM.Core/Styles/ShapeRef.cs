namespace SGMM.Core.Styles;

/// <summary>
/// Referencia a una forma dentro de una biblioteca de formas.
/// </summary>
/// <remarks>
/// Punto de extensión: hoy solo existe la biblioteca integrada <see cref="BuiltInLibrary"/>.
/// Las futuras bibliotecas (diagrama de flujo, imagen, especializadas) aportarán formas
/// con su propio <see cref="LibraryId"/> sin cambiar el modelo. Véase el ADR 0002.
/// </remarks>
/// <param name="LibraryId">Identificador de la biblioteca de formas.</param>
/// <param name="ShapeId">Identificador de la forma dentro de la biblioteca.</param>
public sealed record ShapeRef(string LibraryId, string ShapeId)
{
    /// <summary>Identificador de la biblioteca de formas básicas integrada.</summary>
    public const string BuiltInLibrary = "basicas";

    /// <summary>Rectángulo.</summary>
    public static ShapeRef Rectangle { get; } = new(BuiltInLibrary, "rectangulo");

    /// <summary>Rectángulo con esquinas redondeadas.</summary>
    public static ShapeRef RoundedRectangle { get; } = new(BuiltInLibrary, "rectangulo-redondeado");

    /// <summary>Elipse.</summary>
    public static ShapeRef Ellipse { get; } = new(BuiltInLibrary, "elipse");

    /// <summary>Cápsula (extremos semicirculares).</summary>
    public static ShapeRef Capsule { get; } = new(BuiltInLibrary, "capsula");

    /// <summary>Sin forma: solo se dibuja el contenido.</summary>
    public static ShapeRef None { get; } = new(BuiltInLibrary, "ninguna");
}
