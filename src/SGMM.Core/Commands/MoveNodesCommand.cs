using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Coloca uno o varios nodos en posiciones nuevas, como un único paso de deshacer.
/// </summary>
/// <remarks>
/// Solo cambia las posiciones indicadas: no mueve descendientes por su cuenta. Para arrastrar un
/// nodo con su subárbol, use <see cref="WithDescendants"/>.
/// </remarks>
public sealed class MoveNodesCommand : IUndoableCommand
{
    private readonly IReadOnlyList<(Node Node, Point2D Target)> _moves;
    private Point2D[]? _oldPositions;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="newPositions">Posición nueva de cada nodo.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    public MoveNodesCommand(MindMap map, IReadOnlyDictionary<Guid, Point2D> newPositions)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(newPositions);
        _moves = [.. newPositions.Select(p => (map.GetNode(p.Key), p.Value))];
    }

    /// <inheritdoc />
    public string Description => _moves.Count == 1 ? "Mover nodo" : "Mover nodos";

    /// <summary>Nodos que se mueven.</summary>
    public IEnumerable<Guid> NodeIds => _moves.Select(m => m.Node.Id);

    /// <summary>
    /// Desplaza los nodos indicados y todos sus descendientes la misma distancia. Cada nodo se mueve
    /// una sola vez aunque esté seleccionado y además sea descendiente de otro seleccionado.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos que se arrastran.</param>
    /// <param name="dx">Desplazamiento horizontal.</param>
    /// <param name="dy">Desplazamiento vertical.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    public static MoveNodesCommand WithDescendants(MindMap map, IEnumerable<Guid> nodeIds, double dx, double dy)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        var positions = new Dictionary<Guid, Point2D>();
        foreach (var id in CollectWithDescendants(map, nodeIds))
        {
            positions[id] = map.GetNode(id).Position.Offset(dx, dy);
        }

        return new MoveNodesCommand(map, positions);
    }

    /// <summary>
    /// Como <see cref="WithDescendants"/>, y además desplaza la misma distancia los puntos de control de
    /// los conectores cuyos dos extremos se mueven, para que conserven su forma. Todo es un único paso
    /// de deshacer.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos que se arrastran.</param>
    /// <param name="dx">Desplazamiento horizontal.</param>
    /// <param name="dy">Desplazamiento vertical.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    public static IUndoableCommand WithDescendantsAndConnectors(MindMap map, IEnumerable<Guid> nodeIds, double dx, double dy)
    {
        var move = WithDescendants(map, nodeIds, dx, dy);
        if (dx == 0 && dy == 0)
        {
            return move;
        }

        var moved = move.NodeIds.ToHashSet();
        var shifts = map.Connectors
            .Where(c => c.ControlPoints.Count > 0 && moved.Contains(c.SourceId) && moved.Contains(c.TargetId))
            .Select(c => (IUndoableCommand)new SetConnectorControlPointsCommand(map, c.Id, c.ControlPoints.Select(p => p.Offset(dx, dy))))
            .ToList();
        return shifts.Count == 0 ? move : new CompositeCommand(move.Description, [move, .. shifts]);
    }

    /// <summary>
    /// Devuelve los nodos indicados y todos sus descendientes, sin repetir, en un orden estable.
    /// </summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos de partida.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    public static IReadOnlyList<Guid> CollectWithDescendants(MindMap map, IEnumerable<Guid> nodeIds)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        var seen = new HashSet<Guid>();
        var result = new List<Guid>();
        foreach (var id in nodeIds)
        {
            if (!seen.Add(id))
            {
                continue;
            }

            map.GetNode(id);
            result.Add(id);
            foreach (var descendant in map.GetDescendants(id))
            {
                if (seen.Add(descendant.Id))
                {
                    result.Add(descendant.Id);
                }
            }
        }

        return result;
    }

    /// <inheritdoc />
    public void Execute()
    {
        _oldPositions = new Point2D[_moves.Count];
        for (var i = 0; i < _moves.Count; i++)
        {
            _oldPositions[i] = _moves[i].Node.Position;
            _moves[i].Node.Position = _moves[i].Target;
        }
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _oldPositions ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _moves.Count; i++)
        {
            _moves[i].Node.Position = old[i];
        }

        _oldPositions = null;
    }
}
