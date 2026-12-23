using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Crea una conexión libre (no jerárquica) entre dos nodos cualesquiera.
/// </summary>
/// <remarks>
/// La primera ejecución crea el conector; al rehacer se vuelve a poner el mismo, con el mismo Id.
/// </remarks>
public sealed class AddFreeConnectorCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private Connector? _connector;
    private int _index;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="sourceId">Nodo de origen.</param>
    /// <param name="targetId">Nodo de destino.</param>
    /// <exception cref="KeyNotFoundException">Si alguno de los nodos no existe.</exception>
    /// <exception cref="InvalidOperationException">Si origen y destino son el mismo nodo.</exception>
    public AddFreeConnectorCommand(MindMap map, Guid sourceId, Guid targetId)
    {
        ArgumentNullException.ThrowIfNull(map);
        map.GetNode(sourceId);
        map.GetNode(targetId);
        if (sourceId == targetId)
        {
            throw new InvalidOperationException("Una conexión no puede unir un nodo consigo mismo.");
        }

        _map = map;
        SourceId = sourceId;
        TargetId = targetId;
    }

    /// <inheritdoc />
    public string Description => "Conectar nodos";

    /// <summary>Nodo de origen.</summary>
    public Guid SourceId { get; }

    /// <summary>Nodo de destino.</summary>
    public Guid TargetId { get; }

    /// <summary>Conector creado; <see langword="null"/> hasta la primera ejecución.</summary>
    public Connector? CreatedConnector => _connector;

    /// <summary>
    /// Indica si ya hay una conexión libre entre los dos nodos, en cualquier sentido.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeA">Uno de los nodos.</param>
    /// <param name="nodeB">El otro nodo.</param>
    public static bool Exists(MindMap map, Guid nodeA, Guid nodeB)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.Connectors.Any(c => !c.IsHierarchical && c.Touches(nodeA) && c.Touches(nodeB));
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_connector is null)
        {
            _connector = _map.AddConnector(SourceId, TargetId);
            _index = _map.Connectors.Count - 1;
        }
        else
        {
            _map.InsertFreeConnector(_connector, _index);
        }

        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied || _connector is null)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        _index = _map.RemoveFreeConnector(_connector);
        _applied = false;
    }
}
