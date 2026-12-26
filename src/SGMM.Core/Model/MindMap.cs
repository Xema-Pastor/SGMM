using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using SGMM.Core.Styles;

namespace SGMM.Core.Model;

/// <summary>
/// Mapa mental: raíz del agregado del modelo de dominio.
/// </summary>
/// <remarks>
/// <para>Invariantes que mantiene esta clase:</para>
/// <list type="bullet">
///   <item>Hay exactamente un nodo central (<see cref="Root"/>), que no se puede borrar.</item>
///   <item>
///     Además del central, puede haber nodos libres (<see cref="FloatingNodes"/>): sin padre ni rama,
///     colocados donde se quiera en el lienzo. Pueden tener hijos.
///   </item>
///   <item>Los nodos forman un bosque: no hay ciclos y todo nodo llega al central o a un nodo libre.</item>
///   <item>Cada nodo que tiene padre tiene exactamente un conector jerárquico, desde su padre.</item>
///   <item>Los conectores solo unen nodos que existen. Los grupos solo contienen nodos y nunca están vacíos.</item>
///   <item>Los enlaces a nodos siempre apuntan a nodos que existen.</item>
///   <item>Todo estilo al que se refiere un elemento existe en la <see cref="Palette"/> del mapa.</item>
/// </list>
/// <para>
/// Las consultas son públicas. Las operaciones que modifican el mapa son internas: desde fuera
/// de Core solo se podrá modificar mediante comandos que se pueden deshacer.
/// </para>
/// </remarks>
public sealed partial class MindMap
{
    private readonly Dictionary<Guid, Node> _nodes = [];
    private readonly Dictionary<Guid, List<Guid>> _childIds = [];
    private readonly List<Connector> _connectors = [];
    private readonly List<Group> _groups = [];
    private readonly List<Guid> _floatingIds = [];

    private MindMap(Guid id, string title, MapMetadata metadata, Node root, StylePalette palette)
    {
        Id = id;
        Title = title;
        Metadata = metadata;
        Root = root;
        Palette = palette;
        _nodes.Add(root.Id, root);
        _childIds.Add(root.Id, []);
        Connectors = new ReadOnlyCollection<Connector>(_connectors);
        Groups = new ReadOnlyCollection<Group>(_groups);
    }

    /// <summary>Identificador único del mapa.</summary>
    public Guid Id { get; }

    /// <summary>Título del mapa.</summary>
    public string Title { get; internal set; }

    /// <summary>Autor y fechas.</summary>
    public MapMetadata Metadata { get; internal set; }

    /// <summary>Paleta de estilos propia del mapa.</summary>
    public StylePalette Palette { get; }

    /// <summary>Ajustes generales: fondo, cuadrícula y tema de menús.</summary>
    public GeneralSettings Settings { get; internal set; } = new();

    /// <summary>Disposición del mapa y separación entre nodos.</summary>
    public LayoutSettings Layout { get; internal set; } = new();

    /// <summary>Nodo central, único y obligatorio.</summary>
    public Node Root { get; }

    /// <summary>Todos los nodos del mapa, incluido el central.</summary>
    public IReadOnlyCollection<Node> Nodes => _nodes.Values;

    /// <summary>Conectores: ramas (padre-hijo) y conexiones libres.</summary>
    public IReadOnlyList<Connector> Connectors { get; }

    /// <summary>Grupos.</summary>
    public IReadOnlyList<Group> Groups { get; }

    /// <summary>Nodos libres (sin padre ni rama, distintos del central), en orden.</summary>
    public IReadOnlyList<Node> FloatingNodes => [.. _floatingIds.Select(id => _nodes[id])];

    /// <summary>
    /// Crea un mapa nuevo con un único nodo central, cuyo texto es el título, y la paleta de estilos inicial.
    /// </summary>
    /// <param name="title">Título del mapa.</param>
    /// <param name="author">Autor.</param>
    /// <param name="timeProvider">Reloj para las fechas; por defecto, el del sistema.</param>
    public static MindMap Create(string title, string author, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(author);

        var now = (timeProvider ?? TimeProvider.System).GetUtcNow();
        var root = new Node(Guid.NewGuid(), NodeKind.Standard, title, BuiltInStyleIds.CentralNode) { IsRoot = true };
        return new MindMap(Guid.NewGuid(), title, new MapMetadata(author, now, now), root, StylePalette.CreateDefault());
    }

    // ───────────────────────────── Consultas ─────────────────────────────

    /// <summary>Indica si el mapa contiene el nodo.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public bool ContainsNode(Guid nodeId) => _nodes.ContainsKey(nodeId);

    /// <summary>Devuelve un nodo por su Id.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public Node GetNode(Guid nodeId) =>
        _nodes.TryGetValue(nodeId, out var node) ? node : throw NodeNotFound(nodeId);

    /// <summary>Busca un nodo por su Id.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <param name="node">El nodo, si existe.</param>
    public bool TryGetNode(Guid nodeId, [NotNullWhen(true)] out Node? node) => _nodes.TryGetValue(nodeId, out node);

    /// <summary>Hijos directos de un nodo, en orden.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public IReadOnlyList<Node> GetChildren(Guid nodeId) => [.. ChildIdsOf(nodeId).Select(id => _nodes[id])];

