using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>Añade un tipo de conector nuevo al final de la paleta del mapa.</summary>
public sealed class AddConnectorTypeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorType">Tipo nuevo; su Id no puede estar ya en la paleta.</param>
    /// <exception cref="ArgumentException">Si el Id está vacío o ya existe.</exception>
    public AddConnectorTypeCommand(MindMap map, ConnectorType connectorType)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorType);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectorType.Id, nameof(connectorType));
        if (map.Palette.FindConnectorType(connectorType.Id) is not null)
        {
            throw new ArgumentException($"La paleta ya tiene un tipo de conector con el Id «{connectorType.Id}».", nameof(connectorType));
        }

        _map = map;
        ConnectorType = connectorType;
    }

    /// <inheritdoc />
    public string Description => $"Crear el tipo de conector «{ConnectorType.Name}»";

    /// <summary>Tipo que se añade.</summary>
    public ConnectorType ConnectorType { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _map.Palette.AddConnectorType(ConnectorType);
        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        if (_map.CountConnectorsOfType(ConnectorType.Id) > 0)
        {
            throw new InvalidOperationException("Hay conectores que usan el tipo; deshaga antes los cambios posteriores.");
        }

        _map.Palette.RemoveConnectorType(ConnectorType.Id);
        _applied = false;
    }
}
