using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Export;

/// <summary>
/// Dibujo del mapa (o de una parte) listo para imprimirse o exportarse: el mismo que se ve en el
/// lienzo, sin selección, cuadrícula ni tiradores. Lo traducen a imagen, SVG, PDF o páginas impresas
/// <see cref="RasterExporter"/>, <see cref="SvgExporter"/>, <see cref="PdfExporter"/> y
/// <see cref="PrintPageVisual"/>.
/// </summary>
public sealed class MapScene
{
    /// <summary>Crea la escena.</summary>
    /// <param name="drawing">Dibujo en coordenadas del lienzo (congelado si se puede).</param>
    /// <param name="bounds">Zona que se exporta, en coordenadas del lienzo (el dibujo con su margen).</param>
    /// <param name="background">Color del fondo del mapa; <see langword="null"/> si es transparente.</param>
    /// <param name="links">Zonas de los nodos con vínculo.</param>
    /// <param name="title">Título del mapa.</param>
    public MapScene(Drawing drawing, Rect bounds, Color? background, IReadOnlyList<SceneLink> links, string title)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(title);
        if (bounds.IsEmpty || !(bounds.Width > 0) || !(bounds.Height > 0))
        {
            throw new ArgumentException("La zona de la escena no puede estar vacía.", nameof(bounds));
        }

        Drawing = drawing;
        Bounds = bounds;
        Background = background;
        Links = links;
        Title = title;
    }

    /// <summary>Dibujo en coordenadas del lienzo (1/96 de pulgada).</summary>
    public Drawing Drawing { get; }

    /// <summary>Zona que se exporta, en coordenadas del lienzo: el dibujo con su margen.</summary>
    public Rect Bounds { get; }

    /// <summary>Color del fondo del mapa; <see langword="null"/> si es transparente.</summary>
    public Color? Background { get; }

    /// <summary>Zonas de los nodos con vínculo, que se pueden pulsar en el PDF y en el SVG.</summary>
    public IReadOnlyList<SceneLink> Links { get; }

    /// <summary>Título del mapa (para los metadatos del PDF y el encabezado de la impresión).</summary>
    public string Title { get; }

    /// <summary>Color con el que se pinta el fondo cuando no es transparente: el del mapa o, si no tiene, blanco.</summary>
    public Color OpaqueBackground => Background is { A: > 0 } color ? color : Colors.White;
}

/// <summary>Zona de un nodo con vínculo, con su destino ya resuelto.</summary>
/// <param name="Area">Rectángulo del nodo, en coordenadas del lienzo.</param>
/// <param name="Target">Destino.</param>
public sealed record SceneLink(Rect Area, ExportLinkTarget Target);