    /// <summary>Todos los descendientes de un nodo en preorden, sin incluir el propio nodo.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public IReadOnlyList<Node> GetDescendants(Guid nodeId)
    {
        var result = new List<Node>();
        CollectDescendants(nodeId, result);
        return result;
    }

    /// <summary>
    /// Ruta desde el nodo hasta el principio de su árbol: el primer elemento es el propio nodo y el
    /// último, el nodo central o el nodo libre del que cuelga.
    /// </summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public IReadOnlyList<Node> GetPathToRoot(Guid nodeId)
    {
        var path = new List<Node>();
        var current = GetNode(nodeId);
        path.Add(current);
        while (current.ParentId is Guid parentId)
        {
            current = _nodes[parentId];
            path.Add(current);
        }

        return path;
    }

    /// <summary>Profundidad del nodo: 0 para el central y los nodos libres, 1 para sus hijos, etc.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public int GetDepth(Guid nodeId) => GetPathToRoot(nodeId).Count - 1;

    /// <summary>Indica si <paramref name="nodeId"/> es descendiente (a cualquier nivel) de <paramref name="ancestorId"/>.</summary>
    /// <param name="nodeId">Posible descendiente.</param>
    /// <param name="ancestorId">Posible antepasado.</param>
    /// <exception cref="KeyNotFoundException">Si <paramref name="nodeId"/> no existe.</exception>
    public bool IsDescendantOf(Guid nodeId, Guid ancestorId)
    {
        var current = GetNode(nodeId);
        while (current.ParentId is Guid parentId)
        {
            if (parentId == ancestorId)
            {
                return true;
            }

            current = _nodes[parentId];
        }

        return false;
    }

