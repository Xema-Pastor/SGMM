using SGMM.Core.Styles;

namespace SGMM.Core.Model;

/// <summary>Reconstrucción del mapa a partir de su descripción (<see cref="MapSnapshot"/>) y viceversa.</summary>
public sealed partial class MindMap
{
    /// <summary>
    /// Reconstruye un mapa a partir de su descripción completa, comprobando todas las invariantes del modelo.
    /// </summary>
    /// <param name="snapshot">Descripción del mapa.</param>
    /// <param name="repairs">
    /// Si es <see langword="null"/> (modo estricto), cualquier incoherencia lanza una excepción. Si no,
    /// la reconstrucción es tolerante: corrige lo que puede y añade aquí una descripción de cada corrección.
    /// </param>
    /// <returns>El mapa reconstruido.</returns>
    /// <remarks>
    /// <para>Correcciones del modo tolerante:</para>
    /// <list type="bullet">
    ///   <item>Paleta: se descartan los estilos sin Id o con el Id repetido y se añaden los integrados que falten.</item>
    ///   <item>Estilos que no están en la paleta: se sustituyen por el estilo integrado que corresponde.</item>
    ///   <item>Ids de nodo, conector o grupo repetidos: se asigna un Id nuevo.</item>
    ///   <item>Nodo sin rama: se crea una rama con el estilo predeterminado. Rama en el nodo central o en un nodo libre: se descarta.</item>
    ///   <item>Enlaces a nodos que no existen o al propio nodo: se descartan.</item>
    ///   <item>Conexiones libres entre nodos que no existen o de un nodo consigo mismo: se descartan.</item>
    ///   <item>Grupos: se quitan los miembros que no existen o repetidos, y se descartan los grupos que se quedan vacíos.</item>
    ///   <item>Plantillas de nodo: se descartan las que no son válidas (<see cref="Templates.NodeTemplate.Validate"/>) y las de Id repetido.</item>
    /// </list>
    /// <para>
    /// No modifica ningún mapa existente: crea uno nuevo. Por eso no es un comando que se pueda deshacer.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">Si falta la descripción, el nodo central o los metadatos.</exception>
    /// <exception cref="ArgumentException">En modo estricto, si la descripción tiene alguna incoherencia.</exception>
    public static MindMap Restore(MapSnapshot snapshot, ICollection<string>? repairs = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(snapshot.Root);
        ArgumentNullException.ThrowIfNull(snapshot.Metadata);
        ArgumentNullException.ThrowIfNull(snapshot.Title);

        void Problem(string message)
        {
            if (repairs is null)
            {
                throw new ArgumentException(message, nameof(snapshot));
            }

            repairs.Add(message);
        }

        var palette = StylePalette.Restore(snapshot.NodeTypes, snapshot.ConnectorTypes, snapshot.GroupTypes, Problem);
        var connectorIds = new HashSet<Guid>();

        var rootSnapshot = snapshot.Root;
        if (rootSnapshot.Branch is not null)
        {
            Problem("El nodo central no puede tener rama; se descarta.");
        }

        var root = RestoreNode(rootSnapshot, rootSnapshot.Id, BuiltInStyleIds.CentralNode, palette, Problem, isRoot: true);
        var map = new MindMap(snapshot.Id, snapshot.Title, snapshot.Metadata, root, palette)
        {
            Settings = snapshot.Settings ?? new GeneralSettings(),
            Layout = RestoreLayout(snapshot.Layout, Problem),
        };

        map.RestoreSubtree(rootSnapshot, root.Id, palette, connectorIds, Problem);
        foreach (var floatingSnapshot in snapshot.FloatingNodes ?? [])
        {
            var id = floatingSnapshot.Id;
            if (map._nodes.ContainsKey(id))
            {
                Problem($"El Id de nodo {id} está repetido; se le asigna uno nuevo.");
                id = Guid.NewGuid();
            }

            if (floatingSnapshot.Branch is not null)
            {
                Problem($"El nodo libre {id} no puede tener rama; se descarta.");
            }

            var floating = RestoreNode(floatingSnapshot, id, GetDefaultFloatingNodeTypeId(floatingSnapshot.Kind), palette, Problem);
            map._nodes.Add(id, floating);
            map._childIds.Add(id, []);
            map._floatingIds.Add(id);
            map.RestoreSubtree(floatingSnapshot, id, palette, connectorIds, Problem);
        }

        map.RemoveInvalidLinks(Problem);
        map.RestoreFreeConnectors(snapshot.FreeConnectors, connectorIds, Problem);
        map.RestoreGroups(snapshot.Groups, Problem);
        map.RestoreNodeTemplates(snapshot.NodeTemplates, Problem);
        return map;
    }

