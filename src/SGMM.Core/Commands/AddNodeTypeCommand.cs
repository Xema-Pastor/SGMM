using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>Añade un tipo de nodo nuevo al final de la paleta del mapa.</summary>
public sealed class AddNodeTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeType">Tipo nuevo; su Id no puede estar ya en la paleta.</param>
    /// <exception cref="ArgumentException">Si el Id está vacío o ya existe.</exception>
    public AddNodeTypeCommand(MindMap map, NodeType nodeType)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeType);
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeType.Id, nameof(nodeType));
        if (map.Palette.FindNodeType(nodeType.Id) is not null)
        {
            throw new ArgumentException($"La paleta ya tiene un tipo de nodo con el Id «{nodeType.Id}».", nameof(nodeType));
        }

        _map = map;
        NodeType = nodeType;
    }

    /// <inheritdoc />
    public string Description => $"Crear el tipo de nodo «{NodeType.Name}»";

    /// <summary>Tipo que se añade.</summary>
    public NodeType NodeType { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _map.Palette.AddNodeType(NodeType);
        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        if (_map.CountNodesOfType(NodeType.Id) > 0)
        {
            throw new InvalidOperationException("Hay nodos que usan el tipo; deshaga antes los cambios posteriores.");
        }

        _map.Palette.RemoveNodeType(NodeType.Id);
        _applied = false;
    }
}
