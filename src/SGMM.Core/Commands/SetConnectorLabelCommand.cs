using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>Cambia la etiqueta de uno o varios conectores como un único paso de deshacer.</summary>
public sealed class SetConnectorLabelCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Connector> _connectors;
    private readonly string? _label;
    private string?[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores.</param>
    /// <param name="label">
    /// Etiqueta nueva. Se quitan los espacios de los extremos; vacía o <see langword="null"/> quita la etiqueta.
    /// </param>
    /// <exception cref="KeyNotFoundException">Si algún conector no existe.</exception>
    /// <exception cref="ArgumentException">Si ningún conector cambia de etiqueta.</exception>
    public SetConnectorLabelCommand(MindMap map, IEnumerable<Guid> connectorIds, string? label)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        _label = Normalize(label);
        _connectors =
        [
            .. connectorIds.Distinct()
                .Select(id => map.FindConnector(id) ?? throw new KeyNotFoundException($"El mapa no tiene el conector {id}."))
                .Where(c => c.Label != _label),
        ];
        if (_connectors.Count == 0)
        {
            throw new ArgumentException("Ningún conector cambia de etiqueta.", nameof(connectorIds));
        }

        Description = _label is null ? "Quitar la etiqueta del conector" : "Cambiar la etiqueta del conector";
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Etiqueta que se asigna, ya normalizada; <see langword="null"/> si se quita.</summary>
    public string? Label => _label;

    /// <summary>
    /// Etiqueta tal como se guarda: sin espacios en los extremos, con saltos de línea <c>\n</c>, y
    /// <see langword="null"/> si queda vacía.
    /// </summary>
    /// <param name="label">Texto escrito.</param>
    public static string? Normalize(string? label)
    {
        var text = label?.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>Indica si alguno de los conectores cambiaría de etiqueta.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorIds">Conectores.</param>
    /// <param name="label">Etiqueta nueva.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> connectorIds, string? label)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(connectorIds);
        var normalized = Normalize(label);
        return connectorIds.Any(id => map.FindConnector(id) is { } c && c.Label != normalized);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var old = new string?[_connectors.Count];
        for (var i = 0; i < _connectors.Count; i++)
        {
            old[i] = _connectors[i].Label;
            _connectors[i].Label = _label;
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _connectors.Count; i++)
        {
            _connectors[i].Label = old[i];
        }

        _old = null;
    }
}
