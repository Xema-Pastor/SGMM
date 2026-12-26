using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Asigna un tipo de la paleta a uno o varios conectores (ramas o conexiones libres) como un único
/// paso de deshacer. Los cambios locales de estilo de cada conector se conservan.
/// </summary>
public sealed class SetConnectorTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Connector> _connectors;
    private readonly string _connectorTypeId;
    private string[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores.</param>
    /// <param name="connectorTypeId">Id del tipo en la paleta del mapa.</param>
    /// <exception cref="KeyNotFoundException">Si algún conector o el tipo no existen.</exception>
    /// <exception cref="ArgumentException">Si ningún conector cambia de tipo.</exception>
    public SetConnectorTypeCommand(MindMap map, IEnumerable<Guid> connectorIds, string connectorTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        ArgumentNullException.ThrowIfNull(connectorTypeId);
        var connectorType = map.Palette.FindConnectorType(connectorTypeId)
            ?? throw new KeyNotFoundException($"La paleta no tiene el tipo de conector «{connectorTypeId}».");

        _connectors = [.. connectorIds.Distinct().Select(id => Require(map, id)).Where(c => c.ConnectorTypeId != connectorTypeId)];
        if (_connectors.Count == 0)
        {
            throw new ArgumentException("Ningún conector cambia de tipo.", nameof(connectorIds));
        }

        _map = map;
        _connectorTypeId = connectorTypeId;
        Description = $"Cambiar el tipo de conector a «{connectorType.Name}»";
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Conectores que cambian.</summary>
    public IEnumerable<Guid> ConnectorIds => _connectors.Select(c => c.Id);

    /// <summary>Indica si alguno de los conectores indicados cambiaría al tipo pedido.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores.</param>
    /// <param name="connectorTypeId">Id del tipo.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> connectorIds, string connectorTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        return map.Palette.FindConnectorType(connectorTypeId) is not null
            && connectorIds.Any(id => map.FindConnector(id) is { } c && c.ConnectorTypeId != connectorTypeId);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_map.Palette.FindConnectorType(_connectorTypeId) is null)
        {
            throw new InvalidOperationException($"El tipo de conector «{_connectorTypeId}» ya no está en la paleta.");
        }

        var old = new string[_connectors.Count];
        for (var i = 0; i < _connectors.Count; i++)
        {
            old[i] = _connectors[i].ConnectorTypeId;
            _connectors[i].ConnectorTypeId = _connectorTypeId;
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _connectors.Count; i++)
        {
            _connectors[i].ConnectorTypeId = old[i];
        }

        _old = null;
    }

    private static Connector Require(MindMap map, Guid id) =>
        map.FindConnector(id) ?? throw new KeyNotFoundException($"El mapa no tiene el conector {id}.");
}
