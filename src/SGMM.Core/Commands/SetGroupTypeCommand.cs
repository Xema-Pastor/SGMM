using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia el tipo de uno o varios grupos como un único paso de deshacer.
/// </summary>
public sealed class SetGroupTypeCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Group> _groups;
    private readonly string _groupTypeId;
    private string[]? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="groupIds">Grupos.</param>
    /// <param name="groupTypeId">Tipo nuevo, que debe estar en la paleta.</param>
    /// <exception cref="KeyNotFoundException">Si algún grupo o el tipo no existen.</exception>
    /// <exception cref="ArgumentException">Si ningún grupo cambia de tipo.</exception>
    public SetGroupTypeCommand(MindMap map, IEnumerable<Guid> groupIds, string groupTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(groupIds);
        ArgumentNullException.ThrowIfNull(groupTypeId);
        if (map.Palette.FindGroupType(groupTypeId) is null)
        {
            throw new KeyNotFoundException($"La paleta no tiene el tipo de grupo «{groupTypeId}».");
        }

        _groups = [.. groupIds.Distinct().Select(map.GetGroup).Where(g => g.GroupTypeId != groupTypeId)];
        if (_groups.Count == 0)
        {
            throw new ArgumentException("Ningún grupo cambia de tipo.", nameof(groupIds));
        }

        _groupTypeId = groupTypeId;
    }

    /// <inheritdoc />
    public string Description => "Cambiar el tipo de grupo";

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = [.. _groups.Select(g => g.GroupTypeId)];
        foreach (var group in _groups)
        {
            group.GroupTypeId = _groupTypeId;
        }
    }

    /// <inheritdoc />
    public void Undo()
    {
        var previous = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _groups.Count; i++)
        {
            _groups[i].GroupTypeId = previous[i];
        }

        _previous = null;
    }
}
