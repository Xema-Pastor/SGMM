using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Borra una o varias conexiones libres como un único paso de deshacer. Las ramas no se pueden
/// borrar sueltas: desaparecen al borrar su nodo.
/// </summary>
public sealed class DeleteFreeConnectorsCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Connector> _connectors;
    private int[]? _indices;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores; las ramas se ignoran.</param>
    /// <exception cref="KeyNotFoundException">Si algún conector no existe.</exception>
    /// <exception cref="ArgumentException">Si no hay ninguna conexión libre que borrar.</exception>
    public DeleteFreeConnectorsCommand(MindMap map, IEnumerable<Guid> connectorIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        _connectors =
        [
            .. connectorIds.Distinct()
                .Select(id => map.FindConnector(id) ?? throw new KeyNotFoundException($"El mapa no tiene el conector {id}."))
                .Where(c => !c.IsHierarchical),
        ];
        if (_connectors.Count == 0)
        {
            throw new ArgumentException("No hay ninguna conexión libre que borrar.", nameof(connectorIds));
        }

        _map = map;
    }

    /// <inheritdoc />
    public string Description => _connectors.Count == 1 ? "Borrar conexión" : "Borrar conexiones";

    /// <summary>Indica si entre los conectores indicados hay alguna conexión libre del mapa.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores.</param>
    public static bool CanDelete(MindMap map, IEnumerable<Guid> connectorIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        return connectorIds.Any(id => map.FindConnector(id) is { IsHierarchical: false });
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_indices is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var indices = new int[_connectors.Count];
        for (var i = 0; i < _connectors.Count; i++)
        {
            indices[i] = _map.RemoveFreeConnector(_connectors[i]);
        }

        _indices = indices;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var indices = _indices ?? throw new InvalidOperationException("El comando no está aplicado.");

        // En orden inverso: cada conector vuelve a la posición que tenía cuando se quitó.
        for (var i = _connectors.Count - 1; i >= 0; i--)
        {
            _map.InsertFreeConnector(_connectors[i], indices[i]);
        }

        _indices = null;
    }
}
