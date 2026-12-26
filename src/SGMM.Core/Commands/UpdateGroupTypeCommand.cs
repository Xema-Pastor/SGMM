using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Sustituye un tipo de grupo de la paleta por una versión nueva (con el mismo Id). Todos los grupos
/// que lo usan cambian de aspecto.
/// </summary>
public sealed class UpdateGroupTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private GroupType? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="groupType">Nueva versión del tipo; su Id debe estar en la paleta.</param>
    /// <exception cref="KeyNotFoundException">Si el tipo no está en la paleta.</exception>
    public UpdateGroupTypeCommand(MindMap map, GroupType groupType)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(groupType);
        if (map.Palette.FindGroupType(groupType.Id) is null)
        {
            throw new KeyNotFoundException($"La paleta no tiene el tipo de grupo «{groupType.Id}».");
        }

        _map = map;
        GroupType = groupType;
    }

    /// <inheritdoc />
    public string Description => $"Modificar el tipo de grupo «{GroupType.Name}»";

    /// <summary>Nueva versión del tipo.</summary>
    public GroupType GroupType { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = _map.Palette.ReplaceGroupType(GroupType);
    }

    /// <inheritdoc />
    public void Undo()
    {
        var previous = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Palette.ReplaceGroupType(previous);
        _previous = null;
    }
}
