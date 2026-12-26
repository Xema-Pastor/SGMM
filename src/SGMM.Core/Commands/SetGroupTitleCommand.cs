using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia el título de un grupo. Un título vacío (o solo con espacios) quita el título.
/// </summary>
public sealed class SetGroupTitleCommand : IUndoableCommand
{
    private readonly Group _group;
    private readonly string _title;
    private string? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="groupId">Grupo.</param>
    /// <param name="title">Título nuevo; se quitan los espacios de los extremos.</param>
    /// <exception cref="KeyNotFoundException">Si el grupo no existe.</exception>
    /// <exception cref="ArgumentException">Si el título no cambia.</exception>
    public SetGroupTitleCommand(MindMap map, Guid groupId, string title)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(title);
        _group = map.GetGroup(groupId);
        _title = title.Trim();
        if (_title == _group.Title)
        {
            throw new ArgumentException("El título no cambia.", nameof(title));
        }
    }

    /// <inheritdoc />
    public string Description => _title.Length == 0 ? "Quitar el título del grupo" : "Cambiar el título del grupo";

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = _group.Title;
        _group.Title = _title;
    }

    /// <inheritdoc />
    public void Undo()
    {
        _group.Title = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        _previous = null;
    }
}