    /// <summary>
    /// Indica si el nodo está oculto porque algún antepasado suyo tiene la rama plegada
    /// (<see cref="Node.IsCollapsed"/>). El propio nodo plegado sigue visible; se ocultan sus descendientes.
    /// </summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public bool IsHidden(Guid nodeId)
    {
        var current = GetNode(nodeId);
        while (current.ParentId is Guid parentId)
        {
            current = _nodes[parentId];
            if (current.IsCollapsed)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Indica si el nodo se puede colgar de <paramref name="newParentId"/>: ambos existen,
    /// el nodo no es el central y el nuevo padre no es el propio nodo ni uno de sus descendientes.
    /// </summary>
    /// <param name="nodeId">Nodo que se mueve.</param>
    /// <param name="newParentId">Nuevo padre.</param>
    public bool CanReparent(Guid nodeId, Guid newParentId) =>
        TryGetNode(nodeId, out var node)
        && !node.IsRoot
        && ContainsNode(newParentId)
        && newParentId != nodeId
        && !IsDescendantOf(newParentId, nodeId);

    /// <summary>Conector jerárquico que une el nodo con su padre; <see langword="null"/> para el central.</summary>
    /// <param name="nodeId">Id del nodo hijo.</param>
    public Connector? FindHierarchicalConnector(Guid nodeId) =>
        _connectors.FirstOrDefault(c => c.IsHierarchical && c.TargetId == nodeId);

    /// <summary>Conectores (jerárquicos y libres) que tocan el nodo.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public IReadOnlyList<Connector> GetConnectorsOf(Guid nodeId) => [.. _connectors.Where(c => c.Touches(nodeId))];

    /// <summary>Grupos de los que forma parte el nodo.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public IReadOnlyList<Group> GetGroupsOf(Guid nodeId) => [.. _groups.Where(g => g.MemberIds.Contains(nodeId))];

    /// <summary>Grupo al que pertenece el nodo; <see langword="null"/> si no está en ninguno.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public Group? GetGroupOf(Guid nodeId) => _groups.Find(g => g.MemberIds.Contains(nodeId));

    /// <summary>Busca un conector por su Id.</summary>
    /// <param name="connectorId">Id del conector.</param>
    /// <returns>El conector, o <see langword="null"/> si no existe.</returns>
    public Connector? FindConnector(Guid connectorId) => _connectors.Find(c => c.Id == connectorId);

    /// <summary>
    /// Estilo con el que se dibuja el nodo: el de la paleta con sus cambios locales aplicados.
    /// </summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public NodeType GetEffectiveStyle(Guid nodeId)
    {
        var node = GetNode(nodeId);
        return RequireNodeType(node.NodeTypeId).With(node.StyleOverride);
    }

    /// <summary>
    /// Tipo de nodo que recibe un hijo nuevo de <paramref name="parentId"/>: «Texto plano» si es de
    /// texto simple; si no, «Principal» para los hijos del nodo central y «Secundario» para los demás.
    /// </summary>
    /// <param name="parentId">Padre del nodo.</param>
    /// <param name="kind">Clase del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el padre no existe.</exception>
    public string GetDefaultNodeTypeId(Guid parentId, NodeKind kind) =>
        DefaultNodeTypeId(GetNode(parentId).IsRoot, kind);

    /// <summary>
    /// Tipo de nodo que recibe un nodo libre nuevo: «Texto plano» si es de texto simple y «Principal» si es estándar.
    /// </summary>
    /// <param name="kind">Clase del nodo.</param>
    public static string GetDefaultFloatingNodeTypeId(NodeKind kind) =>
        kind == NodeKind.PlainText ? BuiltInStyleIds.PlainTextNode : BuiltInStyleIds.MainNode;

    /// <summary>
    /// Tipo de nodo que corresponde al lugar que ocupa el nodo (véase <see cref="GetDefaultNodeTypeId"/>
    /// y <see cref="GetDefaultFloatingNodeTypeId"/>) si fuera de la clase indicada.
    /// </summary>
    /// <param name="node">Nodo del mapa (no el central).</param>
    /// <param name="kind">Clase.</param>
    internal string DefaultNodeTypeIdFor(Node node, NodeKind kind) =>
        node.ParentId is Guid parentId ? GetDefaultNodeTypeId(parentId, kind) : GetDefaultFloatingNodeTypeId(kind);

    /// <summary>
    /// Tipo de conector que recibe la rama de un hijo nuevo de <paramref name="parentId"/>: el de la
    /// rama del padre, para que una rama conserve su aspecto al crecer, o «Jerárquico» si el padre es
    /// el nodo central.
    /// </summary>
    /// <param name="parentId">Padre del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el padre no existe.</exception>
    public string GetDefaultBranchTypeId(Guid parentId)
    {
        GetNode(parentId);
        return FindHierarchicalConnector(parentId)?.ConnectorTypeId ?? BuiltInStyleIds.HierarchicalConnector;
    }

    /// <summary>
    /// Disposición con la que se colocan los hijos de un nodo: la propia del nodo
    /// (<see cref="Node.BranchLayout"/>) o, si no tiene, la del antepasado más cercano que la tenga; si
    /// ninguno la tiene, la del mapa (<see cref="LayoutSettings.Kind"/>).
    /// </summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <exception cref="KeyNotFoundException">Si el nodo no existe.</exception>
    public LayoutKind GetChildrenLayout(Guid nodeId)
    {
        for (Guid? id = nodeId; id is Guid current;)
        {
            var node = GetNode(current);
            if (!node.IsRoot && node.BranchLayout is LayoutKind own)
            {
                return own;
            }

            id = node.ParentId;
        }

        return Layout.Kind;
    }

    /// <summary>Número de nodos que usan el tipo indicado.</summary>
    /// <param name="nodeTypeId">Id del tipo.</param>
    public int CountNodesOfType(string nodeTypeId) => _nodes.Values.Count(n => n.NodeTypeId == nodeTypeId);

    /// <summary>Número de conectores (ramas y conexiones libres) que usan el tipo indicado.</summary>
    /// <param name="connectorTypeId">Id del tipo.</param>
    public int CountConnectorsOfType(string connectorTypeId) => _connectors.Count(c => c.ConnectorTypeId == connectorTypeId);

    /// <summary>
    /// Estilo con el que se dibuja el conector: el de la paleta con sus cambios locales aplicados.
    /// </summary>
    /// <param name="connector">Conector del mapa.</param>
    public ConnectorType GetEffectiveStyle(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        return RequireConnectorType(connector.ConnectorTypeId).With(connector.StyleOverride);
    }

    // ─────────────── Modificaciones (solo para comandos de Core) ───────────────

    /// <summary>
    /// Crea un hijo de <paramref name="parentId"/> y su conector jerárquico, con el tipo de
    /// <see cref="GetDefaultBranchTypeId"/>.
    /// </summary>
    /// <param name="parentId">Padre.</param>
    /// <param name="text">Texto del nuevo nodo.</param>
    /// <param name="kind">Clase de nodo.</param>
    /// <param name="index">Posición entre los hermanos; <see langword="null"/> para añadirlo al final.</param>
    /// <param name="nodeTypeId">Estilo de la paleta; por defecto, el que corresponde a <paramref name="kind"/>.</param>
    internal Node AddChild(Guid parentId, string text, NodeKind kind = NodeKind.Standard, int? index = null, string? nodeTypeId = null)
    {
        var siblings = ChildIdsOf(parentId);
        var insertAt = ResolveInsertIndex(index, siblings.Count);
        var typeId = nodeTypeId ?? GetDefaultNodeTypeId(parentId, kind);
        RequireNodeType(typeId);
        var node = new Node(Guid.NewGuid(), kind, text, typeId) { ParentId = parentId };
        var connector = new Connector(Guid.NewGuid(), parentId, node.Id, GetDefaultBranchTypeId(parentId), isHierarchical: true);

        _nodes.Add(node.Id, node);
        _childIds.Add(node.Id, []);
        siblings.Insert(insertAt, node.Id);
        _connectors.Add(connector);
        return node;
    }

    /// <summary>
    /// Vuelve a colgar de su padre un nodo hoja que salió del mapa, con su conector jerárquico.
    /// Lo usan los comandos para rehacer una creación sin cambiar los Id.
    /// </summary>
    /// <param name="node">Nodo, con <see cref="Node.ParentId"/> apuntando al padre.</param>
    /// <param name="branch">Su conector jerárquico, que va del padre al nodo.</param>
    /// <param name="index">Posición entre los hermanos.</param>
    /// <exception cref="InvalidOperationException">Si el nodo ya está en el mapa o los datos no son coherentes.</exception>
    internal void ReattachLeaf(Node node, Connector branch, int index)
    {
        ArgumentNullException.ThrowIfNull(node);
        ArgumentNullException.ThrowIfNull(branch);
        if (node.ParentId is not Guid parentId)
        {
            throw new InvalidOperationException("El nodo central no se puede volver a colgar.");
        }

        if (_nodes.ContainsKey(node.Id))
        {
            throw new InvalidOperationException($"El nodo {node.Id} ya está en el mapa.");
        }

        if (!branch.IsHierarchical || branch.SourceId != parentId || branch.TargetId != node.Id)
        {
            throw new InvalidOperationException("El conector no es la rama que une el nodo con su padre.");
        }

        var siblings = ChildIdsOf(parentId);
        var insertAt = ResolveInsertIndex(index, siblings.Count);
        RequireNodeType(node.NodeTypeId);

        _nodes.Add(node.Id, node);
        _childIds.Add(node.Id, []);
        siblings.Insert(insertAt, node.Id);
        _connectors.Add(branch);
    }

    /// <summary>Crea un nodo libre.</summary>
    /// <param name="text">Texto.</param>
    /// <param name="kind">Clase de nodo.</param>
    /// <param name="nodeTypeId">Estilo de la paleta; por defecto, <see cref="GetDefaultFloatingNodeTypeId"/>.</param>
    /// <param name="index">Posición en la lista de nodos libres; <see langword="null"/> para el final.</param>
    internal Node AddFloatingNode(string text, NodeKind kind = NodeKind.PlainText, string? nodeTypeId = null, int? index = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        var typeId = nodeTypeId ?? GetDefaultFloatingNodeTypeId(kind);
        RequireNodeType(typeId);
        var insertAt = ResolveInsertIndex(index, _floatingIds.Count);
        var node = new Node(Guid.NewGuid(), kind, text, typeId);
        _nodes.Add(node.Id, node);
        _childIds.Add(node.Id, []);
        _floatingIds.Insert(insertAt, node.Id);
        return node;
    }

    /// <summary>
    /// Vuelve a poner en el mapa un nodo libre sin hijos que salió de él. Lo usan los comandos para
    /// rehacer una creación sin cambiar los Id.
    /// </summary>
    /// <param name="node">Nodo libre.</param>
    /// <param name="index">Posición en la lista de nodos libres.</param>
    /// <exception cref="InvalidOperationException">Si el nodo ya está en el mapa o tiene padre.</exception>
    internal void ReattachFloatingLeaf(Node node, int index)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (!node.IsFloating)
        {
            throw new InvalidOperationException("Solo se puede volver a poner un nodo libre.");
        }

        if (_nodes.ContainsKey(node.Id))
        {
            throw new InvalidOperationException($"El nodo {node.Id} ya está en el mapa.");
        }

        var insertAt = ResolveInsertIndex(index, _floatingIds.Count);
        RequireNodeType(node.NodeTypeId);
        _nodes.Add(node.Id, node);
        _childIds.Add(node.Id, []);
        _floatingIds.Insert(insertAt, node.Id);
    }

    /// <summary>
    /// Cuelga un nodo libre (con su subárbol) de un padre, con la rama indicada.
    /// </summary>
    /// <param name="nodeId">Nodo libre.</param>
    /// <param name="parentId">Nuevo padre.</param>
    /// <param name="index">Posición entre los hijos del padre; <see langword="null"/> para el final.</param>
    /// <param name="branch">Rama nueva, del padre al nodo, que aún no está en el mapa.</param>
    /// <param name="connectorIndex">Posición de la rama en la lista de conectores; <see langword="null"/> para el final.</param>
    /// <exception cref="InvalidOperationException">Si el nodo no es libre, la rama no encaja o se crearía un ciclo.</exception>
    internal void AttachFloating(Guid nodeId, Guid parentId, int? index, Connector branch, int? connectorIndex = null)
    {
        ArgumentNullException.ThrowIfNull(branch);
        var node = GetNode(nodeId);
        if (!node.IsFloating)
        {
            throw new InvalidOperationException("Solo se puede colgar de otro nodo un nodo libre.");
        }

        var siblings = ChildIdsOf(parentId);
        if (parentId == nodeId || IsDescendantOf(parentId, nodeId))
        {
            throw new InvalidOperationException("Un nodo no se puede colgar de sí mismo ni de uno de sus descendientes: se crearía un ciclo.");
        }

        if (!branch.IsHierarchical || branch.SourceId != parentId || branch.TargetId != nodeId || _connectors.Contains(branch))
        {
            throw new InvalidOperationException("El conector no es una rama nueva que une el nodo con su padre.");
        }

        RequireConnectorType(branch.ConnectorTypeId);
        var insertAt = ResolveInsertIndex(index, siblings.Count);
        var branchAt = ResolveInsertIndex(connectorIndex, _connectors.Count);
        _floatingIds.Remove(nodeId);
        siblings.Insert(insertAt, nodeId);
        node.ParentId = parentId;
        _connectors.Insert(branchAt, branch);
    }

    /// <summary>
    /// Suelta un nodo de su padre: pasa a ser un nodo libre (con su subárbol) y su rama sale del mapa.
    /// </summary>
    /// <param name="nodeId">Nodo con padre.</param>
    /// <param name="floatingIndex">Posición en la lista de nodos libres; <see langword="null"/> para el final.</param>
    /// <returns>El padre que tenía, su posición entre los hermanos, la rama quitada y la posición de la rama entre los conectores.</returns>
    /// <exception cref="InvalidOperationException">Si el nodo no tiene padre.</exception>
    internal (Guid ParentId, int Index, Connector Branch, int ConnectorIndex) Detach(Guid nodeId, int? floatingIndex = null)
    {
        var node = GetNode(nodeId);
        if (node.ParentId is not Guid parentId)
        {
            throw new InvalidOperationException("El nodo no cuelga de ningún otro.");
        }

        var branch = FindHierarchicalConnector(nodeId)
            ?? throw new InvalidOperationException($"Falta el conector jerárquico del nodo {nodeId}.");
        var insertAt = ResolveInsertIndex(floatingIndex, _floatingIds.Count);
        var siblings = _childIds[parentId];
        var index = siblings.IndexOf(nodeId);
        var connectorIndex = _connectors.IndexOf(branch);

        siblings.RemoveAt(index);
        _connectors.RemoveAt(connectorIndex);
        node.ParentId = null;
        _floatingIds.Insert(insertAt, nodeId);
        return (parentId, index, branch, connectorIndex);
    }

    /// <summary>Posición de un nodo libre en <see cref="FloatingNodes"/>; -1 si no es libre.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public int IndexOfFloating(Guid nodeId) => _floatingIds.IndexOf(nodeId);

    /// <summary>Crea una conexión libre entre dos nodos distintos.</summary>
    /// <param name="sourceId">Nodo de origen.</param>
    /// <param name="targetId">Nodo de destino.</param>
    /// <param name="connectorTypeId">Tipo visual; por defecto, el conector libre.</param>
    /// <param name="label">Etiqueta opcional.</param>
    internal Connector AddConnector(Guid sourceId, Guid targetId, string? connectorTypeId = null, string? label = null)
    {
        EnsureNodeExists(sourceId);
        EnsureNodeExists(targetId);
        if (sourceId == targetId)
        {
            throw new InvalidOperationException("Un conector no puede unir un nodo consigo mismo.");
        }

        var typeId = connectorTypeId ?? BuiltInStyleIds.FreeConnector;
        RequireConnectorType(typeId);
        var connector = new Connector(Guid.NewGuid(), sourceId, targetId, typeId, isHierarchical: false)
        {
            Label = label,
        };
        _connectors.Add(connector);
        return connector;
    }

    /// <summary>Añade un enlace al final de la lista de enlaces de un nodo.</summary>
    /// <param name="nodeId">Nodo que recibe el enlace.</param>
    /// <param name="link">Enlace. Si apunta a un nodo, este debe existir y no puede ser el propio nodo.</param>
    internal void AddLink(Guid nodeId, LinkRef link)
    {
        ArgumentNullException.ThrowIfNull(link);
        var node = GetNode(nodeId);
        if (link.TargetNodeId is Guid targetId)
        {
            EnsureNodeExists(targetId);
            if (targetId == nodeId)
            {
                throw new InvalidOperationException("Un nodo no puede enlazarse a sí mismo.");
            }
        }

        node.LinkList.Add(link);
    }

    /// <summary>Crea un grupo con los nodos indicados.</summary>
    /// <param name="memberIds">Nodos miembros; al menos uno, sin repetir y que no estén ya en otro grupo.</param>
    /// <param name="groupTypeId">Tipo visual; por defecto, el grupo predeterminado.</param>
    /// <exception cref="InvalidOperationException">Si no hay miembros o alguno ya está en un grupo.</exception>
    internal Group AddGroup(IEnumerable<Guid> memberIds, string? groupTypeId = null)
    {
        var group = CreateGroup(memberIds, groupTypeId);
        _groups.Add(group);
        return group;
    }

    /// <summary>
    /// Prepara un grupo nuevo, comprobado, sin añadirlo al mapa (véase <see cref="InsertGroup"/>).
    /// </summary>
    /// <param name="memberIds">Nodos miembros; al menos uno, sin repetir y que no estén ya en otro grupo.</param>
    /// <param name="groupTypeId">Tipo visual; por defecto, el grupo predeterminado.</param>
    internal Group CreateGroup(IEnumerable<Guid> memberIds, string? groupTypeId = null)
    {
        ArgumentNullException.ThrowIfNull(memberIds);
        var members = memberIds.ToList();
        if (members.Count == 0)
        {
            throw new InvalidOperationException("Un grupo debe tener al menos un miembro.");
        }

        if (members.Distinct().Count() != members.Count)
        {
            throw new ArgumentException("Un grupo no puede repetir miembros.", nameof(memberIds));
        }

        foreach (var memberId in members)
        {
            EnsureNodeExists(memberId);
            if (GetGroupOf(memberId) is not null)
            {
                throw new InvalidOperationException($"El nodo {memberId} ya está en un grupo: un nodo solo puede estar en uno.");
            }
        }

        var typeId = groupTypeId ?? BuiltInStyleIds.DefaultGroup;
        RequireGroupType(typeId);
        return new Group(Guid.NewGuid(), members, typeId);
    }

    /// <summary>
    /// Pone en el mapa un grupo que no está en él (creado con <see cref="CreateGroup"/> o quitado con
    /// <see cref="RemoveGroup"/>), con los miembros que tiene.
    /// </summary>
    /// <param name="index">Posición en la lista de grupos; se acota a su longitud.</param>
    /// <param name="group">Grupo.</param>
    /// <exception cref="InvalidOperationException">
    /// Si el grupo ya está en el mapa, está vacío, alguno de sus miembros no existe o ya está en otro grupo.
    /// </exception>
    internal void InsertGroup(int index, Group group)
    {
        ArgumentNullException.ThrowIfNull(group);
        if (_groups.Contains(group) || _groups.Exists(g => g.Id == group.Id))
        {
            throw new InvalidOperationException($"El grupo {group.Id} ya está en el mapa.");
        }

        if (group.MemberIds.Count == 0)
        {
            throw new InvalidOperationException("Un grupo debe tener al menos un miembro.");
        }

        foreach (var memberId in group.MemberIds)
        {
            EnsureNodeExists(memberId);
            if (GetGroupOf(memberId) is not null)
            {
                throw new InvalidOperationException($"El nodo {memberId} ya está en un grupo: un nodo solo puede estar en uno.");
            }
        }

        RequireGroupType(group.GroupTypeId);
        _groups.Insert(Math.Clamp(index, 0, _groups.Count), group);
    }

    /// <summary>Quita un grupo del mapa, sin tocar sus nodos. El grupo conserva sus miembros.</summary>
    /// <param name="group">Grupo del mapa.</param>
    /// <returns>Posición que ocupaba en la lista de grupos.</returns>
    /// <exception cref="InvalidOperationException">Si el grupo no está en el mapa.</exception>
    internal int RemoveGroup(Group group)
    {
        ArgumentNullException.ThrowIfNull(group);
        var index = _groups.IndexOf(group);
        if (index < 0)
        {
            throw new InvalidOperationException($"El grupo {group.Id} no está en el mapa.");
        }

        _groups.RemoveAt(index);
        return index;
    }

    /// <summary>
    /// Cambia los miembros de un grupo del mapa. Los nuevos no pueden estar en otro grupo.
    /// </summary>
    /// <param name="group">Grupo del mapa.</param>
    /// <param name="memberIds">Miembros nuevos; al menos uno y sin repetir.</param>
    internal void SetGroupMembers(Group group, IEnumerable<Guid> memberIds)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(memberIds);
        if (!_groups.Contains(group))
        {
            throw new InvalidOperationException($"El grupo {group.Id} no está en el mapa.");
        }

        var members = memberIds.ToList();
        if (members.Count == 0 || members.Distinct().Count() != members.Count)
        {
            throw new InvalidOperationException("Un grupo necesita al menos un miembro, sin repetir.");
        }

        foreach (var memberId in members)
        {
            EnsureNodeExists(memberId);
            if (GetGroupOf(memberId) is { } other && other != group)
            {
                throw new InvalidOperationException($"El nodo {memberId} ya está en otro grupo.");
            }
        }

        group.MemberList.Clear();
        group.MemberList.AddRange(members);
    }