    /// <summary>
    /// Devuelve la descripción completa del mapa, a partir de la cual
    /// <see cref="Restore(MapSnapshot, ICollection{string}?)"/> crea un mapa equivalente.
    /// </summary>
    public MapSnapshot ToSnapshot()
    {
        var branches = _connectors.Where(c => c.IsHierarchical).ToDictionary(c => c.TargetId);

        // Se construye de las hojas hacia arriba (preorden recorrido al revés), sin recursión.
        var preorder = new List<Node> { Root };
        CollectDescendants(Root.Id, preorder);
        foreach (var floatingId in _floatingIds)
        {
            preorder.Add(_nodes[floatingId]);
            CollectDescendants(floatingId, preorder);
        }

        var built = new Dictionary<Guid, NodeSnapshot>(preorder.Count);
        for (var i = preorder.Count - 1; i >= 0; i--)
        {
            var node = preorder[i];
            built[node.Id] = new NodeSnapshot
            {
                Id = node.Id,
                Kind = node.Kind,
                Text = node.Text,
                Position = node.Position,
                Size = node.Size,
                NodeTypeId = node.NodeTypeId,
                StyleOverride = node.StyleOverride,
                Links = [.. node.Links],
                Icon = node.Icon,
                Image = node.Image,
                IsCollapsed = node.IsCollapsed,
                BranchLayout = node.BranchLayout,
                Notes = node.Notes,
                Branch = branches.TryGetValue(node.Id, out var branch) ? ToBranchSnapshot(branch) : null,
                Children = [.. _childIds[node.Id].Select(id => built[id])],
            };
        }

        return new MapSnapshot
        {
            Id = Id,
            Title = Title,
            Metadata = Metadata,
            Settings = Settings,
            Layout = Layout,
            NodeTypes = [.. Palette.NodeTypes],
            ConnectorTypes = [.. Palette.ConnectorTypes],
            GroupTypes = [.. Palette.GroupTypes],
            Root = built[Root.Id],
            FloatingNodes = [.. _floatingIds.Select(id => built[id])],
            FreeConnectors = [.. _connectors.Where(c => !c.IsHierarchical).Select(ToConnectorSnapshot)],
            Groups = [.. _groups.Select(g => new GroupSnapshot { Id = g.Id, MemberIds = [.. g.MemberIds], GroupTypeId = g.GroupTypeId, Title = g.Title })],
            NodeTemplates = [.. _templates],
        };
    }

    /// <summary>Reconstruye los descendientes de un nodo ya restaurado.</summary>
    private void RestoreSubtree(NodeSnapshot topSnapshot, Guid topId, StylePalette palette, HashSet<Guid> connectorIds, Action<string> problem)
    {
        // Recorrido iterativo en preorden, para no agotar la pila con árboles muy profundos.
        var pending = new Stack<(NodeSnapshot Snapshot, Guid ParentId)>();
        PushChildrenReversed(topSnapshot, topId, pending);
        while (pending.TryPop(out var entry))
        {
            var nodeSnapshot = entry.Snapshot;
            var id = nodeSnapshot.Id;
            if (_nodes.ContainsKey(id))
            {
                problem($"El Id de nodo {id} está repetido; se le asigna uno nuevo.");
                id = Guid.NewGuid();
            }

            var fallbackType = DefaultNodeTypeId(entry.ParentId == Root.Id, nodeSnapshot.Kind);
            var node = RestoreNode(nodeSnapshot, id, fallbackType, palette, problem);
            node.ParentId = entry.ParentId;
            var branch = RestoreBranch(nodeSnapshot.Branch, entry.ParentId, id, palette, connectorIds, problem);

            _nodes.Add(id, node);
            _childIds.Add(id, []);
            _childIds[entry.ParentId].Add(id);
            _connectors.Add(branch);
            PushChildrenReversed(nodeSnapshot, id, pending);
        }
    }

    private static void PushChildrenReversed(NodeSnapshot parent, Guid parentId, Stack<(NodeSnapshot, Guid)> stack)
    {
        var children = parent.Children ?? [];
        for (var i = children.Count - 1; i >= 0; i--)
        {
            stack.Push((children[i], parentId));
        }
    }

