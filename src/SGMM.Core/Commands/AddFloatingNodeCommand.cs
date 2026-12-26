using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.Core.Commands;

/// <summary>
/// Crea un nodo libre (sin padre ni rama) en una posición del lienzo. Por defecto es un nodo de texto
/// simple con el tipo «Texto plano».
/// </summary>
/// <remarks>
/// La primera ejecución crea el nodo; al rehacer vuelve el mismo nodo, con el mismo Id, para que las
/// referencias a él (por ejemplo, la selección) sigan siendo válidas.
/// </remarks>
public sealed class AddFloatingNodeCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly string _text;
    private readonly NodeKind _kind;
    private readonly Point2D _position;
    private Node? _node;
    private int _index;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="text">Texto del nuevo nodo.</param>
    /// <param name="position">Posición de su esquina superior izquierda.</param>
    /// <param name="kind">Clase de nodo; por defecto, texto simple.</param>
    /// <exception cref="ArgumentOutOfRangeException">Si la clase no es válida.</exception>
    public AddFloatingNodeCommand(MindMap map, string text, Point2D position, NodeKind kind = NodeKind.PlainText)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(text);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Clase de nodo desconocida.");
        }

        _map = map;
        _text = text;
        _position = position;
        _kind = kind;
    }

    /// <inheritdoc />
    public string Description => Image is not null ? "Insertar imagen"
        : Icon is not null && _text.Length == 0 ? "Insertar icono"
        : _kind == NodeKind.PlainText ? "Insertar texto"
        : "Insertar nodo libre";

    /// <summary>Imagen con la que se crea el nodo; <see langword="null"/> si no tiene.</summary>
    public NodeImage? Image { get; init; }

    /// <summary>Icono con el que se crea el nodo; <see langword="null"/> si no tiene.</summary>
    public IconRef? Icon { get; init; }

    /// <summary>Nodo creado; <see langword="null"/> hasta la primera ejecución.</summary>
    public Node? CreatedNode => _node;

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_node is null)
        {
            var node = _map.AddFloatingNode(_text, _kind);
            node.Position = _position;
            node.Image = Image;
            node.Icon = Icon;
            _node = node;
            _index = _map.IndexOfFloating(node.Id);
        }
        else
        {
            _map.ReattachFloatingLeaf(_node, _index);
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

        if (!_node.IsFloating
            || _map.GetChildren(_node.Id).Count > 0
            || _map.GetConnectorsOf(_node.Id).Count > 0
            || _map.GetGroupsOf(_node.Id).Count > 0
            || _map.Nodes.Any(n => n.Links.Any(l => l.TargetNodeId == _node.Id)))
        {
            throw new InvalidOperationException("El nodo ha cambiado después de crearlo; deshaga antes los cambios posteriores.");
        }

        _map.RemoveNode(_node.Id);
        _applied = false;
    }
}
