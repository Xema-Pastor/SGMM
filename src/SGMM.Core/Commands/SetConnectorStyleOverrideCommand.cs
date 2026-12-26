using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia los cambios locales de estilo (<see cref="ConnectorStyleOverride"/>) de uno o varios
/// conectores (ramas o conexiones libres) como un único paso de deshacer. El tipo de cada conector no cambia.
/// </summary>
/// <remarks>
/// El cambio se expresa como una función que recibe los cambios locales actuales de cada conector y
/// devuelve los nuevos; así, por ejemplo, cambiar el color conserva el resto de cambios locales de
/// cada conector. Unos cambios locales sin ninguna propiedad se guardan como <see langword="null"/>.
/// </remarks>
public sealed class SetConnectorStyleOverrideCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Connector> _connectors;
    private readonly ConnectorStyleOverride?[] _new;
    private ConnectorStyleOverride?[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores.</param>
    /// <param name="change">Calcula los cambios locales nuevos de un conector a partir de los actuales.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <exception cref="KeyNotFoundException">Si algún conector no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún conector cambia.</exception>
    public SetConnectorStyleOverrideCommand(
        MindMap map,
        IEnumerable<Guid> connectorIds,
        Func<ConnectorStyleOverride?, ConnectorStyleOverride?> change,
        string description)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        ArgumentNullException.ThrowIfNull(change);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        var connectors = new List<Connector>();
        var values = new List<ConnectorStyleOverride?>();
        foreach (var id in connectorIds.Distinct())
        {
            var connector = map.FindConnector(id) ?? throw new KeyNotFoundException($"El mapa no tiene el conector {id}.");
            var value = Normalize(change(connector.StyleOverride));
            if (value != connector.StyleOverride)
            {
                connectors.Add(connector);
                values.Add(value);
            }
        }

        if (connectors.Count == 0)
        {
            throw new ArgumentException("Ningún conector cambia.", nameof(connectorIds));
        }

        _connectors = connectors;
        _new = [.. values];
        Description = description;
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Conectores que cambian.</summary>
    public IEnumerable<Guid> ConnectorIds => _connectors.Select(c => c.Id);

    /// <summary>Prepara un comando que quita todos los cambios locales de estilo de los conectores.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores.</param>
    /// <exception cref="KeyNotFoundException">Si algún conector no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún conector tiene cambios locales.</exception>
    public static SetConnectorStyleOverrideCommand Clear(MindMap map, IEnumerable<Guid> connectorIds) =>
        new(map, connectorIds, _ => null, "Quitar los cambios de formato");

    /// <summary>Indica si el cambio modificaría alguno de los conectores indicados.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores; se ignoran los que no existen.</param>
    /// <param name="change">Calcula los cambios locales nuevos de un conector a partir de los actuales.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> connectorIds, Func<ConnectorStyleOverride?, ConnectorStyleOverride?> change)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        ArgumentNullException.ThrowIfNull(change);
        return connectorIds.Any(id => map.FindConnector(id) is { } c && Normalize(change(c.StyleOverride)) != c.StyleOverride);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var old = new ConnectorStyleOverride?[_connectors.Count];
        for (var i = 0; i < _connectors.Count; i++)
        {
            old[i] = _connectors[i].StyleOverride;
            _connectors[i].StyleOverride = _new[i];
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _connectors.Count; i++)
        {
            _connectors[i].StyleOverride = old[i];
        }

        _old = null;
    }

    private static ConnectorStyleOverride? Normalize(ConnectorStyleOverride? value) => value is null || value.IsEmpty ? null : value;
}
