using System.Globalization;

namespace SGMM.Core.Model;

/// <summary>Destino al que apunta un enlace.</summary>
public enum LinkKind
{
    /// <summary>Dirección web.</summary>
    Url = 0,

    /// <summary>
    /// Archivo o carpeta del sistema de archivos. La ruta de una carpeta termina en un separador
    /// (véase <see cref="LinkTargets.IsFolder"/>), y una ruta relativa se toma desde la carpeta del mapa.
    /// </summary>
    File = 1,

    /// <summary>Otro nodo del mismo mapa.</summary>
    Node = 2,

    /// <summary>Otro mapa (ruta de su archivo).</summary>
    Map = 3,
}

/// <summary>
/// Enlace asociado a un nodo.
/// </summary>
/// <remarks>
/// Los enlaces a nodos (<see cref="LinkKind.Node"/>) nunca quedan rotos: si se borra el nodo de
/// destino, el mapa borra también los enlaces que apuntan a él. Los enlaces externos (URL, archivo,
/// mapa) no se comprueban.
/// </remarks>
public sealed record LinkRef
{
    private LinkRef(LinkKind kind, string target, Guid? targetNodeId, string? label)
    {
        Kind = kind;
        Target = target;
        TargetNodeId = targetNodeId;
        Label = label;
    }

    /// <summary>Clase de destino.</summary>
    public LinkKind Kind { get; }

    /// <summary>Destino del enlace: URL, ruta, o el Id del nodo en formato texto.</summary>
    public string Target { get; }

    /// <summary>Id del nodo de destino si <see cref="Kind"/> es <see cref="LinkKind.Node"/>; si no, <see langword="null"/>.</summary>
    public Guid? TargetNodeId { get; }

    /// <summary>Texto visible opcional.</summary>
    public string? Label { get; }

    /// <summary>Crea un enlace a otro nodo del mismo mapa.</summary>
    /// <param name="nodeId">Id del nodo de destino.</param>
    /// <param name="label">Texto visible opcional.</param>
    public static LinkRef ToNode(Guid nodeId, string? label = null) =>
        new(LinkKind.Node, nodeId.ToString("D", CultureInfo.InvariantCulture), nodeId, label);

    /// <summary>Crea un enlace externo (URL, archivo o mapa).</summary>
    /// <param name="kind">Clase de destino; no puede ser <see cref="LinkKind.Node"/>.</param>
    /// <param name="target">URL o ruta. No puede estar vacío.</param>
    /// <param name="label">Texto visible opcional.</param>
    /// <exception cref="ArgumentException">Si el destino está vacío o la clase es <see cref="LinkKind.Node"/>.</exception>
    public static LinkRef ToExternal(LinkKind kind, string target, string? label = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        if (kind == LinkKind.Node)
        {
            throw new ArgumentException("Para enlazar un nodo use LinkRef.ToNode.", nameof(kind));
        }

        return new LinkRef(kind, target, null, label);
    }
}
