using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>Cambia el texto de un nodo.</summary>
/// <remarks>
/// Si el nodo es el central, el título del mapa (<see cref="MindMap.Title"/>) pasa a ser el nuevo texto.
/// </remarks>
public sealed class SetNodeTextCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly Node _node;
    private readonly string _newText;
    private string? _oldText;
    private string? _oldTitle;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeId">Nodo.</param>
    /// <param name="text">Nuevo texto.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public SetNodeTextCommand(MindMap map, Guid nodeId, string text)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(text);
        _map = map;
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
        if (_oldText is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _oldText = _node.Text;
        _node.Text = _newText;
        if (_node.IsRoot)
        {
            _oldTitle = _map.Title;
            _map.Title = _newText;
        }
    }

    /// <inheritdoc />
    public void Undo()
    {
        _node.Text = _oldText ?? throw new InvalidOperationException("El comando no está aplicado.");
        if (_oldTitle is not null)
        {
            _map.Title = _oldTitle;
        }

        _oldText = null;
        _oldTitle = null;
    }
}
