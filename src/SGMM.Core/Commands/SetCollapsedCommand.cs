using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Pliega o despliega las ramas de uno o varios nodos como un único paso de deshacer.
/// </summary>
/// <remarks>
/// Al plegar un nodo se ocultan todos sus descendientes (véase <see cref="MindMap.IsHidden(Guid)"/>);
/// sus posiciones no cambian. Solo cambian los nodos que tienen hijos y no están ya en el estado pedido;
/// los demás se ignoran.
/// </remarks>
public sealed class SetCollapsedCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Node> _nodes;
    private readonly bool _collapsed;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="collapsed"><see langword="true"/> para plegar; <see langword="false"/> para desplegar.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún nodo cambia.</exception>
    public SetCollapsedCommand(MindMap map, IEnumerable<Guid> nodeIds, bool collapsed)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        _nodes = [.. nodeIds.Distinct().Select(map.GetNode).Where(n => WouldChange(map, n, collapsed))];
        if (_nodes.Count == 0)
        {
            throw new ArgumentException(collapsed ? "No hay ninguna rama que plegar." : "No hay ninguna rama que desplegar.", nameof(nodeIds));
        }

        _collapsed = collapsed;
    }

    /// <inheritdoc />
    public string Description => (_collapsed, _nodes.Count) switch
    {
        (true, 1) => "Plegar rama",
        (true, _) => "Plegar ramas",
        (false, 1) => "Desplegar rama",
        _ => "Desplegar ramas",
    };

    /// <summary>Nodos que cambian.</summary>
    public IEnumerable<Guid> NodeIds => _nodes.Select(n => n.Id);

    /// <summary>Indica si alguno de los nodos indicados cambiaría al estado pedido.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; los que no existen se ignoran.</param>
    /// <param name="collapsed">Estado pedido.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> nodeIds, bool collapsed)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        return nodeIds.Any(id => map.TryGetNode(id, out var node) && WouldChange(map, node, collapsed));
    }

    /// <summary>
    /// Estado que debe aplicar «Plegar o desplegar»: si alguno de los nodos con hijos está desplegado,
    /// se pliegan; si todos están plegados, se despliegan. Devuelve <see langword="null"/> si ningún
    /// nodo tiene hijos.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; los que no existen se ignoran.</param>
    public static bool? ToggleTarget(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        var withChildren = nodeIds
            .Select(id => map.TryGetNode(id, out var node) ? node : null)
            .OfType<Node>()
            .Where(n => map.GetChildren(n.Id).Count > 0)
            .ToList();
        if (withChildren.Count == 0)
        {
            return null;
        }

        return withChildren.Exists(n => !n.IsCollapsed);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        foreach (var node in _nodes)
        {
            node.IsCollapsed = _collapsed;
        }

        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        foreach (var node in _nodes)
        {
            node.IsCollapsed = !_collapsed;
        }

        _applied = false;
    }

    private static bool WouldChange(MindMap map, Node node, bool collapsed) =>
        node.IsCollapsed != collapsed && (!collapsed || map.GetChildren(node.Id).Count > 0);
}
