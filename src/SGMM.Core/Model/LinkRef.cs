namespace SGMM.Core.Model;

/// <summary>Destino al que apunta un enlace.</summary>
public enum LinkKind
{
    /// <summary>Dirección web.</summary>
    Url = 0,

    /// <summary>Archivo o carpeta del sistema de archivos.</summary>
    File = 1,

    /// <summary>Otro nodo del mismo mapa (<see cref="LinkRef.Target"/> es su Id).</summary>
    Node = 2,

    /// <summary>Otro mapa (ruta de su archivo).</summary>
    Map = 3,
}

/// <summary>
/// Enlace asociado a un nodo. Es una referencia: puede quedar rota si su destino desaparece.
/// </summary>
public sealed record LinkRef
{
    /// <summary>Crea un enlace.</summary>
    /// <param name="kind">Clase de destino.</param>
    /// <param name="target">Destino (URL, ruta o Id de nodo). No puede estar vacío.</param>
    /// <param name="label">Texto visible opcional.</param>
    /// <exception cref="ArgumentException">Si <paramref name="target"/> está vacío.</exception>
    public LinkRef(LinkKind kind, string target, string? label = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        Kind = kind;
        Target = target;
        Label = label;
    }

    /// <summary>Clase de destino.</summary>
    public LinkKind Kind { get; }

    /// <summary>Destino del enlace.</summary>
    public string Target { get; }

    /// <summary>Texto visible opcional.</summary>
    public string? Label { get; }
}
