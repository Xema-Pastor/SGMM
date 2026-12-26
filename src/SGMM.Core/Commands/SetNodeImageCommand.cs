using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Pone, cambia, redimensiona o quita la imagen (<see cref="NodeImage"/>) de uno o varios nodos como un
/// único paso de deshacer.
/// </summary>
/// <remarks>
/// El cambio se expresa como una función que recibe la imagen actual de cada nodo y devuelve la nueva;
/// así, por ejemplo, redimensionar varios nodos conserva la imagen y la proporción de cada uno. Los
/// nodos que no cambian no forman parte del comando.
/// </remarks>
public sealed class SetNodeImageCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Node> _nodes;
    private readonly NodeImage?[] _new;
    private NodeImage?[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="change">Calcula la imagen nueva de un nodo a partir de la actual.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo cambia.</exception>
    public SetNodeImageCommand(MindMap map, IEnumerable<Guid> nodeIds, Func<NodeImage?, NodeImage?> change, string description)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var nodes = new List<Node>();
        var values = new List<NodeImage?>();
        foreach (var node in nodeIds.Distinct().Select(map.GetNode))
        {
            var value = change(node.Image);
            if (value != node.Image)
            {
                nodes.Add(node);
                values.Add(value);
            }
        }

        if (nodes.Count == 0)
        {
            throw new ArgumentException("Ningún nodo cambia.", nameof(nodeIds));
        }

        _nodes = nodes;
        _new = [.. values];
        Description = description;
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Nodos que cambian.</summary>
    public IEnumerable<Guid> NodeIds => _nodes.Select(n => n.Id);

    /// <summary>Indica si el cambio modificaría alguno de los nodos indicados.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; se ignoran los que no existen.</param>
    /// <param name="change">Calcula la imagen nueva de un nodo a partir de la actual.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> nodeIds, Func<NodeImage?, NodeImage?> change)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(change);
        return nodeIds.Any(id => map.TryGetNode(id, out var node) && change(node.Image) != node.Image);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var old = new NodeImage?[_nodes.Count];
        for (var i = 0; i < _nodes.Count; i++)
        {
            old[i] = _nodes[i].Image;
            _nodes[i].Image = _new[i];
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _nodes.Count; i++)
        {
            _nodes[i].Image = old[i];
        }

        _old = null;
    }
}
