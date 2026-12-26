using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Agrupa nodos y grupos en un grupo nuevo, como un único paso de deshacer.
/// </summary>
/// <remarks>
/// <para>
/// Un nodo solo puede estar en un grupo: los grupos indicados y los grupos a los que pertenece algún
/// nodo indicado se funden en el nuevo y desaparecen. El grupo nuevo tiene primero los miembros de
/// esos grupos, en orden, y después los demás nodos.
/// </para>
/// <para>
/// El grupo nuevo toma el tipo y el título del primer grupo fundido (en el orden del mapa) y ocupa su
/// lugar en la lista de grupos; si no se funde ninguno, usa el tipo predeterminado, sin título, y va
/// al final. Al deshacer, los grupos fundidos vuelven tal como estaban; al rehacer se usa el mismo
/// grupo nuevo, con el mismo Id.
/// </para>
/// </remarks>
public sealed class GroupNodesCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Group> _merged;
    private readonly IReadOnlyList<Guid> _members;
    private readonly List<(Group Group, int Index)> _removed = [];
    private Group? _group;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos que se agrupan.</param>
    /// <param name="groupIds">Grupos que se funden en el nuevo; <see langword="null"/> si no hay.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo o grupo no existe.</exception>
    /// <exception cref="ArgumentException">
    /// Si no hay nada que agrupar, o si todo lo indicado ya forma exactamente un grupo.
    /// </exception>
    public GroupNodesCommand(MindMap map, IEnumerable<Guid> nodeIds, IEnumerable<Guid>? groupIds = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        var (merged, members) = Plan(map, nodeIds, groupIds ?? [], throwIfMissing: true);
        if (members.Count == 0)
        {
            throw new ArgumentException("No hay ningún nodo que agrupar.", nameof(nodeIds));
        }

        if (merged.Count == 1 && merged[0].MemberIds.Count == members.Count)
        {
            throw new ArgumentException("Los nodos indicados ya forman un grupo.", nameof(nodeIds));
        }

        _map = map;
        _merged = merged;
        _members = members;
    }

    /// <inheritdoc />
    public string Description => "Agrupar";

    /// <summary>Grupo creado; <see langword="null"/> hasta la primera ejecución.</summary>
    public Group? CreatedGroup => _group;

    /// <summary>Miembros del grupo nuevo, en orden.</summary>
    public IReadOnlyList<Guid> MemberIds => _members;

    /// <summary>Indica si se puede agrupar lo indicado (véase el constructor).</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; se ignoran los que no existen.</param>
    /// <param name="groupIds">Grupos; se ignoran los que no existen.</param>
    public static bool CanGroup(MindMap map, IEnumerable<Guid> nodeIds, IEnumerable<Guid>? groupIds = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        var (merged, members) = Plan(map, nodeIds, groupIds ?? [], throwIfMissing: false);
        return members.Count > 0 && !(merged.Count == 1 && merged[0].MemberIds.Count == members.Count);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        // De atrás hacia delante, para que cada posición guardada sea la que tenía en la lista.
        foreach (var group in _merged.OrderByDescending(g => _map.IndexOfGroup(g)))
        {
            _removed.Add((group, _map.RemoveGroup(group)));
        }

        if (_group is null)
        {
            var first = _merged.Count > 0 ? _merged[0] : null;
            var group = _map.CreateGroup(_members, first?.GroupTypeId ?? BuiltInStyleIds.DefaultGroup);
            group.Title = first?.Title ?? string.Empty;
            _group = group;
        }

        var index = _removed.Count > 0 ? _removed.Min(r => r.Index) : _map.Groups.Count;
        _map.InsertGroup(index, _group);
        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied || _group is null)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        _map.RemoveGroup(_group);

        // En orden ascendente de posición: cada grupo vuelve a la que tenía.
        foreach (var (group, index) in _removed.OrderBy(r => r.Index))
        {
            _map.InsertGroup(index, group);
        }

        _removed.Clear();
        _applied = false;
    }

    private static (List<Group> Merged, List<Guid> Members) Plan(
        MindMap map, IEnumerable<Guid> nodeIds, IEnumerable<Guid> groupIds, bool throwIfMissing)
    {
        var mergedSet = new HashSet<Group>();
        foreach (var groupId in groupIds)
        {
            if (map.ContainsGroup(groupId))
            {
                mergedSet.Add(map.GetGroup(groupId));
            }
            else if (throwIfMissing)
            {
                throw new KeyNotFoundException($"El mapa no contiene el grupo {groupId}.");
            }
        }

        var loose = new List<Guid>();
        foreach (var nodeId in nodeIds)
        {
            if (!map.ContainsNode(nodeId))
            {
                if (throwIfMissing)
                {
                    throw new KeyNotFoundException($"El mapa no contiene el nodo {nodeId}.");
                }

                continue;
            }

            if (map.GetGroupOf(nodeId) is { } group)
            {
                mergedSet.Add(group);
            }
            else if (!loose.Contains(nodeId))
            {
                loose.Add(nodeId);
            }
        }

        // En el orden de la lista de grupos del mapa.
        var merged = map.Groups.Where(mergedSet.Contains).ToList();
        var members = merged.SelectMany(g => g.MemberIds).Concat(loose).ToList();
        return (merged, members);
    }
}
