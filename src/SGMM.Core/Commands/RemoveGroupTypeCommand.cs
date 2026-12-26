using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Borra un tipo de grupo de la paleta. Los grupos que lo usaban pasan al tipo predeterminado. El tipo
/// predeterminado (<see cref="BuiltInStyleIds.DefaultGroup"/>) no se puede borrar.
/// </summary>
public sealed class RemoveGroupTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private GroupType? _removed;
    private int _index;
    private Group[] _reassigned = [];

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="groupTypeId">Tipo que se borra.</param>
    /// <exception cref="KeyNotFoundException">Si el tipo no está en la paleta.</exception>
    /// <exception cref="InvalidOperationException">Si es el tipo predeterminado.</exception>
    public RemoveGroupTypeCommand(MindMap map, string groupTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(groupTypeId);
        if (groupTypeId == BuiltInStyleIds.DefaultGroup)
        {
            throw new InvalidOperationException($"El tipo de grupo integrado «{groupTypeId}» no se puede borrar.");
        }

        var groupType = map.Palette.FindGroupType(groupTypeId)
            ?? throw new KeyNotFoundException($"La paleta no tiene el tipo de grupo «{groupTypeId}».");
        _map = map;
        GroupTypeId = groupTypeId;
        Description = $"Borrar el tipo de grupo «{groupType.Name}»";
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Tipo que se borra.</summary>
    public string GroupTypeId { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_removed is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var (removed, index) = _map.Palette.RemoveGroupType(GroupTypeId);
        _reassigned = [.. _map.Groups.Where(g => g.GroupTypeId == GroupTypeId)];
        foreach (var group in _reassigned)
        {
            group.GroupTypeId = BuiltInStyleIds.DefaultGroup;
        }

        _removed = removed;
        _index = index;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var removed = _removed ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Palette.InsertGroupType(_index, removed);
        foreach (var group in _reassigned)
        {
            group.GroupTypeId = GroupTypeId;
        }

        _reassigned = [];
        _removed = null;
    }
}
