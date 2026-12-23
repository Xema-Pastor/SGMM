using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Borra uno o varios nodos con todos sus descendientes, como un único paso de deshacer.
/// </summary>
/// <remarks>
/// <para>
/// Con cada nodo salen del mapa los conectores que tocan el subárbol, los enlaces que apuntaban a él y
/// los grupos que se quedan vacíos (véase <see cref="MindMap"/>). Al deshacer, todo vuelve a su
/// posición exacta; al rehacer se borran los mismos objetos, de modo que los Id no cambian.
/// </para>
/// <para>
/// El nodo central no se puede borrar y se ignora. Si se indican un nodo y alguno de sus
/// descendientes, solo se borra el antepasado (con él se van los demás).
/// </para>
/// </remarks>
public sealed class DeleteNodesCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Guid> _topLevelIds;
    private readonly List<NodeRemoval> _removals = [];
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos que se borran.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentException">Si no hay ningún nodo que se pueda borrar (por ejemplo, solo el central).</exception>
    public DeleteNodesCommand(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        _map = map;
        _topLevelIds = TopLevel(map, nodeIds);
        if (_topLevelIds.Count == 0)
        {
            throw new ArgumentException("No hay ningún nodo que se pueda borrar: el nodo central no se borra.", nameof(nodeIds));
        }

        NodeCount = _topLevelIds.Sum(id => 1 + map.GetDescendants(id).Count);
    }

    /// <inheritdoc />
    public string Description => NodeCount == 1 ? "Borrar nodo" : "Borrar nodos";

    /// <summary>Nodos que se borran de forma directa (sin contar sus descendientes).</summary>
    public IReadOnlyList<Guid> NodeIds => _topLevelIds;

    /// <summary>Número total de nodos que salen del mapa, contados los descendientes.</summary>
    public int NodeCount { get; }

    /// <summary>
    /// De los nodos indicados, los que se pueden borrar y no son descendientes de otro de la lista,
    /// sin repetir y en el orden recibido.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    public static IReadOnlyList<Guid> TopLevel(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        var set = new HashSet<Guid>();
        var ordered = new List<Guid>();
        foreach (var id in nodeIds)
        {
            if (!map.GetNode(id).IsRoot && set.Add(id))
            {
                ordered.Add(id);
            }
        }

        return [.. ordered.Where(id => !map.GetPathToRoot(id).Skip(1).Any(ancestor => set.Contains(ancestor.Id)))];
    }

    /// <summary>
    /// Número de nodos que se borrarían con los indicados, contados sus descendientes y sin el central.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    public static int CountAffected(MindMap map, IEnumerable<Guid> nodeIds) =>
        TopLevel(map, nodeIds).Sum(id => 1 + map.GetDescendants(id).Count);

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _removals.Clear();
        try
        {
            foreach (var id in _topLevelIds)
            {
                _removals.Add(_map.RemoveNode(id));
            }
        }
        catch
        {
            RestoreAll();
            throw;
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

        RestoreAll();
        _applied = false;
    }

    private void RestoreAll()
    {
        // En orden inverso: cada borrado se deshace sobre el mapa tal como lo dejó.
        for (var i = _removals.Count - 1; i >= 0; i--)
        {
            _map.RestoreRemoval(_removals[i]);
        }

        _removals.Clear();
    }
}
