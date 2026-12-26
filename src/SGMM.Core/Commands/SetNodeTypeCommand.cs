using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Asigna un tipo de la paleta a uno o varios nodos como un único paso de deshacer. Los cambios
/// locales de estilo de cada nodo se conservan.
/// </summary>
public sealed class SetNodeTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Node> _nodes;
    private readonly string _nodeTypeId;
    private string[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="nodeTypeId">Id del tipo en la paleta del mapa.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo o el tipo no existen.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo cambia de tipo.</exception>
    public SetNodeTypeCommand(MindMap map, IEnumerable<Guid> nodeIds, string nodeTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(nodeTypeId);
        var nodeType = map.Palette.FindNodeType(nodeTypeId)
            ?? throw new KeyNotFoundException($"La paleta no tiene el tipo de nodo «{nodeTypeId}».");

        _nodes = [.. nodeIds.Distinct().Select(map.GetNode).Where(n => n.NodeTypeId != nodeTypeId)];
        if (_nodes.Count == 0)
        {
            throw new ArgumentException("Ningún nodo cambia de tipo.", nameof(nodeIds));
        }

        _map = map;
        _nodeTypeId = nodeTypeId;
        Description = $"Cambiar el tipo a «{nodeType.Name}»";
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Nodos que cambian.</summary>
    public IEnumerable<Guid> NodeIds => _nodes.Select(n => n.Id);

    /// <summary>Indica si alguno de los nodos indicados cambiaría al tipo pedido.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="nodeTypeId">Id del tipo.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> nodeIds, string nodeTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        return map.Palette.FindNodeType(nodeTypeId) is not null
            && nodeIds.Any(id => map.TryGetNode(id, out var node) && node.NodeTypeId != nodeTypeId);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_map.Palette.FindNodeType(_nodeTypeId) is null)
        {
            throw new InvalidOperationException($"El tipo de nodo «{_nodeTypeId}» ya no está en la paleta.");
        }

        var old = new string[_nodes.Count];
        for (var i = 0; i < _nodes.Count; i++)
        {
            old[i] = _nodes[i].NodeTypeId;
            _nodes[i].NodeTypeId = _nodeTypeId;
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _nodes.Count; i++)
        {
            _nodes[i].NodeTypeId = old[i];
        }

        _old = null;
    }
}
