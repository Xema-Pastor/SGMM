using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia los cambios locales de estilo (<see cref="NodeStyleOverride"/>) de uno o varios nodos como un
/// único paso de deshacer. El tipo de cada nodo no cambia.
/// </summary>
/// <remarks>
/// El cambio se expresa como una función que recibe los cambios locales actuales de cada nodo y
/// devuelve los nuevos; así, por ejemplo, cambiar el relleno conserva el resto de cambios locales de
/// cada nodo. Unos cambios locales sin ninguna propiedad se guardan como <see langword="null"/>.
/// </remarks>
public sealed class SetNodeStyleOverrideCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Node> _nodes;
    private readonly NodeStyleOverride?[] _new;
    private NodeStyleOverride?[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="change">Calcula los cambios locales nuevos de un nodo a partir de los actuales.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo cambia.</exception>
    public SetNodeStyleOverrideCommand(
        MindMap map,
        IEnumerable<Guid> nodeIds,
        Func<NodeStyleOverride?, NodeStyleOverride?> change,
        string description)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var nodes = new List<Node>();
        var values = new List<NodeStyleOverride?>();
        foreach (var node in nodeIds.Distinct().Select(map.GetNode))
        {
            var value = Normalize(change(node.StyleOverride));
            if (value != node.StyleOverride)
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

    /// <summary>Prepara un comando que quita todos los cambios locales de estilo de los nodos.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo tiene cambios locales.</exception>
    public static SetNodeStyleOverrideCommand Clear(MindMap map, IEnumerable<Guid> nodeIds) =>
        new(map, nodeIds, _ => null, "Quitar los cambios de formato");

    /// <summary>Indica si el cambio modificaría alguno de los nodos indicados.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; se ignoran los que no existen.</param>
    /// <param name="change">Calcula los cambios locales nuevos de un nodo a partir de los actuales.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> nodeIds, Func<NodeStyleOverride?, NodeStyleOverride?> change)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        ArgumentNullException.ThrowIfNull(change);
        return nodeIds.Any(id => map.TryGetNode(id, out var node) && Normalize(change(node.StyleOverride)) != node.StyleOverride);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var old = new NodeStyleOverride?[_nodes.Count];
        for (var i = 0; i < _nodes.Count; i++)
        {
            old[i] = _nodes[i].StyleOverride;
            _nodes[i].StyleOverride = _new[i];
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _nodes.Count; i++)
        {
            _nodes[i].StyleOverride = old[i];
        }

        _old = null;
    }

    private static NodeStyleOverride? Normalize(NodeStyleOverride? value) => value is null || value.IsEmpty ? null : value;
}
