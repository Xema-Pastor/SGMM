namespace SGMM.Core.Model;

/// <summary>
/// Resultado de borrar un nodo: todo lo que salió del mapa. Sirve de base al futuro
/// comando de borrado para poder deshacerlo.
/// </summary>
/// <param name="ParentId">Padre del nodo borrado.</param>
/// <param name="IndexInParent">Posición que ocupaba entre los hijos de su padre.</param>
/// <param name="Nodes">Nodos borrados, en preorden (el primero es el nodo pedido).</param>
/// <param name="Connectors">Conectores borrados (ramas y conexiones libres).</param>
/// <param name="RemovedGroups">Grupos eliminados por quedarse vacíos.</param>
/// <param name="ShrunkGroupIds">Grupos que perdieron miembros pero siguen existiendo.</param>
/// <param name="RemovedLinks">Enlaces de nodos que siguen en el mapa y que apuntaban a nodos borrados.</param>
public sealed record NodeRemoval(
    Guid ParentId,
    int IndexInParent,
    IReadOnlyList<Node> Nodes,
    IReadOnlyList<Connector> Connectors,
    IReadOnlyList<Group> RemovedGroups,
    IReadOnlyList<Guid> ShrunkGroupIds,
    IReadOnlyList<RemovedLink> RemovedLinks);

/// <summary>Enlace borrado de un nodo que sigue en el mapa.</summary>
/// <param name="OwnerNodeId">Nodo que tenía el enlace.</param>
/// <param name="Index">Posición que ocupaba en su lista de enlaces.</param>
/// <param name="Link">El enlace borrado.</param>
public sealed record RemovedLink(Guid OwnerNodeId, int Index, LinkRef Link);
