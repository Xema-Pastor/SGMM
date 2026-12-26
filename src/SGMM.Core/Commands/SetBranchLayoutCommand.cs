using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Da a una o varias ramas su propia disposición (<see cref="Node.BranchLayout"/>), o se la quita para
/// que sigan la de su padre, como un único paso de deshacer.
/// </summary>
/// <remarks>
/// El nodo central se ignora: su disposición es la del mapa (<see cref="SetLayoutSettingsCommand"/>). No
/// mueve ningún nodo; para recolocarlos, combínelo en una transacción con un <see cref="MoveNodesCommand"/>.
/// </remarks>
public sealed class SetBranchLayoutCommand : IUndoableCommand
{
    private readonly IReadOnlyList<Node> _nodes;
    private LayoutKind?[]? _previous;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos cuya rama cambia; el central se ignora.</param>
    /// <param name="layout">Disposición propia; <see langword="null"/> para seguir la del padre.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si la disposición no es un valor conocido.</exception>
    /// <exception cref="ArgumentException">Si no queda ningún nodo que cambiar.</exception>
    public SetBranchLayoutCommand(MindMap map, IEnumerable<Guid> nodeIds, LayoutKind? layout)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        if (layout is LayoutKind kind && !Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(layout), layout, "Disposición desconocida.");
        }

        _nodes = [.. nodeIds.Distinct().Select(map.GetNode).Where(n => !n.IsRoot && n.BranchLayout != layout)];
        if (_nodes.Count == 0)
        {
            throw new ArgumentException("Ninguna rama cambia de disposición.", nameof(nodeIds));
        }

        Layout = layout;
    }

    /// <inheritdoc />
    public string Description => Layout is null ? "Quitar la disposición de la rama" : "Cambiar la disposición de la rama";

    /// <summary>Disposición que se aplica; <see langword="null"/> si las ramas pasan a seguir la de su padre.</summary>
    public LayoutKind? Layout { get; }

    /// <summary>Nodos que cambian.</summary>
    public IEnumerable<Guid> NodeIds => _nodes.Select(n => n.Id);

    /// <summary>Indica si alguno de los nodos (sin contar el central) cambiaría con la disposición indicada.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos; los que no existen se ignoran.</param>
    /// <param name="layout">Disposición propia, o <see langword="null"/>.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> nodeIds, LayoutKind? layout)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        return nodeIds.Any(id => map.TryGetNode(id, out var node) && !node.IsRoot && node.BranchLayout != layout);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_previous is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        _previous = new LayoutKind?[_nodes.Count];
        for (var i = 0; i < _nodes.Count; i++)
        {
            _previous[i] = _nodes[i].BranchLayout;
            _nodes[i].BranchLayout = Layout;
        }
    }

    /// <inheritdoc />
    public void Undo()
    {
        var previous = _previous ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _nodes.Count; i++)
        {
            _nodes[i].BranchLayout = previous[i];
        }

        _previous = null;
    }
}
