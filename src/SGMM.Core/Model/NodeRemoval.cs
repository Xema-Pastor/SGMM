namespace SGMM.Core.Model;

/// <summary>
/// Resultado de borrar un nodo: todo lo que salió del mapa. Sirve de base al futuro
/// comando de borrado para poder deshacerlo.
/// </summary>
/// <param name="ParentId">Padre del nodo borrado.</param>
/// <param name="IndexInParent">Posición que ocupaba entre los hijos de su padre.</param>
/// <param name="Nodes">Nodos borrados, en preorden (el primero es el nodo pedido).</param>
/// <param name="Connectors">Conectores borrados (jerárquicos y libres).</param>
/// <param name="RemovedGroups">Grupos eliminados por quedarse vacíos.</param>
/// <param name="ShrunkGroupIds">Grupos que perdieron miembros pero siguen existiendo.</param>
public sealed record NodeRemoval(
    Guid ParentId,
    int IndexInParent,
    IReadOnlyList<Node> Nodes,
    IReadOnlyList<Connector> Connectors,
    IReadOnlyList<Group> RemovedGroups,
    IReadOnlyList<Guid> ShrunkGroupIds);
