using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Desenlaza uno o varios nodos de su padre como un único paso de deshacer: cada uno pasa a ser un
/// nodo libre, con su subárbol, en el mismo sitio del lienzo, y su rama desaparece.
/// </summary>
/// <remarks>
/// <para>
/// Se ignoran el nodo central, los nodos que ya son libres y los que tienen un antepasado entre los
/// indicados (se desenlazan con él). Si un nodo usa un tipo de nivel («Principal» o «Secundario»),
/// pasa a «Principal», el de los nodos libres; los demás tipos se conservan.
/// </para>
/// <para>Al deshacer, cada nodo vuelve a su padre, en la misma posición, con la misma rama.</para>
/// </remarks>
public sealed class DetachNodesCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Guid> _nodeIds;
    private readonly List<(Guid NodeId, Guid ParentId, int Index, Connector Branch, int ConnectorIndex, string TypeId)> _undo = [];
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo se puede desenlazar.</exception>
    public DetachNodesCommand(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        _map = map;
        _nodeIds = Targets(map, nodeIds, throwIfMissing: true);
        if (_nodeIds.Count == 0)
        {
            throw new ArgumentException("Ningún nodo se puede desenlazar: el central y los nodos libres no tienen padre.", nameof(nodeIds));
        }
    }

    /// <inheritdoc />
    public string Description => _nodeIds.Count == 1 ? "Desenlazar nodo" : "Desenlazar nodos";

    /// <summary>Nodos que se desenlazan.</summary>
    public IReadOnlyList<Guid> NodeIds => _nodeIds;

    /// <summary>Indica si alguno de los nodos indicados se puede desenlazar.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; se ignoran los que no existen.</param>
    public static bool CanDetach(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        return Targets(map, nodeIds, throwIfMissing: false).Count > 0;
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        foreach (var id in _nodeIds)
        {
            var node = _map.GetNode(id);
            var typeId = node.NodeTypeId;
            var (parentId, index, branch, connectorIndex) = _map.Detach(id);
            if (BuiltInStyleIds.IsLevelNodeType(typeId))
            {
                node.NodeTypeId = MindMap.GetDefaultFloatingNodeTypeId(NodeKind.Standard);
            }

            _undo.Add((id, parentId, index, branch, connectorIndex, typeId));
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

        // En orden inverso: cada nodo vuelve al mapa tal como lo dejó el siguiente.
        for (var i = _undo.Count - 1; i >= 0; i--)
        {
            var (nodeId, parentId, index, branch, connectorIndex, typeId) = _undo[i];
            _map.AttachFloating(nodeId, parentId, index, branch, connectorIndex);
            _map.GetNode(nodeId).NodeTypeId = typeId;
        }

        _undo.Clear();
        _applied = false;
    }

    private static List<Guid> Targets(MindMap map, IEnumerable<Guid> nodeIds, bool throwIfMissing)
    {
        var candidates = new List<Guid>();
        foreach (var id in nodeIds)
        {
            if (map.TryGetNode(id, out var node))
            {
                if (node.ParentId is not null && !candidates.Contains(id))
                {
                    candidates.Add(id);
                }
            }
            else if (throwIfMissing)
            {
                throw new KeyNotFoundException($"El mapa no contiene el nodo {id}.");
            }
        }

        // Si un antepasado también se desenlaza, el nodo va con él.
        return [.. candidates.Where(id => !candidates.Any(other => other != id && map.IsDescendantOf(id, other)))];
    }
}