    /// <summary>Busca un grupo por su Id.</summary>
    /// <param name="groupId">Id del grupo.</param>
    /// <exception cref="KeyNotFoundException">Si no existe.</exception>
    public Group GetGroup(Guid groupId) =>
        _groups.Find(g => g.Id == groupId) ?? throw new KeyNotFoundException($"El mapa no contiene el grupo {groupId}.");

    /// <summary>Posición del grupo en <see cref="Groups"/>; -1 si no está en el mapa.</summary>
    /// <param name="group">Grupo.</param>
    public int IndexOfGroup(Group group) => _groups.IndexOf(group);

    /// <summary>Indica si el mapa contiene el grupo.</summary>
    /// <param name="groupId">Id del grupo.</param>
    public bool ContainsGroup(Guid groupId) => _groups.Exists(g => g.Id == groupId);

    /// <summary>
    /// Borra un nodo con todos sus descendientes, los conectores que los tocan, los enlaces de otros
    /// nodos que apuntan a ellos y los grupos que se quedan vacíos.
    /// </summary>
    /// <param name="nodeId">Nodo que se borra.</param>
    /// <returns>Todo lo que ha salido del mapa.</returns>
    /// <exception cref="InvalidOperationException">Si es el nodo central.</exception>
    internal NodeRemoval RemoveNode(Guid nodeId)
    {
        var node = GetNode(nodeId);
        if (node.IsRoot)
        {
            throw new InvalidOperationException("El nodo central no se puede borrar.");
        }

        var removedNodes = new List<Node> { node };
        CollectDescendants(nodeId, removedNodes);
        var removedIds = removedNodes.Select(n => n.Id).ToHashSet();

        var parentId = node.ParentId;
        var siblings = parentId is Guid p ? _childIds[p] : _floatingIds;
        var indexInParent = siblings.IndexOf(nodeId);
        siblings.RemoveAt(indexInParent);
        foreach (var id in removedIds)
        {
            _nodes.Remove(id);
            _childIds.Remove(id);
        }

        var removedConnectors = new List<Connector>();
        var connectorIndices = new List<int>();
        for (var i = 0; i < _connectors.Count; i++)
        {
            var connector = _connectors[i];
            if (removedIds.Contains(connector.SourceId) || removedIds.Contains(connector.TargetId))
            {
                removedConnectors.Add(connector);
                connectorIndices.Add(i);
            }
        }

        _connectors.RemoveAll(c => removedIds.Contains(c.SourceId) || removedIds.Contains(c.TargetId));

        var removedGroups = new List<Group>();
        var removedGroupIndices = new List<int>();
        var shrunkGroupIds = new List<Guid>();
        var groupMembersBefore = new List<(Group, Guid[])>();
        for (var i = 0; i < _groups.Count; i++)
        {
            var group = _groups[i];
            if (!group.MemberList.Exists(removedIds.Contains))
            {
                continue;
            }

            groupMembersBefore.Add((group, group.MemberList.ToArray()));
            group.MemberList.RemoveAll(removedIds.Contains);
            if (group.MemberList.Count == 0)
            {
                removedGroups.Add(group);
                removedGroupIndices.Add(i);
            }
            else
            {
                shrunkGroupIds.Add(group.Id);
            }
        }

        _groups.RemoveAll(g => g.MemberList.Count == 0);

        var removedLinks = new List<RemovedLink>();
        foreach (var remaining in _nodes.Values)
        {
            var links = remaining.LinkList;
            for (var i = links.Count - 1; i >= 0; i--)
            {
                if (links[i].TargetNodeId is Guid targetId && removedIds.Contains(targetId))
                {
                    removedLinks.Add(new RemovedLink(remaining.Id, i, links[i]));
                    links.RemoveAt(i);
                }
            }
        }

        // Se recorrieron hacia atrás para borrar; se devuelven en orden ascendente de posición.
        removedLinks.Reverse();

        return new NodeRemoval(parentId, indexInParent, removedNodes, removedConnectors, removedGroups, shrunkGroupIds, removedLinks)
        {
            ConnectorIndices = connectorIndices,
            RemovedGroupIndices = removedGroupIndices,
            GroupMembersBefore = groupMembersBefore,
        };
    }

