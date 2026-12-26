using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Quita nodos de su grupo como un único paso de deshacer. El grupo que se queda sin miembros desaparece.
/// </summary>
/// <remarks>Se ignoran los nodos que no están en ningún grupo.</remarks>
public sealed class RemoveFromGroupCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Guid> _nodeIds;
    private readonly List<(Group Group, Guid[] MembersBefore)> _shrunk = [];
    private readonly List<(Group Group, int Index)> _removed = [];
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo está en un grupo.</exception>
    public RemoveFromGroupCommand(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        _map = map;
        var ids = nodeIds.Distinct().ToList();
        foreach (var id in ids)
        {
            map.GetNode(id);
        }

        _nodeIds = [.. ids.Where(id => map.GetGroupOf(id) is not null)];
        if (_nodeIds.Count == 0)
        {
            throw new ArgumentException("Ninguno de los nodos está en un grupo.", nameof(nodeIds));
        }
    }

    /// <inheritdoc />
    public string Description => "Quitar del grupo";

    /// <summary>Indica si alguno de los nodos está en un grupo.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; se ignoran los que no existen.</param>
    public static bool CanRemove(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        return nodeIds.Any(id => map.ContainsNode(id) && map.GetGroupOf(id) is not null);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var affected = _nodeIds.Select(id => _map.GetGroupOf(id)!).Distinct()
            .OrderByDescending(g => _map.IndexOfGroup(g)).ToList();
        foreach (var group in affected)
        {
            var remaining = group.MemberIds.Where(id => !_nodeIds.Contains(id)).ToList();
            if (remaining.Count == 0)
            {
                _removed.Add((group, _map.RemoveGroup(group)));
            }
            else
            {
                _shrunk.Add((group, [.. group.MemberIds]));
                _map.SetGroupMembers(group, remaining);
            }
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

        foreach (var (group, membersBefore) in _shrunk)
        {
            _map.SetGroupMembers(group, membersBefore);
        }

        foreach (var (group, index) in _removed.OrderBy(r => r.Index))
        {
            _map.InsertGroup(index, group);
        }

        _shrunk.Clear();
        _removed.Clear();
        _applied = false;
    }
}
