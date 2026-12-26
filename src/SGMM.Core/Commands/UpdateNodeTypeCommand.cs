using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Sustituye un tipo de nodo de la paleta por una versión nueva (con el mismo Id). Todos los nodos
/// que lo usan cambian de aspecto.
/// </summary>
public sealed class UpdateNodeTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private NodeType? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeType">Nueva versión del tipo; su Id debe estar en la paleta.</param>
    /// <exception cref="KeyNotFoundException">Si el tipo no está en la paleta.</exception>
    public UpdateNodeTypeCommand(MindMap map, NodeType nodeType)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeType);
        if (map.Palette.FindNodeType(nodeType.Id) is null)
        {
            throw new KeyNotFoundException($"La paleta no tiene el tipo de nodo «{nodeType.Id}».");
        }

        _map = map;
        NodeType = nodeType;
    }

    /// <inheritdoc />
    public string Description => $"Modificar el tipo de nodo «{NodeType.Name}»";

    /// <summary>Nueva versión del tipo.</summary>
    public NodeType NodeType { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = _map.Palette.ReplaceNodeType(NodeType);
    }

    /// <inheritdoc />
    public void Undo()
    {
        var previous = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Palette.ReplaceNodeType(previous);
        _previous = null;
    }
}