    /// <summary>
    /// Deshace un borrado: vuelve a poner en el mapa, en las mismas posiciones, todo lo que salió con
    /// <see cref="RemoveNode(Guid)"/>. El mapa debe estar como quedó justo después de ese borrado.
    /// </summary>
    /// <param name="removal">Resultado del borrado.</param>
    /// <exception cref="InvalidOperationException">Si el mapa ya no está como quedó tras el borrado.</exception>
    internal void RestoreRemoval(NodeRemoval removal)
    {
        ArgumentNullException.ThrowIfNull(removal);
        if (removal.Nodes.Count == 0
            || removal.ConnectorIndices.Count != removal.Connectors.Count
            || removal.RemovedGroupIndices.Count != removal.RemovedGroups.Count)
        {
            throw new InvalidOperationException("El resultado del borrado está incompleto.");
        }

        var siblings = removal.ParentId is Guid parentId ? _childIds.GetValueOrDefault(parentId) : _floatingIds;
        if (siblings is null
            || removal.IndexInParent < 0
            || removal.IndexInParent > siblings.Count
            || removal.Nodes.Any(n => _nodes.ContainsKey(n.Id))
            || removal.ConnectorIndices.Select((index, i) => index - i).Any(free => free < 0 || free > _connectors.Count)
            || removal.RemovedGroupIndices.Select((index, i) => index - i).Any(free => free < 0 || free > _groups.Count)
            || removal.RemovedGroups.Any(_groups.Contains)
            || removal.GroupMembersBefore.Any(g => !removal.RemovedGroups.Contains(g.Group) && !_groups.Contains(g.Group))
            || removal.RemovedLinks.Any(l => !_nodes.ContainsKey(l.OwnerNodeId)))
        {
            throw new InvalidOperationException("El mapa ha cambiado después del borrado; deshaga antes los cambios posteriores.");
        }

        foreach (var node in removal.Nodes)
        {
            _nodes.Add(node.Id, node);
            _childIds.Add(node.Id, []);
        }

        // Los nodos están en preorden: al añadir cada uno al final de la lista de su padre se
        // recupera el orden original de los hermanos.
        for (var i = 1; i < removal.Nodes.Count; i++)
        {
            var node = removal.Nodes[i];
            _childIds[node.ParentId!.Value].Add(node.Id);
        }

        siblings.Insert(removal.IndexInParent, removal.Nodes[0].Id);

        // En orden ascendente: cada uno vuelve a la posición que tenía.
        for (var i = 0; i < removal.Connectors.Count; i++)
        {
            _connectors.Insert(removal.ConnectorIndices[i], removal.Connectors[i]);
        }

        foreach (var (group, membersBefore) in removal.GroupMembersBefore)
        {
            group.MemberList.Clear();
            group.MemberList.AddRange(membersBefore);
        }

        for (var i = 0; i < removal.RemovedGroups.Count; i++)
        {
            _groups.Insert(removal.RemovedGroupIndices[i], removal.RemovedGroups[i]);
        }

        // Para cada nodo, sus enlaces están en orden ascendente de posición.
        foreach (var link in removal.RemovedLinks)
        {
            _nodes[link.OwnerNodeId].LinkList.Insert(link.Index, link.Link);
        }
    }

