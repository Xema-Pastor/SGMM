using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Pone, cambia o quita el icono (<see cref="IconRef"/>) de uno o varios nodos, o cambia su color,
/// tamaño o lugar, como un único paso de deshacer.
/// </summary>
/// <remarks>
/// El cambio se expresa como una función que recibe el icono actual de cada nodo y devuelve el nuevo;
/// así, por ejemplo, cambiar el color de varios iconos conserva el dibujo y el tamaño de cada uno. Los
/// nodos que no cambian no forman parte del comando.
/// </remarks>
public sealed class SetNodeIconCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Node> _nodes;
    private readonly IconRef?[] _new;
    private IconRef?[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="change">Calcula el icono nuevo de un nodo a partir del actual.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo cambia.</exception>
    public SetNodeIconCommand(MindMap map, IEnumerable<Guid> nodeIds, Func<IconRef?, IconRef?> change, string description)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var nodes = new List<Node>();
        var values = new List<IconRef?>();
        foreach (var node in nodeIds.Distinct().Select(map.GetNode))
        {
            var value = change(node.Icon);
            if (value != node.Icon)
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
    /// <param name="change">Calcula el icono nuevo de un nodo a partir del actual.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> nodeIds, Func<IconRef?, IconRef?> change)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(change);
        return nodeIds.Any(id => map.TryGetNode(id, out var node) && change(node.Icon) != node.Icon);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var old = new IconRef?[_nodes.Count];
        for (var i = 0; i < _nodes.Count; i++)
        {
            old[i] = _nodes[i].Icon;
            _nodes[i].Icon = _new[i];
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _nodes.Count; i++)
        {
            _nodes[i].Icon = old[i];
        }

        _old = null;
    }
}
