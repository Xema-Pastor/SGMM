using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Reconecta un nodo (con su subárbol) a otro padre, o lo cambia de posición entre sus hermanos.
/// Su rama pasa a salir del nuevo padre. Si es un nodo libre, se enlaza al padre con una rama nueva.
/// </summary>
/// <remarks>
/// <para>
/// No cambia la posición de ningún nodo en el lienzo; para recolocarlo junto al nuevo padre,
/// combínelo con un <see cref="MoveNodesCommand"/> en una transacción.
/// </para>
/// <para>
/// Si el nodo usa un tipo de nivel («Principal» o «Secundario», véase
/// <see cref="Styles.BuiltInStyleIds.IsLevelNodeType(string?)"/>), pasa al que corresponde a su nuevo
/// nivel: «Principal» si cuelga del nodo central y «Secundario» si no. Los demás tipos se conservan.
/// </para>
/// <para>
/// La rama nueva de un nodo libre toma el tipo de <see cref="MindMap.GetDefaultBranchTypeId"/>. Al
/// deshacer, el nodo vuelve a ser libre en la misma posición de la lista; al rehacer se usa la misma rama.
/// </para>
/// </remarks>
public sealed class ReparentNodeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly int? _requestedIndex;
    private Guid? _oldParentId;
    private int _oldIndex;
    private string? _oldTypeId;
    private Connector? _newBranch;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeId">Nodo que se reconecta (con padre o libre).</param>
    /// <param name="newParentId">Nuevo padre.</param>
    /// <param name="index">Posición entre los nuevos hermanos; <see langword="null"/> para el final.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo o el nuevo padre no existen.</exception>
    /// <exception cref="InvalidOperationException">
    /// Si el nodo es el central, o si el nuevo padre es el propio nodo o uno de sus descendientes (se crearía un ciclo).
    /// </exception>
    public ReparentNodeCommand(MindMap map, Guid nodeId, Guid newParentId, int? index = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        map.GetNode(nodeId);
        map.GetNode(newParentId);
        if (!map.CanReparent(nodeId, newParentId))
        {
            throw new InvalidOperationException(
                "No se puede reconectar: el nodo central no tiene padre y un nodo no se puede colgar de sí mismo ni de sus descendientes.");
        }

        _map = map;
        NodeId = nodeId;
        NewParentId = newParentId;
        _requestedIndex = index;
    }

    /// <inheritdoc />
    public string Description => "Reconectar nodo";

    /// <summary>Nodo que se reconecta.</summary>
    public Guid NodeId { get; }

    /// <summary>Nuevo padre.</summary>
    public Guid NewParentId { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var node = _map.GetNode(NodeId);
        if (node.IsFloating)
        {
            _oldParentId = null;
            _oldIndex = _map.IndexOfFloating(NodeId);
            _newBranch ??= new Connector(Guid.NewGuid(), NewParentId, NodeId, _map.GetDefaultBranchTypeId(NewParentId), isHierarchical: true);
            _map.AttachFloating(NodeId, NewParentId, _requestedIndex, _newBranch);
        }
        else
        {
            var oldParentId = node.ParentId ?? throw new InvalidOperationException("El nodo central no se puede reconectar.");
            _oldIndex = IndexAmongSiblings(oldParentId);
            _oldParentId = oldParentId;
            _map.Reparent(NodeId, NewParentId, _requestedIndex);
        }

        _oldTypeId = node.NodeTypeId;
        if (Styles.BuiltInStyleIds.IsLevelNodeType(node.NodeTypeId))
        {
            node.NodeTypeId = _map.GetDefaultNodeTypeId(NewParentId, NodeKind.Standard);
        }

        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        if (_oldParentId is Guid oldParentId)
        {
            _map.Reparent(NodeId, oldParentId, _oldIndex);
        }
        else
        {
            _map.Detach(NodeId, _oldIndex);
        }

        _map.GetNode(NodeId).NodeTypeId = _oldTypeId!;
        _applied = false;
    }

    private int IndexAmongSiblings(Guid parentId)
    {
        var siblings = _map.GetChildren(parentId);
        for (var i = 0; i < siblings.Count; i++)
        {
            if (siblings[i].Id == NodeId)
            {
                return i;
            }
        }

        throw new InvalidOperationException($"El nodo {NodeId} no está entre los hijos de su padre.");
    }
}