    /// <summary>Quita una conexión libre del mapa.</summary>
    /// <param name="connector">Conexión libre.</param>
    /// <returns>La posición que ocupaba en la lista de conectores.</returns>
    /// <exception cref="InvalidOperationException">Si es una rama o no está en el mapa.</exception>
    internal int RemoveFreeConnector(Connector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        if (connector.IsHierarchical)
        {
            throw new InvalidOperationException("Las ramas no se pueden quitar: se quitan al borrar su nodo.");
        }

        var index = _connectors.IndexOf(connector);
        if (index < 0)
        {
            throw new InvalidOperationException($"El conector {connector.Id} no está en el mapa.");
        }

        _connectors.RemoveAt(index);
        return index;
    }

    /// <summary>Vuelve a poner en el mapa una conexión libre que se había quitado.</summary>
    /// <param name="connector">Conexión libre.</param>
    /// <param name="index">Posición en la lista de conectores.</param>
    /// <exception cref="InvalidOperationException">Si es una rama, ya está en el mapa o une nodos que no existen.</exception>
    internal void InsertFreeConnector(Connector connector, int index)
    {
        ArgumentNullException.ThrowIfNull(connector);
        if (connector.IsHierarchical)
        {
            throw new InvalidOperationException("Las ramas no se pueden insertar sueltas.");
        }

        if (_connectors.Contains(connector) || _connectors.Exists(c => c.Id == connector.Id))
        {
            throw new InvalidOperationException($"El conector {connector.Id} ya está en el mapa.");
        }

        if (!_nodes.ContainsKey(connector.SourceId) || !_nodes.ContainsKey(connector.TargetId))
        {
            throw new InvalidOperationException("La conexión une nodos que ya no están en el mapa.");
        }

        _connectors.Insert(ResolveInsertIndex(index, _connectors.Count), connector);
    }

