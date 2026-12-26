namespace SGMM.Core.Model;

/// <summary>
/// Resultado de borrar un nodo: todo lo que salió del mapa. El comando de borrado lo usa para
/// deshacer y dejar el mapa exactamente como estaba.
/// </summary>
/// <param name="ParentId">Padre del nodo borrado; <see langword="null"/> si era un nodo libre.</param>
/// <param name="IndexInParent">Posición que ocupaba entre los hijos de su padre o, si era libre, entre los nodos libres.</param>
/// <param name="Nodes">Nodos borrados, en preorden (el primero es el nodo pedido).</param>
/// <param name="Connectors">Conectores borrados (ramas y conexiones libres), en el orden que tenían en el mapa.</param>
/// <param name="RemovedGroups">Grupos eliminados por quedarse vacíos.</param>
/// <param name="ShrunkGroupIds">Grupos que perdieron miembros pero siguen existiendo.</param>
/// <param name="RemovedLinks">Enlaces de nodos que siguen en el mapa y que apuntaban a nodos borrados.</param>
public sealed record NodeRemoval(
    Guid? ParentId,
    int IndexInParent,
    IReadOnlyList<Node> Nodes,
    IReadOnlyList<Connector> Connectors,
    IReadOnlyList<Group> RemovedGroups,
    IReadOnlyList<Guid> ShrunkGroupIds,
    IReadOnlyList<RemovedLink> RemovedLinks)
{
    /// <summary>Posición que ocupaba cada conector de <see cref="Connectors"/> en la lista del mapa, en orden ascendente.</summary>
    internal IReadOnlyList<int> ConnectorIndices { get; init; } = [];

    /// <summary>Posición que ocupaba cada grupo de <see cref="RemovedGroups"/> en la lista del mapa, en orden ascendente.</summary>
    internal IReadOnlyList<int> RemovedGroupIndices { get; init; } = [];

    /// <summary>
    /// Grupos que perdieron miembros (los eliminados y los que siguen existiendo), con la lista de
    /// miembros que tenían antes del borrado.
    /// </summary>
    internal IReadOnlyList<(Group Group, Guid[] MembersBefore)> GroupMembersBefore { get; init; } = [];
}

/// <summary>Enlace borrado de un nodo que sigue en el mapa.</summary>
/// <param name="OwnerNodeId">Nodo que tenía el enlace.</param>
/// <param name="Index">Posición que ocupaba en su lista de enlaces.</param>
/// <param name="Link">El enlace borrado.</param>
public sealed record RemovedLink(Guid OwnerNodeId, int Index, LinkRef Link);
