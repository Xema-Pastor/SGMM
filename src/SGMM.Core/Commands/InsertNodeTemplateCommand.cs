using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Templates;

namespace SGMM.Core.Commands;

/// <summary>
/// Inserta en el mapa una copia de la estructura de una plantilla de nodo, como un único paso de deshacer.
/// </summary>
/// <remarks>
/// <para>
/// El nodo superior se cuelga del padre indicado (o queda como nodo libre si no hay padre) y sus
/// descendientes se cuelgan de él con la misma forma que en la plantilla. Cada nodo toma el texto y las
/// notas de la plantilla, con los marcadores <c>{clave}</c> sustituidos por los valores de los atributos
/// (<see cref="NodeTemplate.Fill"/>), y su clase, estilo, cambios locales, tamaño e icono.
/// </para>
/// <para>
/// La plantilla se copia al preparar el comando: cambiarla o quitarla después no afecta a lo que se
/// inserta. Al deshacer se quitan los nodos; al rehacer vuelven los mismos, con los mismos Id.
/// </para>
/// </remarks>
public sealed class InsertNodeTemplateCommand : IUndoableCommand
{
    private readonly MindMap _map;
    private readonly NodeTemplate _template;
    private readonly IReadOnlyDictionary<string, string> _values;
    private readonly Point2D _position;
    private readonly int? _index;
    private readonly List<Node> _created = [];
    private NodeRemoval? _removal;
    private bool _applied;

    /// <summary>Prepara el comando.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="templateId">Id de una plantilla del mapa.</param>
    /// <param name="parentId">Padre del nodo superior; <see langword="null"/> para insertarlo como nodo libre.</param>
    /// <param name="position">Punto donde se inserta: la esquina superior izquierda del nodo superior, antes de su desplazamiento.</param>
    /// <param name="values">Valor de cada atributo; los que falten toman su valor predeterminado.</param>
    /// <param name="index">Posición entre los hermanos (o entre los nodos libres); <see langword="null"/> para el final.</param>
    /// <exception cref="KeyNotFoundException">Si la plantilla o el padre no existen.</exception>
    public InsertNodeTemplateCommand(
        MindMap map,
        string templateId,
        Guid? parentId,
        Point2D position,
        IReadOnlyDictionary<string, string>? values = null,
        int? index = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(templateId);
        _template = map.FindNodeTemplate(templateId)
            ?? throw new KeyNotFoundException($"El mapa no tiene la plantilla «{templateId}».");
        if (parentId is Guid parent)
        {
            map.GetNode(parent);
        }

        _map = map;
        ParentId = parentId;
        _position = position;
        _values = _template.ResolveValues(values);
        _index = index;
    }

    /// <inheritdoc />
    public string Description => $"Insertar la plantilla «{_template.Name}»";

    /// <summary>Padre del nodo superior; <see langword="null"/> si se inserta como nodo libre.</summary>
    public Guid? ParentId { get; }

    /// <summary>Plantilla que se inserta, tal como era al preparar el comando.</summary>
    public NodeTemplate Template => _template;

    /// <summary>Nodo superior creado; <see langword="null"/> hasta la primera ejecución.</summary>
    public Node? CreatedRoot => _created.Count > 0 ? _created[0] : null;

    /// <summary>Todos los nodos creados, en preorden; vacío hasta la primera ejecución.</summary>
    public IReadOnlyList<Node> CreatedNodes => _created;

    /// <inheritdoc />
    public void Execute()
    {
        if (_applied)
        {
            throw new InvalidOperationException("El comando ya está aplicado.");
        }

        if (_removal is not null)
        {
            _map.RestoreRemoval(_removal);
            _removal = null;
        }
        else
        {
            try
            {
                Build();
            }
            catch
            {
                if (_created.Count > 0)
                {
                    _map.RemoveNode(_created[0].Id);
                }

                _created.Clear();
                throw;
            }
        }

        _applied = true;
    }

    /// <inheritdoc />
    public void Undo()
    {
        if (!_applied || _created.Count == 0)
        {
            throw new InvalidOperationException("El comando no está aplicado.");
        }

        _removal = _map.RemoveNode(_created[0].Id);
        _applied = false;
    }

    private void Build()
    {
        // Preorden sin recursión: cada nodo de la plantilla con el nodo del mapa del que cuelga.
        var pending = new Stack<(TemplateNode Source, Node? Parent)>();
        pending.Push((_template.Root, null));
        while (pending.TryPop(out var entry))
        {
            var (source, parent) = entry;
            var node = Create(source, parent);
            _created.Add(node);
            var children = source.Children ?? [];
            for (var i = children.Count - 1; i >= 0; i--)
            {
                if (children[i] is { } child)
                {
                    pending.Push((child, node));
                }
            }
        }
    }

    private Node Create(TemplateNode source, Node? parent)
    {
        var kind = Enum.IsDefined(source.Kind) ? source.Kind : NodeKind.Standard;
        var text = NodeTemplate.Fill(source.Text ?? string.Empty, _values);
        var typeId = source.NodeTypeId is { } id && _map.Palette.FindNodeType(id) is not null ? id : null;
        Node node;
        Point2D origin;
        if (parent is not null)
        {
            node = _map.AddChild(parent.Id, text, kind, null, typeId);
            origin = parent.Position;
        }
        else if (ParentId is Guid parentId)
        {
            node = _map.AddChild(parentId, text, kind, _index, typeId);
            origin = _position;
        }
        else
        {
            node = _map.AddFloatingNode(text, kind, typeId, _index);
            origin = _position;
        }

        node.Position = origin.Offset(source.Offset.X, source.Offset.Y);
        node.Size = source.Size;
        node.StyleOverride = source.StyleOverride;
        node.Icon = source.Icon;
        node.Notes = source.Notes is null ? null : NodeTemplate.Fill(source.Notes, _values);
        return node;
    }
}