    /// <summary>
    /// Cuelga un nodo (con su subárbol) de otro padre, o lo cambia de posición entre sus hermanos.
    /// Actualiza su conector jerárquico.
    /// </summary>
    /// <param name="nodeId">Nodo que se mueve.</param>
    /// <param name="newParentId">Nuevo padre (puede ser el actual, para reordenar).</param>
    /// <param name="index">Posición entre los nuevos hermanos, contada sin el propio nodo; <see langword="null"/> para el final.</param>
    /// <exception cref="InvalidOperationException">Si es el nodo central o si se crearía un ciclo.</exception>
    internal void Reparent(Guid nodeId, Guid newParentId, int? index = null)
    {
        var node = GetNode(nodeId);
        if (node.ParentId is not Guid oldParentId)
        {
            throw new InvalidOperationException(node.IsRoot
                ? "El nodo central no se puede colgar de otro nodo."
                : "Un nodo libre se cuelga de otro con AttachFloating.");
        }

        var newSiblings = ChildIdsOf(newParentId);
        if (newParentId == nodeId || IsDescendantOf(newParentId, nodeId))
        {
            throw new InvalidOperationException("Un nodo no se puede colgar de sí mismo ni de uno de sus descendientes: se crearía un ciclo.");
        }

        var countWithoutNode = newSiblings.Count - (oldParentId == newParentId ? 1 : 0);
        var insertAt = ResolveInsertIndex(index, countWithoutNode);

        _childIds[oldParentId].Remove(nodeId);
        newSiblings.Insert(insertAt, nodeId);
        node.ParentId = newParentId;

        var connector = FindHierarchicalConnector(nodeId)
            ?? throw new InvalidOperationException($"Falta el conector jerárquico del nodo {nodeId}.");
        connector.SourceId = newParentId;
    }