    private static Node RestoreNode(NodeSnapshot snapshot, Guid id, string fallbackTypeId, StylePalette palette, Action<string> problem, bool isRoot = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot.Text);
        var kind = snapshot.Kind;
        if (!Enum.IsDefined(kind))
        {
            problem($"El nodo {id} tiene una clase desconocida ({(int)kind}); se trata como estándar.");
            kind = NodeKind.Standard;
        }

        var typeId = snapshot.NodeTypeId;
        if (palette.FindNodeType(typeId) is null)
        {
            problem($"El nodo {id} usa el estilo «{typeId}», que no está en la paleta; se le asigna «{fallbackTypeId}».");
            typeId = fallbackTypeId;
        }

        var node = new Node(id, kind, snapshot.Text, typeId)
        {
            IsRoot = isRoot,
            Position = snapshot.Position,
            Size = snapshot.Size,
            StyleOverride = snapshot.StyleOverride,
            Icon = snapshot.Icon,
            Image = snapshot.Image,
            IsCollapsed = snapshot.IsCollapsed,
            BranchLayout = RestoreBranchLayout(snapshot.BranchLayout, id, isRoot, problem),
            Notes = snapshot.Notes,
        };

        // Los enlaces a nodos se comprueban al final, cuando ya existen todos los nodos.
        node.LinkList.AddRange(snapshot.Links ?? []);
        return node;
    }

    private static LayoutSettings RestoreLayout(LayoutSettings? layout, Action<string> problem)
    {
        if (layout is null)
        {
            return new LayoutSettings();
        }

        if (!Enum.IsDefined(layout.Kind))
        {
            problem($"La disposición del mapa es desconocida ({(int)layout.Kind}); se usa la libre.");
        }

        var normalized = layout.Normalized();
        if (!normalized.HorizontalSpacing.Equals(layout.HorizontalSpacing) || !normalized.VerticalSpacing.Equals(layout.VerticalSpacing))
        {
            problem($"La separación entre nodos debe estar entre 0 y {LayoutSettings.MaxSpacing}; se corrige.");
        }

        return normalized;
    }

    private static LayoutKind? RestoreBranchLayout(LayoutKind? layout, Guid id, bool isRoot, Action<string> problem)
    {
        if (layout is not LayoutKind kind)
        {
            return null;
        }

        if (isRoot)
        {
            problem("El nodo central no puede tener una disposición propia (es la del mapa); se descarta.");
            return null;
        }

        if (!Enum.IsDefined(kind))
        {
            problem($"El nodo {id} tiene una disposición desconocida ({(int)kind}); sigue la de su padre.");
            return null;
        }

        return kind;
    }

    private static Connector RestoreBranch(
        BranchSnapshot? snapshot,
        Guid parentId,
        Guid nodeId,
        StylePalette palette,
        HashSet<Guid> connectorIds,
        Action<string> problem)
    {
        if (snapshot is null)
        {
            problem($"Al nodo {nodeId} le falta la rama que lo une a su padre; se crea una con el estilo predeterminado.");
            return new Connector(UniqueId(Guid.NewGuid(), connectorIds, "conector", problem), parentId, nodeId, BuiltInStyleIds.HierarchicalConnector, isHierarchical: true);
        }

        var id = UniqueId(snapshot.Id, connectorIds, "conector", problem);
        var typeId = ConnectorTypeOrFallback(snapshot.ConnectorTypeId, BuiltInStyleIds.HierarchicalConnector, $"La rama del nodo {nodeId}", palette, problem);
        var branch = new Connector(id, parentId, nodeId, typeId, isHierarchical: true)
        {
            Label = snapshot.Label,
            StyleOverride = snapshot.StyleOverride,
        };
        branch.ControlPointList.AddRange(snapshot.ControlPoints ?? []);
        return branch;
    }

    private void RemoveInvalidLinks(Action<string> problem)
    {
        foreach (var node in _nodes.Values)
        {
            var links = node.LinkList;
            for (var i = links.Count - 1; i >= 0; i--)
            {
                if (links[i].TargetNodeId is not Guid targetId)
                {
                    continue;
                }

                if (targetId == node.Id)
                {
                    problem($"El nodo {node.Id} tiene un enlace a sí mismo; se descarta.");
                    links.RemoveAt(i);
                }
                else if (!_nodes.ContainsKey(targetId))
                {
                    problem($"El nodo {node.Id} enlaza con el nodo {targetId}, que no existe; se descarta el enlace.");
                    links.RemoveAt(i);
                }
            }
        }
    }

    private void RestoreFreeConnectors(IEnumerable<ConnectorSnapshot>? snapshots, HashSet<Guid> connectorIds, Action<string> problem)
    {
        foreach (var snapshot in snapshots ?? [])
        {
            if (!_nodes.ContainsKey(snapshot.SourceId) || !_nodes.ContainsKey(snapshot.TargetId))
            {
                problem($"La conexión {snapshot.Id} une nodos que no existen; se descarta.");
                continue;
            }

            if (snapshot.SourceId == snapshot.TargetId)
            {
                problem($"La conexión {snapshot.Id} une un nodo consigo mismo; se descarta.");
                continue;
            }

            var id = UniqueId(snapshot.Id, connectorIds, "conector", problem);
            var typeId = ConnectorTypeOrFallback(snapshot.ConnectorTypeId, BuiltInStyleIds.FreeConnector, $"La conexión {id}", Palette, problem);
            var connector = new Connector(id, snapshot.SourceId, snapshot.TargetId, typeId, isHierarchical: false)
            {
                Label = snapshot.Label,
                StyleOverride = snapshot.StyleOverride,
            };
            connector.ControlPointList.AddRange(snapshot.ControlPoints ?? []);
            _connectors.Add(connector);
        }
    }

    private void RestoreGroups(IEnumerable<GroupSnapshot>? snapshots, Action<string> problem)
    {
        var groupIds = new HashSet<Guid>();
        var grouped = new HashSet<Guid>();
        foreach (var snapshot in snapshots ?? [])
        {
            var members = new List<Guid>();
            foreach (var memberId in snapshot.MemberIds ?? [])
            {
                if (!_nodes.ContainsKey(memberId))
                {
                    problem($"El grupo {snapshot.Id} contiene el nodo {memberId}, que no existe; se quita del grupo.");
                }
                else if (members.Contains(memberId))
                {
                    problem($"El grupo {snapshot.Id} repite el nodo {memberId}; se conserva una vez.");
                }
                else if (grouped.Contains(memberId))
                {
                    problem($"El nodo {memberId} está en varios grupos; se conserva solo en el primero y se quita del grupo {snapshot.Id}.");
                }
                else
                {
                    members.Add(memberId);
                }
            }

            if (members.Count == 0)
            {
                problem($"El grupo {snapshot.Id} no tiene miembros válidos; se descarta.");
                continue;
            }

            var id = UniqueId(snapshot.Id, groupIds, "grupo", problem);
            var typeId = snapshot.GroupTypeId;
            if (Palette.FindGroupType(typeId) is null)
            {
                problem($"El grupo {id} usa el estilo «{typeId}», que no está en la paleta; se le asigna «{BuiltInStyleIds.DefaultGroup}».");
                typeId = BuiltInStyleIds.DefaultGroup;
            }

            grouped.UnionWith(members);
            _groups.Add(new Group(id, members, typeId) { Title = snapshot.Title ?? string.Empty });
        }
    }

    private static string ConnectorTypeOrFallback(string typeId, string fallbackTypeId, string owner, StylePalette palette, Action<string> problem)
    {
        if (palette.FindConnectorType(typeId) is not null)
        {
            return typeId;
        }

        problem($"{owner} usa el estilo «{typeId}», que no está en la paleta; se le asigna «{fallbackTypeId}».");
        return fallbackTypeId;
    }

    private static Guid UniqueId(Guid id, HashSet<Guid> used, string kind, Action<string> problem)
    {
        if (used.Add(id))
        {
            return id;
        }

        problem($"El Id de {kind} {id} está repetido; se le asigna uno nuevo.");
        var replacement = Guid.NewGuid();
        used.Add(replacement);
        return replacement;
    }

    private static BranchSnapshot ToBranchSnapshot(Connector branch) => new()
    {
        Id = branch.Id,
        ConnectorTypeId = branch.ConnectorTypeId,
        Label = branch.Label,
        StyleOverride = branch.StyleOverride,
        ControlPoints = [.. branch.ControlPoints],
    };

    private static ConnectorSnapshot ToConnectorSnapshot(Connector connector) => new()
    {
        Id = connector.Id,
        SourceId = connector.SourceId,
        TargetId = connector.TargetId,
        ConnectorTypeId = connector.ConnectorTypeId,
        Label = connector.Label,
        StyleOverride = connector.StyleOverride,
        ControlPoints = [.. connector.ControlPoints],
    };
}
