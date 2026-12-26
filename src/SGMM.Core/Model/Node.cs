using System.Collections.ObjectModel;
using SGMM.Core.Geometry;
using SGMM.Core.Styles;

namespace SGMM.Core.Model;

/// <summary>
/// Nodo de un mapa mental.
/// </summary>
/// <remarks>
/// Las propiedades son de solo lectura desde fuera de Core: el estado solo cambia mediante
/// comandos de dominio, para que todo cambio se pueda deshacer. La estructura (padre e hijos)
/// la mantiene <see cref="MindMap"/>.
/// </remarks>
public sealed class Node
{
    private readonly List<LinkRef> _links = [];

    internal Node(Guid id, NodeKind kind, string text, string nodeTypeId)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeTypeId);
        Id = id;
        Kind = kind;
        Text = text;
        NodeTypeId = nodeTypeId;
        Links = new ReadOnlyCollection<LinkRef>(_links);
    }

    /// <summary>Identificador único.</summary>
    public Guid Id { get; }

    /// <summary>Id del nodo padre; <see langword="null"/> en el nodo central y en los nodos libres.</summary>
    public Guid? ParentId { get; internal set; }

    /// <summary>Indica si es el nodo central del mapa.</summary>
    public bool IsRoot { get; internal init; }

    /// <summary>
    /// Indica si es un nodo libre: no es el central y no cuelga de ningún nodo (no tiene rama). Puede
    /// tener hijos.
    /// </summary>
    public bool IsFloating => ParentId is null && !IsRoot;

    /// <summary>Clase de nodo.</summary>
    public NodeKind Kind { get; internal set; }

    /// <summary>Texto del nodo.</summary>
    public string Text { get; internal set; }

    /// <summary>Posición de la esquina superior izquierda en el lienzo.</summary>
    public Point2D Position { get; internal set; }

    /// <summary>Tamaño: automático o fijo.</summary>
    public NodeSize Size { get; internal set; } = NodeSize.Auto;

    /// <summary>Id de su estilo (<see cref="NodeType"/>) en la paleta del mapa.</summary>
    public string NodeTypeId { get; internal set; }

    /// <summary>Cambios locales sobre su estilo; <see langword="null"/> si usa el estilo tal cual.</summary>
    public NodeStyleOverride? StyleOverride { get; internal set; }

    /// <summary>Enlaces asociados.</summary>
    public IReadOnlyList<LinkRef> Links { get; }

    /// <summary>Icono asociado opcional, que da significado al nodo.</summary>
    public IconRef? Icon { get; internal set; }

    /// <summary>Imagen opcional, que se dibuja encima del texto.</summary>
    public NodeImage? Image { get; internal set; }

    /// <summary>Si los descendientes están ocultos.</summary>
    public bool IsCollapsed { get; internal set; }

    /// <summary>
    /// Disposición propia de los descendientes de este nodo; <see langword="null"/> si siguen la de su
    /// padre (y, al final, la del mapa). El nodo central nunca la tiene: su disposición es la del mapa.
    /// </summary>
    public LayoutKind? BranchLayout { get; internal set; }

    /// <summary>Notas del nodo. Reservado para una versión futura.</summary>
    public string? Notes { get; internal set; }

    /// <summary>Lista modificable de enlaces, solo para comandos de Core.</summary>
    internal List<LinkRef> LinkList => _links;
}
