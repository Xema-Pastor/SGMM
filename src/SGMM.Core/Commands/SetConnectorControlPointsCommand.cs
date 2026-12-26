using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Sustituye los puntos de control de un conector, que ajustan su recorrido (por ejemplo, al
/// arrastrarlos en el lienzo). Una lista vacía devuelve el conector a su recorrido automático.
/// </summary>
public sealed class SetConnectorControlPointsCommand : IUndoableCommand
{
    private readonly Connector _connector;
    private readonly Point2D[] _points;
    private Point2D[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorId">Conector.</param>
    /// <param name="controlPoints">Puntos nuevos, en coordenadas del lienzo.</param>
    /// <exception cref="KeyNotFoundException">Si el conector no existe.</exception>
    /// <exception cref="ArgumentException">Si algún punto no es finito o los puntos no cambian.</exception>
    public SetConnectorControlPointsCommand(MindMap map, Guid connectorId, IEnumerable<Point2D> controlPoints)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(controlPoints);
        _connector = map.FindConnector(connectorId) ?? throw new KeyNotFoundException($"El mapa no tiene el conector {connectorId}.");
        _points = [.. controlPoints];
        if (_points.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y)))
        {
            throw new ArgumentException("Los puntos de control deben ser finitos.", nameof(controlPoints));
        }

        if (!WouldChange(map, connectorId, _points))
        {
            throw new ArgumentException("Los puntos de control no cambian.", nameof(controlPoints));
        }

        Description = _points.Length == 0 ? "Restablecer el recorrido del conector" : "Ajustar el recorrido del conector";
    }

    /// <inheritdoc />
    public string Description { get; }

    /// <summary>Conector que cambia.</summary>
    public Guid ConnectorId => _connector.Id;

    /// <summary>Indica si los puntos indicados son distintos de los que tiene el conector.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="connectorId">Conector.</param>
    /// <param name="controlPoints">Puntos nuevos.</param>
    public static bool WouldChange(MindMap map, Guid connectorId, IEnumerable<Point2D> controlPoints)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(controlPoints);
        return map.FindConnector(connectorId) is { } connector && !connector.ControlPoints.SequenceEqual(controlPoints);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _old = [.. _connector.ControlPointList];
        _connector.ControlPointList.Clear();
        _connector.ControlPointList.AddRange(_points);
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        _connector.ControlPointList.Clear();
        _connector.ControlPointList.AddRange(old);
        _old = null;
    }
}
