using System.Windows;

namespace SGMM.App.Export;

/// <summary>Orientación de la página.</summary>
public enum PaperOrientation
{
    /// <summary>La que mejor se ajusta al mapa: horizontal si es más ancho que alto.</summary>
    Automatic,

    /// <summary>Vertical.</summary>
    Portrait,

    /// <summary>Horizontal.</summary>
    Landscape,
}

/// <summary>Tamaño de papel, en milímetros y en vertical (el ancho es el lado corto).</summary>
/// <param name="Name">Nombre que se muestra.</param>
/// <param name="WidthMm">Ancho.</param>
/// <param name="HeightMm">Alto.</param>
public sealed record PaperSize(string Name, double WidthMm, double HeightMm)
{
    /// <summary>Unidades del lienzo (1/96 de pulgada) por milímetro.</summary>
    public const double DipsPerMm = 96 / 25.4;

    /// <summary>Puntos tipográficos (1/72 de pulgada) por milímetro.</summary>
    public const double PointsPerMm = 72 / 25.4;

    /// <summary>A4 (210 × 297 mm).</summary>
    public static PaperSize A4 { get; } = new("A4 (210 × 297 mm)", 210, 297);

    /// <summary>A3 (297 × 420 mm).</summary>
    public static PaperSize A3 { get; } = new("A3 (297 × 420 mm)", 297, 420);

    /// <summary>Tamaños habituales para imprimir.</summary>
    public static IReadOnlyList<PaperSize> Common { get; } =
    [
        A4,
        A3,
        new("A5 (148 × 210 mm)", 148, 210),
        new("A2 (420 × 594 mm)", 420, 594),
        new("Carta (8,5 × 11 pulg.)", 215.9, 279.4),
        new("Legal (8,5 × 14 pulg.)", 215.9, 355.6),
        new("Tabloide (11 × 17 pulg.)", 279.4, 431.8),
    ];

    /// <summary>Tamaños para exportar a PDF.</summary>
    public static IReadOnlyList<PaperSize> Pdf { get; } = [A4, A3];

    /// <summary>
    /// Indica si la página va en horizontal: según la orientación elegida o, si es automática, si el
    /// contenido es más ancho que alto.
    /// </summary>
    /// <param name="orientation">Orientación elegida.</param>
    /// <param name="content">Tamaño del contenido.</param>
    public static bool IsLandscape(PaperOrientation orientation, Size content) => orientation switch
    {
        PaperOrientation.Landscape => true,
        PaperOrientation.Portrait => false,
        _ => content.Width > content.Height,
    };

    /// <summary>Tamaño de la página en milímetros con su orientación.</summary>
    /// <param name="landscape">Si va en horizontal.</param>
    public Size SizeInMm(bool landscape) => landscape ? new Size(HeightMm, WidthMm) : new Size(WidthMm, HeightMm);

    /// <inheritdoc />
    public override string ToString() => Name;
}
