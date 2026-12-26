using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia la disposición del mapa y la separación entre nodos.
/// </summary>
/// <remarks>
/// No mueve ningún nodo: para recolocarlos con la disposición nueva, combínelo en una transacción con
/// el <see cref="MoveNodesCommand"/> que calcule la disposición. Los valores se normalizan con
/// <see cref="LayoutSettings.Normalized"/>.
/// </remarks>
public sealed class SetLayoutSettingsCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private LayoutSettings? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="layout">Disposición nueva.</param>
    public SetLayoutSettingsCommand(MindMap map, LayoutSettings layout)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(layout);
        _map = map;
        Layout = layout.Normalized();
    }

    /// <inheritdoc />
    public string Description => "Cambiar la disposición del mapa";

    /// <summary>Disposición nueva, ya normalizada.</summary>
    public LayoutSettings Layout { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = _map.Layout;
        _map.Layout = Layout;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var previous = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Layout = previous;
        _previous = null;
    }
}
