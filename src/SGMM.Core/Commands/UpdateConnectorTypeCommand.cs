using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Sustituye un tipo de conector de la paleta por una versión nueva (con el mismo Id). Todos los
/// conectores que lo usan cambian de aspecto.
/// </summary>
public sealed class UpdateConnectorTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private ConnectorType? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorType">Nueva versión del tipo; su Id debe estar en la paleta.</param>
    /// <exception cref="KeyNotFoundException">Si el tipo no está en la paleta.</exception>
    public UpdateConnectorTypeCommand(MindMap map, ConnectorType connectorType)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorType);
        if (map.Palette.FindConnectorType(connectorType.Id) is null)
        {
            throw new KeyNotFoundException($"La paleta no tiene el tipo de conector «{connectorType.Id}».");
        }

        _map = map;
        ConnectorType = connectorType;
    }

    /// <inheritdoc />
    public string Description => $"Modificar el tipo de conector «{ConnectorType.Name}»";

    /// <summary>Nueva versión del tipo.</summary>
    public ConnectorType ConnectorType { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = _map.Palette.ReplaceConnectorType(ConnectorType);
    }

    /// <inheritdoc />
    public void Undo()
    {
        var previous = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Palette.ReplaceConnectorType(previous);
        _previous = null;
    }
}
