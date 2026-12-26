using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia la configuración general del mapa (fondo del lienzo, cuadrícula, tema de la interfaz y
/// color de selección).
/// </summary>
public sealed class SetGeneralSettingsCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private GeneralSettings? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="settings">Configuración nueva.</param>
    public SetGeneralSettingsCommand(MindMap map, GeneralSettings settings)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(settings.Grid, nameof(settings));
        _map = map;
        Settings = settings;
    }

    /// <inheritdoc />
    public string Description => "Cambiar la configuración general";

    /// <summary>Configuración nueva.</summary>
    public GeneralSettings Settings { get; }

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = _map.Settings;
        _map.Settings = Settings;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var previous = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        _map.Settings = previous;
        _previous = null;
    }
}
