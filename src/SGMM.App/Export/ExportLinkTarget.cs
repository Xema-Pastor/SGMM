using System.Windows;
using SGMM.Core.Model;

namespace SGMM.App.Export;

/// <summary>
/// Destino de un vínculo en un archivo exportado: una dirección (web o <c>file:</c>) o un punto del
/// propio mapa (vínculo a otro nodo).
/// </summary>
/// <remarks>
/// Se aplican las mismas precauciones que al abrir un vínculo en la aplicación, pero sin poder
/// preguntar: los esquemas que no son <c>http</c>, <c>https</c>, <c>mailto</c> ni <c>ftp</c> y los
/// ejecutables no se exportan como vínculo. Las rutas relativas se resuelven desde la carpeta del
/// mapa, porque el archivo exportado puede guardarse en otra.
/// </remarks>
public sealed record ExportLinkTarget
{
    private ExportLinkTarget(string? uri, Point? point)
    {
        Uri = uri;
        Point = point;
    }

    /// <summary>Dirección absoluta (<c>https:</c>, <c>mailto:</c>, <c>file:</c>…); <see langword="null"/> si es un vínculo interno.</summary>
    public string? Uri { get; }

    /// <summary>Esquina superior izquierda del nodo de destino, en coordenadas del lienzo; <see langword="null"/> si es una dirección.</summary>
    public Point? Point { get; }

    /// <summary>Vínculo a una dirección.</summary>
    /// <param name="uri">Dirección absoluta.</param>
    public static ExportLinkTarget ToUri(string uri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uri);
        return new ExportLinkTarget(uri, null);
    }

    /// <summary>Vínculo a un punto del mapa.</summary>
    /// <param name="point">Punto, en coordenadas del lienzo.</param>
    public static ExportLinkTarget ToPoint(Point point) => new(null, point);

    /// <summary>Destino exportable de un vínculo.</summary>
    /// <param name="link">Vínculo del nodo.</param>
    /// <param name="mapFilePath">Archivo del mapa, para las rutas relativas; <see langword="null"/> si no se ha guardado.</param>
    /// <param name="nodeBounds">Rectángulo con el que se exporta un nodo; <see langword="null"/> si no se exporta.</param>
    /// <returns>
    /// El destino; o <see langword="null"/> si no se puede exportar (esquema no seguro, ejecutable,
    /// ruta relativa de un mapa sin guardar o nodo que no está en lo exportado).
    /// </returns>
    public static ExportLinkTarget? Resolve(LinkRef link, string? mapFilePath, Func<Guid, Rect?> nodeBounds)
    {
        ArgumentNullException.ThrowIfNull(link);
        ArgumentNullException.ThrowIfNull(nodeBounds);
        switch (link.Kind)
        {
            case LinkKind.Url:
                var url = LinkTargets.NormalizeUrl(link.Target);
                return url.Length > 0 && LinkTargets.IsSafeUrl(url) ? ToUri(url) : null;

            case LinkKind.File or LinkKind.Map:
                if (LinkTargets.IsExecutable(link.Target) || LinkTargets.ResolvePath(link.Target, mapFilePath) is not { } path)
                {
                    return null;
                }

                return System.Uri.TryCreate(path, UriKind.Absolute, out var file) && file.IsFile ? ToUri(file.AbsoluteUri) : null;

            case LinkKind.Node:
                return link.TargetNodeId is Guid id && nodeBounds(id) is Rect bounds ? ToPoint(bounds.TopLeft) : null;

            default:
                return null;
        }
    }
}
