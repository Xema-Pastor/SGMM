using SGMM.Core.Geometry;
using SGMM.Core.Styles;
using SGMM.Core.Templates;

namespace SGMM.Core.Model;

/// <summary>
/// Descripción completa e inmutable de un mapa: lo que hace falta para reconstruirlo con
/// <see cref="MindMap.Restore(MapSnapshot, ICollection{string}?)"/> y lo que devuelve
/// <see cref="MindMap.ToSnapshot"/>.
/// </summary>
/// <remarks>
/// Es la vía pública para guardar y abrir mapas (por ejemplo, desde Persistence) sin exponer las
/// operaciones internas que modifican el modelo. Los nodos forman un árbol anidado a partir de
/// <see cref="Root"/>, de modo que la jerarquía no puede tener ciclos.
/// </remarks>
public sealed record MapSnapshot
{
    /// <summary>Identificador del mapa.</summary>
    public required Guid Id { get; init; }

    /// <summary>Título del mapa.</summary>
    public required string Title { get; init; }

    /// <summary>Autor y fechas.</summary>
    public required MapMetadata Metadata { get; init; }

    /// <summary>Ajustes generales.</summary>
    public GeneralSettings Settings { get; init; } = new();

    /// <summary>Disposición del mapa y separación entre nodos.</summary>
    public LayoutSettings Layout { get; init; } = new();

    /// <summary>Estilos de nodo de la paleta, en orden.</summary>
    public IReadOnlyList<NodeType> NodeTypes { get; init; } = [];

    /// <summary>Estilos de conector de la paleta, en orden.</summary>
    public IReadOnlyList<ConnectorType> ConnectorTypes { get; init; } = [];

    /// <summary>Estilos de grupo de la paleta, en orden.</summary>
    public IReadOnlyList<GroupType> GroupTypes { get; init; } = [];

    /// <summary>Nodo central, con todo el árbol colgando de él.</summary>
    public required NodeSnapshot Root { get; init; }

    /// <summary>Nodos libres, en orden, cada uno con su subárbol. No tienen rama.</summary>
    public IReadOnlyList<NodeSnapshot> FloatingNodes { get; init; } = [];

    /// <summary>Conexiones libres (no jerárquicas), en orden.</summary>
    public IReadOnlyList<ConnectorSnapshot> FreeConnectors { get; init; } = [];

    /// <summary>Grupos, en orden.</summary>
    public IReadOnlyList<GroupSnapshot> Groups { get; init; } = [];

    /// <summary>Plantillas de nodo, en orden.</summary>
    public IReadOnlyList<NodeTemplate> NodeTemplates { get; init; } = [];
}

/// <summary>Descripción de un nodo y de su subárbol.</summary>
public sealed record NodeSnapshot
{
    /// <summary>Identificador del nodo.</summary>
    public required Guid Id { get; init; }

    /// <summary>Clase de nodo.</summary>
    public NodeKind Kind { get; init; } = NodeKind.Standard;

    /// <summary>Texto.</summary>
    public required string Text { get; init; }

    /// <summary>Posición de la esquina superior izquierda.</summary>
    public Point2D Position { get; init; }

    /// <summary>Tamaño.</summary>
    public NodeSize Size { get; init; } = NodeSize.Auto;

    /// <summary>Id de su estilo en la paleta.</summary>
    public required string NodeTypeId { get; init; }

    /// <summary>Cambios locales de estilo.</summary>
    public NodeStyleOverride? StyleOverride { get; init; }

    /// <summary>Enlaces, en orden.</summary>
    public IReadOnlyList<LinkRef> Links { get; init; } = [];

    /// <summary>Icono asociado.</summary>
    public IconRef? Icon { get; init; }

    /// <summary>Imagen.</summary>
    public NodeImage? Image { get; init; }

    /// <summary>Si los descendientes están ocultos.</summary>
    public bool IsCollapsed { get; init; }

    /// <summary>Disposición propia de sus descendientes; <see langword="null"/> si siguen la de su padre.</summary>
    public LayoutKind? BranchLayout { get; init; }

    /// <summary>Notas.</summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Rama (conector jerárquico) que une el nodo con su padre. Es obligatoria en todos los nodos
    /// salvo en el central y en los nodos libres, que no tienen.
    /// </summary>
    public BranchSnapshot? Branch { get; init; }

    /// <summary>Hijos, en orden.</summary>
    public IReadOnlyList<NodeSnapshot> Children { get; init; } = [];
}

/// <summary>Descripción de una rama: el conector jerárquico entre un nodo y su padre.</summary>
public sealed record BranchSnapshot
{
    /// <summary>Identificador del conector.</summary>
    public required Guid Id { get; init; }

    /// <summary>Id de su estilo en la paleta.</summary>
    public required string ConnectorTypeId { get; init; }

    /// <summary>Etiqueta opcional.</summary>
    public string? Label { get; init; }

    /// <summary>Cambios locales de estilo.</summary>
    public ConnectorStyleOverride? StyleOverride { get; init; }

    /// <summary>Puntos de control, en orden.</summary>
    public IReadOnlyList<Point2D> ControlPoints { get; init; } = [];
}

/// <summary>Descripción de una conexión libre entre dos nodos.</summary>
public sealed record ConnectorSnapshot
{
    /// <summary>Identificador del conector.</summary>
    public required Guid Id { get; init; }

    /// <summary>Nodo de origen.</summary>
    public required Guid SourceId { get; init; }

    /// <summary>Nodo de destino.</summary>
    public required Guid TargetId { get; init; }

    /// <summary>Id de su estilo en la paleta.</summary>
    public required string ConnectorTypeId { get; init; }

    /// <summary>Etiqueta opcional.</summary>
    public string? Label { get; init; }

    /// <summary>Cambios locales de estilo.</summary>
    public ConnectorStyleOverride? StyleOverride { get; init; }

    /// <summary>Puntos de control, en orden.</summary>
    public IReadOnlyList<Point2D> ControlPoints { get; init; } = [];
}

/// <summary>Descripción de un grupo.</summary>
public sealed record GroupSnapshot
{
    /// <summary>Identificador del grupo.</summary>
    public required Guid Id { get; init; }

    /// <summary>Nodos miembros, en orden.</summary>
    public required IReadOnlyList<Guid> MemberIds { get; init; }

    /// <summary>Id de su estilo en la paleta.</summary>
    public required string GroupTypeId { get; init; }

    /// <summary>Título visible del grupo; vacío si no tiene.</summary>
    public string Title { get; init; } = string.Empty;
}