    // ───────────────────────────── Auxiliares ─────────────────────────────

    private List<Guid> ChildIdsOf(Guid nodeId) =>
        _childIds.TryGetValue(nodeId, out var ids) ? ids : throw NodeNotFound(nodeId);

    private void CollectDescendants(Guid nodeId, List<Node> result)
    {
        // Recorrido iterativo en preorden, para no agotar la pila con árboles muy profundos.
        var pending = new Stack<Guid>();
        PushChildrenReversed(ChildIdsOf(nodeId), pending);
        while (pending.TryPop(out var id))
        {
            result.Add(_nodes[id]);
            PushChildrenReversed(_childIds[id], pending);
        }
    }

    private static void PushChildrenReversed(List<Guid> children, Stack<Guid> stack)
    {
        for (var i = children.Count - 1; i >= 0; i--)
        {
            stack.Push(children[i]);
        }
    }

    private NodeType RequireNodeType(string id) =>
        Palette.FindNodeType(id) ?? throw new KeyNotFoundException($"La paleta no tiene el estilo de nodo «{id}».");

    private ConnectorType RequireConnectorType(string id) =>
        Palette.FindConnectorType(id) ?? throw new KeyNotFoundException($"La paleta no tiene el estilo de conector «{id}».");

    private GroupType RequireGroupType(string id) =>
        Palette.FindGroupType(id) ?? throw new KeyNotFoundException($"La paleta no tiene el estilo de grupo «{id}».");

    private void EnsureNodeExists(Guid nodeId)
    {
        if (!_nodes.ContainsKey(nodeId))
        {
            throw NodeNotFound(nodeId);
        }
    }

    private static string DefaultNodeTypeId(bool parentIsRoot, NodeKind kind) =>
        kind == NodeKind.PlainText ? BuiltInStyleIds.PlainTextNode
        : parentIsRoot ? BuiltInStyleIds.MainNode
        : BuiltInStyleIds.SecondaryNode;

    private static int ResolveInsertIndex(int? index, int count)
    {
        if (index is not int i)
        {
            return count;
        }

        return i < 0 || i > count
            ? throw new ArgumentOutOfRangeException(nameof(index), i, $"La posición debe estar entre 0 y {count}.")
            : i;
    }

    private static KeyNotFoundException NodeNotFound(Guid nodeId) => new($"El mapa no contiene el nodo {nodeId}.");
}
