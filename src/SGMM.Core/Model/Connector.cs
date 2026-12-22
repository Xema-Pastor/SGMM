using System.Collections.ObjectModel;
using SGMM.Core.Geometry;
using SGMM.Core.Styles;

namespace SGMM.Core.Model;

/// <summary>
/// Línea entre dos nodos: el enlace padre-hijo (jerárquico) o una conexión libre.
/// </summary>
/// <remarks>
/// Los conectores jerárquicos los crea y mantiene <see cref="MindMap"/>: cada nodo que no es
/// el central tiene exactamente uno, que va de su padre a él.
/// </remarks>
public sealed class Connector
{
    private readonly List<Point2D> _controlPoints = [];

    internal Connector(Guid id, Guid sourceId, Guid targetId, string connectorTypeId, bool isHierarchical)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectorTypeId);
        Id = id;
        SourceId = sourceId;
        TargetId = targetId;
        ConnectorTypeId = connectorTypeId;
        IsHierarchical = isHierarchical;
        ControlPoints = new ReadOnlyCollection<Point2D>(_controlPoints);
    }

    /// <summary>Identificador único.</summary>
    public Guid Id { get; }

    /// <summary>Id del nodo de origen (el padre, si es jerárquico).</summary>
    public Guid SourceId { get; internal set; }

    /// <summary>Id del nodo de destino (el hijo, si es jerárquico).</summary>
    public Guid TargetId { get; internal set; }

    /// <summary>Id de su estilo (<see cref="ConnectorType"/>) en la paleta del mapa. Es independiente del estilo de los nodos que une.</summary>
    public string ConnectorTypeId { get; internal set; }

    /// <summary>Cambios locales sobre su estilo; <see langword="null"/> si usa el estilo tal cual.</summary>
    public ConnectorStyleOverride? StyleOverride { get; internal set; }

    /// <summary>Etiqueta opcional.</summary>
    public string? Label { get; internal set; }

    /// <summary><see langword="true"/> si representa el enlace padre-hijo; <see langword="false"/> si es una conexión libre.</summary>
    public bool IsHierarchical { get; }

    /// <summary>Puntos de control que ajustan el recorrido.</summary>
    public IReadOnlyList<Point2D> ControlPoints { get; }

    /// <summary>Indica si el conector toca el nodo indicado.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public bool Touches(Guid nodeId) => SourceId == nodeId || TargetId == nodeId;

    /// <summary>Lista modificable de puntos de control, solo para comandos de Core.</summary>
    internal List<Point2D> ControlPointList => _controlPoints;
}
