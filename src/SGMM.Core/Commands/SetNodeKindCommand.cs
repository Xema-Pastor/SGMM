using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Commands;

/// <summary>
/// Cambia la clase de uno o varios nodos (estándar o texto simple) como un único paso de deshacer.
/// </summary>
/// <remarks>
/// Si un nodo usa un tipo integrado de su clase («Principal» o «Secundario» para los estándar,
/// «Texto plano» para los de texto simple), pasa al tipo integrado de la clase nueva que corresponde
/// a su nivel; si usa otro tipo de la paleta, lo conserva. El nodo central no cambia de clase y se ignora.
/// </remarks>
public sealed class SetNodeKindCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly IReadOnlyList<Node> _nodes;
    private readonly NodeKind _kind;
    private (NodeKind Kind, string TypeId)[]? _old;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="kind">Clase nueva.</param>
    /// <exception cref="KeyNotFoundException">Si algún nodo no existe.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Si la clase no es válida.</exception>
    /// <exception cref="ArgumentException">Si no hay ningún nodo que cambie.</exception>
    public SetNodeKindCommand(MindMap map, IEnumerable<Guid> nodeIds, NodeKind kind)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Clase de nodo desconocida.");
        }

        _nodes = [.. nodeIds.Distinct().Select(map.GetNode).Where(n => !n.IsRoot && n.Kind != kind)];
        if (_nodes.Count == 0)
        {
            throw new ArgumentException("Ningún nodo cambia de clase.", nameof(nodeIds));
        }

        _map = map;
        _kind = kind;
    }

    /// <inheritdoc />
    public string Description => _kind == NodeKind.PlainText ? "Convertir en texto simple" : "Convertir en nodo estándar";

    /// <summary>Nodos que cambian.</summary>
    public IEnumerable<Guid> NodeIds => _nodes.Select(n => n.Id);

    /// <summary>Indica si alguno de los nodos indicados cambiaría a la clase pedida.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="kind">Clase nueva.</param>
    public static bool WouldChange(MindMap map, IEnumerable<Guid> nodeIds, NodeKind kind)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(nodeIds);
        return nodeIds.Any(id => map.TryGetNode(id, out var node) && !node.IsRoot && node.Kind != kind);
    }

    /// <inheritdoc />
    public void Execute()
    {
        if (_old is not null)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        var old = new (NodeKind, string)[_nodes.Count];
        for (var i = 0; i < _nodes.Count; i++)
        {
            var node = _nodes[i];
            old[i] = (node.Kind, node.NodeTypeId);
            if (IsBuiltInTypeOf(node.Kind, node.NodeTypeId))
            {
                node.NodeTypeId = _map.GetDefaultNodeTypeId(node.ParentId!.Value, _kind);
            }

            node.Kind = _kind;
        }

        _old = old;
    }

    /// <inheritdoc />
    public void Undo()
    {
        var old = _old ?? throw new InvalidOperationException("El comando no está aplicado.");
        for (var i = 0; i < _nodes.Count; i++)
        {
            _nodes[i].Kind = old[i].Kind;
            _nodes[i].NodeTypeId = old[i].TypeId;
        }

        _old = null;
    }

    private static bool IsBuiltInTypeOf(NodeKind kind, string typeId) =>
        kind == NodeKind.PlainText ? typeId == BuiltInStyleIds.PlainTextNode : BuiltInStyleIds.IsLevelNodeType(typeId);
}
