using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Borra un tipo de conector de la paleta. Las ramas que lo usaban pasan a «Jerárquico» y las
/// conexiones libres, a «Relación». Los tipos integrados
/// (<see cref="BuiltInStyleIds.IsBuiltInConnectorType(string?)"/>) no se pueden borrar.
/// </summary>
public sealed class RemoveConnectorTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private ConnectorType? _removed;
    private int _index;
    private Connector[] _reassigned = [];

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorTypeId">Tipo que se borra.</param>
    /// <exception cref="KeyNotFoundException">Si el tipo no está en la paleta.</exception>
    /// <exception cref="InvalidOperationException">Si el tipo es integrado.</exception>
    public RemoveConnectorTypeCommand(MindMap map, string connectorTypeId)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorTypeId);
        if (BuiltInStyleIds.IsBuiltInConnectorType(connectorTypeId))
        {
            throw new InvalidOperationException($"El tipo de conector integrado «{connectorTypeId}» no se puede borrar.");
        }

        var connectorType = map.Palette.FindConnectorType(connectorTypeId)
            ?? throw new KeyNotFoundException($"La paleta no tiene el tipo de conector «{connectorTypeId}».");
        _map = map;
        ConnectorTypeId = connectorTypeId;
        Description = $"Borrar el tipo de conector «{connectorType.Name}»";
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Tipo que se borra.</summary>
    public string ConnectorTypeId { get; }

    /// <summary>Tipo integrado que pasa a usar un conector del tipo borrado.</summary>
    /// <param name="connector">Conector.</param>
    public static string ReplacementFor(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return connector.IsHierarchical ? BuiltInStyleIds.HierarchicalConnector : BuiltInStyleIds.FreeConnector;
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_removed is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var (removed, index) = _map.Palette.RemoveConnectorType(ConnectorTypeId);
        _reassigned = [.. _map.Connectors.Where(c => c.ConnectorTypeId == ConnectorTypeId)];
        foreach (var connector in _reassigned)
        {
            connector.ConnectorTypeId = ReplacementFor(connector);
        }

        _removed = removed;
        _index = index;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var removed = _removed ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Palette.InsertConnectorType(_index, removed);
        foreach (var connector in _reassigned)
        {
            connector.ConnectorTypeId = ConnectorTypeId;
        }

        _reassigned = [];
        _removed = null;
    }
}
