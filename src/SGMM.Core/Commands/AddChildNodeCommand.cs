using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Crea un nodo hijo, con su rama, en una posición del lienzo.
/// </summary>
/// <remarks>
/// La primera ejecución crea el nodo; al rehacer se vuelve a colgar el mismo nodo, con el mismo Id,
/// para que las referencias a él (por ejemplo, la selección) sigan siendo válidas.
/// </remarks>
public sealed class AddChildNodeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly string _text;
    private readonly NodeKind _kind;
    private readonly int? _requestedIndex;
    private readonly Point2D _position;
    private Node? _node;
    private Connector? _branch;
    private int _index;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="parentId">Padre del nuevo nodo.</param>
    /// <param name="text">Texto del nuevo nodo.</param>
    /// <param name="position">Posición de su esquina superior izquierda.</param>
    /// <param name="index">Posición entre los hermanos; <see langword="null"/> para añadirlo al final.</param>
    /// <param name="kind">Clase de nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el padre no existe.</exception>
    public AddChildNodeCommand(MindMap map, Guid parentId, string text, Point2D position, int? index = null, NodeKind kind = NodeKind.Standard)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(text);
        map.GetNode(parentId);
        _map = map;
        ParentId = parentId;
        _text = text;
        _position = position;
        _requestedIndex = index;
        _kind = kind;
    }

    /// <inheritdoc />
    public string Description => Image is not null ? "Insertar imagen"
        : Icon is not null && _text.Length == 0 ? "Insertar icono"
        : "Insertar nodo";

    /// <summary>Imagen con la que se crea el nodo; <see langword="null"/> si no tiene.</summary>
    public NodeImage? Image { get; init; }

    /// <summary>Icono con el que se crea el nodo; <see langword="null"/> si no tiene.</summary>
    public IconRef? Icon { get; init; }

    /// <summary>Padre del nuevo nodo.</summary>
    public Guid ParentId { get; }

    /// <summary>Nodo creado; <see langword="null"/> hasta la primera ejecución.</summary>
    public Node? CreatedNode => _node;

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_node is null || _branch is null)
        {
            var node = _map.AddChild(ParentId, _text, _kind, _requestedIndex);
            node.Position = _position;
            node.Image = Image;
            node.Icon = Icon;
            _node = node;
            _branch = _map.FindHierarchicalConnector(node.Id)!;
            _index = IndexOf(_map.GetChildren(ParentId), node.Id);
        }
        else
        {
            _map.ReattachLeaf(_node, _branch, _index);
        }

        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied || _node is null)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        if (_map.GetChildren(_node.Id).Count > 0
            || _map.GetConnectorsOf(_node.Id).Count != 1
            || _map.GetGroupsOf(_node.Id).Count > 0
            || _map.Nodes.Any(n => n.Links.Any(l => l.TargetNodeId == _node.Id)))
        {
            throw new InvalidOperationException("El nodo ha cambiado después de crearlo; deshaga antes los cambios posteriores.");
        }

        _map.RemoveNode(_node.Id);
        _applied = false;
    }

    private static int IndexOf(IReadOnlyList<Node> nodes, Guid id)
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
