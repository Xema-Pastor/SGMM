using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Desagrupa uno o varios grupos como un único paso de deshacer: los grupos desaparecen y sus nodos
/// se quedan donde estaban, sin grupo.
/// </summary>
/// <remarks>Al deshacer, cada grupo vuelve a su posición con los mismos miembros, tipo y título.</remarks>
public sealed class UngroupCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Group> _groups;
    private readonly List<(Group Group, int Index)> _removed = [];
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="groupIds">Grupos que se deshacen; al menos uno.</param>
    /// <exception cref="KeyNotFoundException">Si algún grupo no existe.</exception>
    /// <exception cref="ArgumentException">Si no se indica ningún grupo.</exception>
    public UngroupCommand(MindMap map, IEnumerable<Guid> groupIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(groupIds);
        _map = map;
        _groups = [.. groupIds.Distinct().Select(map.GetGroup)];
        if (_groups.Count == 0)
        {
            throw new ArgumentException("No se ha indicado ningún grupo.", nameof(groupIds));
        }
    }

    /// <inheritdoc />
    public string Description => _groups.Count == 1 ? "Desagrupar" : "Desagrupar grupos";

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        foreach (var group in _groups.OrderByDescending(g => _map.IndexOfGroup(g)))
        {
            _removed.Add((group, _map.RemoveGroup(group)));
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

        foreach (var (group, index) in _removed.OrderBy(r => r.Index))
        {
            _map.InsertGroup(index, group);
        }

        _removed.Clear();
        _applied = false;
    }
}
