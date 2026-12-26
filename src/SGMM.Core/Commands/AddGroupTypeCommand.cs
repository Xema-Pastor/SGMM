using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>Añade un tipo de grupo nuevo al final de la paleta del mapa.</summary>
public sealed class AddGroupTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="groupType">Tipo nuevo; su Id no puede estar ya en la paleta.</param>
    /// <exception cref="ArgumentException">Si el Id está vacío o ya existe.</exception>
    public AddGroupTypeCommand(MindMap map, GroupType groupType)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(groupType);
        ArgumentException.ThrowIfNullOrWhiteSpace(groupType.Id, nameof(groupType));
        if (map.Palette.FindGroupType(groupType.Id) is not null)
        {
            throw new ArgumentException($"La paleta ya tiene un tipo de grupo con el Id «{groupType.Id}».", nameof(groupType));
        }

        _map = map;
        GroupType = groupType;
    }

    /// <inheritdoc />
    public string Description => $"Crear el tipo de grupo «{GroupType.Name}»";

    /// <summary>Tipo que se añade.</summary>
    public GroupType GroupType { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _map.Palette.AddGroupType(GroupType);
        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        if (_map.Groups.Any(g => g.GroupTypeId == GroupType.Id))
        {
            throw new InvalidOperationException("Hay grupos que usan el tipo; deshaga antes los cambios posteriores.");
        }

        _map.Palette.RemoveGroupType(GroupType.Id);
        _applied = false;
    }
}
