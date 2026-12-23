using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>Cambia el texto de un nodo.</summary>
public sealed class SetNodeTextCommand : IUndoableCommand
{
    private readonly Node _node;
    private readonly string _newText;
    private string? _oldText;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeId">Nodo.</param>
    /// <param name="text">Nuevo texto.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public SetNodeTextCommand(MindMap map, Guid nodeId, string text)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(text);
        _node = map.GetNode(nodeId);
        _newText = text;
    }

    /// <inheritdoc />
    public string Description => "Editar texto";

    /// <summary>Nodo que cambia.</summary>
    public Guid NodeId => _node.Id;

    /// <inheritdoc />
    public void Execute()
    {
        _oldText = _node.Text;
        _node.Text = _newText;
    }

    /// <inheritdoc />
    public void Undo()
    {
        _node.Text = _oldText ?? throw new InvalidOperationException("El comando no está aplicado.");
        _oldText = null;
    }
}
