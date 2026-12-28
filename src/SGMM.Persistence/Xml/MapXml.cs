using System.Xml.Linq;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Xml;

/// <summary>
/// Escritura y lectura de <c>map.xml</c>: título, metadatos, disposición (desde la versión 1.4), árbol de nodos
/// (anidado), nodos libres (cada uno con su subárbol, desde la versión 1.3), conexiones libres, grupos y
/// plantillas de nodo (desde la versión 1.6, en <see cref="TemplatesXml"/>).
/// </summary>
/// <remarks>Los recorridos del árbol son iterativos para admitir mapas muy profundos.</remarks>
internal static class MapXml
{
    private static readonly string[] RootAttributes = ["schemaVersion", "id"];
    private static readonly string[] RootChildren = ["title", "metadata", "layout", "node", "floatingNodes", "connectors", "groups", "nodeTemplates"];
    private static readonly string[] FloatingNodesChildren = ["node"];
    private static readonly string[] MetadataAttributes = ["author", "created", "modified"];
    private static readonly string[] LayoutAttributes = ["kind", "horizontalSpacing", "verticalSpacing"];
    private static readonly string[] NodeAttributes = ["id", "kind", "type", "x", "y", "width", "height", "collapsed", "layout"];
    private static readonly string[] NodeChildren = ["text", "notes", "icon", "image", "style", "links", "branch", "node"];
    private static readonly string[] IconAttributes = ["key", "color", "size", "placement"];
    private static readonly string[] ImageAttributes = ["asset", "naturalWidth", "naturalHeight", "width", "height"];
    private static readonly string[] LinksChildren = ["link"];
    private static readonly string[] LinkAttributes = ["kind", "target", "label"];
    private static readonly string[] BranchAttributes = ["id", "type", "label"];
    private static readonly string[] LineChildren = ["style", "controlPoints"];
    private static readonly string[] ConnectorAttributes = ["id", "source", "target", "type", "label"];
    private static readonly string[] PointsChildren = ["point"];
    private static readonly string[] PointAttributes = ["x", "y"];
    private static readonly string[] ConnectorsChildren = ["connector"];
    private static readonly string[] GroupsChildren = ["group"];
    private static readonly string[] GroupAttributes = ["id", "type", "title"];
    private static readonly string[] GroupChildren = ["member"];
    private static readonly string[] MemberAttributes = ["node"];

    // ───────────────────────────── Escritura ─────────────────────────────

    public static XDocument Write(MapSnapshot map)
    {
        var rootElement = WriteTree(map.Root);
        var floatingNodes = map.FloatingNodes ?? [];

        return new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(
                N("map"),
                new XAttribute("schemaVersion", TmmFormat.CurrentVersion.ToString()),
                new XAttribute("id", Format(map.Id)),
                new XElement(N("title"), Clean(map.Title)),
                new XElement(
                    N("metadata"),
                    new XAttribute("author", Clean(map.Metadata.Author)),
                    new XAttribute("created", Format(map.Metadata.CreatedAt)),
                    new XAttribute("modified", Format(map.Metadata.ModifiedAt))),
                WriteLayout(map.Layout ?? new LayoutSettings()),
                rootElement,
                floatingNodes.Count == 0 ? null : new XElement(N("floatingNodes"), floatingNodes.Select(WriteTree)),
                map.FreeConnectors.Count == 0 ? null : new XElement(N("connectors"), map.FreeConnectors.Select(WriteConnector)),
                map.Groups.Count == 0 ? null : new XElement(N("groups"), map.Groups.Select(WriteGroup)),
                TemplatesXml.Write(map.NodeTemplates ?? [])));
    }

    private static XElement WriteLayout(LayoutSettings layout) => new(
        N("layout"),
        new XAttribute("kind", LayoutKinds.ToXml(layout.Kind)),
        new XAttribute("horizontalSpacing", Format(layout.HorizontalSpacing)),
        new XAttribute("verticalSpacing", Format(layout.VerticalSpacing)));

    /// <summary>Elemento de un nodo con todo su subárbol anidado.</summary>
    private static XElement WriteTree(NodeSnapshot top)
    {
        var topElement = WriteNode(top);
        var pending = new Stack<(NodeSnapshot Node, XElement Element)>();
        pending.Push((top, topElement));
        while (pending.TryPop(out var entry))
        {
            foreach (var child in entry.Node.Children)
            {
                var childElement = WriteNode(child);
                entry.Element.Add(childElement);
                pending.Push((child, childElement));
            }
        }

        return topElement;
    }

    private static XElement WriteNode(NodeSnapshot n) => new(
        N("node"),
        new XAttribute("id", Format(n.Id)),
        new XAttribute("kind", NodeKinds.ToXml(n.Kind)),
        new XAttribute("type", Clean(n.NodeTypeId)),
        new XAttribute("x", Format(n.Position.X)),
        new XAttribute("y", Format(n.Position.Y)),
        n.Size.IsAuto ? null : new XAttribute("width", Format(n.Size.FixedSize.Width)),
        n.Size.IsAuto ? null : new XAttribute("height", Format(n.Size.FixedSize.Height)),
        n.IsCollapsed ? new XAttribute("collapsed", Format(true)) : null,
        n.BranchLayout is LayoutKind layout ? new XAttribute("layout", LayoutKinds.ToXml(layout)) : null,
        new XElement(N("text"), Clean(n.Text)),
        n.Notes is null ? null : new XElement(N("notes"), Clean(n.Notes)),
        n.Icon is null ? null : WriteIcon(n.Icon),
        n.Image is null ? null : WriteImage(n.Image),
        n.StyleOverride is null ? null : new XElement(N("style"), StylesXml.WriteNodeOverride(n.StyleOverride)),
        n.Links.Count == 0 ? null : new XElement(N("links"), n.Links.Select(WriteLink)),
        n.Branch is null ? null : WriteBranch(n.Branch));

    internal static XElement WriteIcon(IconRef icon) => new(
        N("icon"),
        new XAttribute("key", Clean(icon.Key)),
        icon.Color is ColorRgba color ? new XAttribute("color", Format(color)) : null,
        icon.Size.Equals(IconRef.DefaultSize) ? null : new XAttribute("size", Format(icon.Size)),
        icon.Placement == IconPlacement.Left ? null : new XAttribute("placement", IconPlacements.ToXml(icon.Placement)));

    private static XElement WriteImage(NodeImage image) => new(
        N("image"),
        new XAttribute("asset", Clean(image.AssetName)),
        new XAttribute("naturalWidth", Format(image.NaturalSize.Width)),
        new XAttribute("naturalHeight", Format(image.NaturalSize.Height)),
        new XAttribute("width", Format(image.Size.Width)),
        new XAttribute("height", Format(image.Size.Height)));

    private static XElement WriteLink(LinkRef link) => new(
        N("link"),
        new XAttribute("kind", LinkKinds.ToXml(link.Kind)),
        new XAttribute("target", Clean(link.Target)),
        link.Label is null ? null : new XAttribute("label", Clean(link.Label)));

    private static XElement WriteBranch(BranchSnapshot b) => new(
        N("branch"),
        new XAttribute("id", Format(b.Id)),
        new XAttribute("type", Clean(b.ConnectorTypeId)),
        b.Label is null ? null : new XAttribute("label", Clean(b.Label)),
        b.StyleOverride is null ? null : new XElement(N("style"), StylesXml.WriteConnectorOverride(b.StyleOverride)),
        WritePoints(b.ControlPoints));

    private static XElement WriteConnector(ConnectorSnapshot c) => new(
        N("connector"),
        new XAttribute("id", Format(c.Id)),
        new XAttribute("source", Format(c.SourceId)),
        new XAttribute("target", Format(c.TargetId)),
        new XAttribute("type", Clean(c.ConnectorTypeId)),
        c.Label is null ? null : new XAttribute("label", Clean(c.Label)),
        c.StyleOverride is null ? null : new XElement(N("style"), StylesXml.WriteConnectorOverride(c.StyleOverride)),
        WritePoints(c.ControlPoints));

    private static XElement? WritePoints(IReadOnlyList<Point2D> points) =>
        points.Count == 0
            ? null
            : new XElement(
                N("controlPoints"),
                points.Select(p => new XElement(N("point"), new XAttribute("x", Format(p.X)), new XAttribute("y", Format(p.Y)))));

    private static XElement WriteGroup(GroupSnapshot g) => new(
        N("group"),
        new XAttribute("id", Format(g.Id)),
        new XAttribute("type", Clean(g.GroupTypeId)),
        string.IsNullOrEmpty(g.Title) ? null : new XAttribute("title", Clean(g.Title)),
        g.MemberIds.Select(id => new XElement(N("member"), new XAttribute("node", Format(id)))));

    // ───────────────────────────── Lectura ─────────────────────────────

    /// <summary>Lee el mapa sin la paleta ni los ajustes, que están en <c>styles.xml</c>.</summary>
    /// <exception cref="TmmFormatException">Si no hay nodo central.</exception>
    public static MapSnapshot Read(XElement root, PartReader r)
    {
        r.CheckKnown(root, "el mapa", RootAttributes, RootChildren);

        var id = r.Guid(root, "id", "el mapa") ?? Guid.NewGuid();
        var titleElement = root.Element(N("title"));
        if (titleElement is null)
        {
            r.Warn("Falta el título del mapa; se deja vacío.");
        }

        return new MapSnapshot
        {
            Id = id,
            Title = titleElement?.Value ?? string.Empty,
            Metadata = ReadMetadata(root.Element(N("metadata")), r),
            Layout = ReadLayout(root.Element(N("layout")), r),
            Root = ReadRootTree(root, r),
            FloatingNodes = [.. root.Elements(N("floatingNodes"))
                .SelectMany(e => ListItems(e, "node", "la lista de nodos libres", FloatingNodesChildren, r))
                .Select(e => ReadTree(e, [], r))],
            FreeConnectors = [.. root.Elements(N("connectors")).SelectMany(e => ListItems(e, "connector", "la lista de conexiones", ConnectorsChildren, r)).Select(e => ReadConnector(e, r)).OfType<ConnectorSnapshot>()],
            Groups = [.. root.Elements(N("groups")).SelectMany(e => ListItems(e, "group", "la lista de grupos", GroupsChildren, r)).Select(e => ReadGroup(e, r))],
            NodeTemplates = [.. root.Elements(N("nodeTemplates")).SelectMany(e => TemplatesXml.Read(e, r))],
        };
    }

    private static IEnumerable<XElement> ListItems(XElement list, string itemName, string where, string[] known, PartReader r)
    {
        r.CheckKnown(list, where, [], known);
        return list.Elements(N(itemName));
    }

    private static MapMetadata ReadMetadata(XElement? e, PartReader r)
    {
        if (e is null)
        {
            r.Warn("Faltan los metadatos del mapa (autor y fechas).");
            return new MapMetadata(string.Empty, default, default);
        }

        const string where = "los metadatos";
        r.CheckKnown(e, where, MetadataAttributes, []);
        return new MapMetadata(
            PartReader.Optional(e, "author") ?? string.Empty,
            ReadDate(e, "created", where, r),
            ReadDate(e, "modified", where, r));
    }

    /// <summary>
    /// Disposición del mapa. Si falta (archivos anteriores a la 1.4), es la libre, para que ningún nodo
    /// cambie de sitio al abrir el mapa. Los valores fuera de rango los corrige el modelo, que avisa.
    /// </summary>
    private static LayoutSettings ReadLayout(XElement? e, PartReader r)
    {
        var defaults = new LayoutSettings();
        if (e is null)
        {
            return defaults;
        }

        const string where = "la disposición del mapa";
        r.CheckKnown(e, where, LayoutAttributes, []);
        return new LayoutSettings
        {
            Kind = r.Enum(e, "kind", LayoutKinds, where, defaults.Kind),
            HorizontalSpacing = r.Double(e, "horizontalSpacing", where, defaults.HorizontalSpacing),
            VerticalSpacing = r.Double(e, "verticalSpacing", where, defaults.VerticalSpacing),
        };
    }

    private static DateTimeOffset ReadDate(XElement e, string attribute, string where, PartReader r)
    {
        var text = PartReader.Optional(e, attribute);
        if (text is not null && TryParseDateTime(text, out var value))
        {
            return value;
        }

        r.Warn($"Falta o no es válida la fecha «{attribute}» {De(where)}.");
        return default;
    }

    private static NodeSnapshot ReadRootTree(XElement mapElement, PartReader r)
    {
        var topLevel = mapElement.Elements(N("node")).ToList();
        if (topLevel.Count == 0)
        {
            throw new TmmFormatException(TmmErrorKind.Corrupt, $"{r.Part} no contiene el nodo central.");
        }

        var extras = topLevel.Skip(1).ToList();
        if (extras.Count > 0)
        {
            r.Warn($"Hay {extras.Count} nodos fuera del nodo central; se cuelgan de él.");
        }

        return ReadTree(topLevel[0], extras, r);
    }

    /// <summary>Lee un nodo con su subárbol; <paramref name="extras"/> se añaden como últimos hijos suyos.</summary>
    private static NodeSnapshot ReadTree(XElement top, List<XElement> extras, PartReader r)
    {
        // Preorden: cada elemento con el índice de su padre en la lista (-1 para el de arriba).
        var items = new List<(XElement Element, int Parent)>();
        var pending = new Stack<(XElement Element, int Parent)>();
        pending.Push((top, -1));
        while (pending.TryPop(out var entry))
        {
            var index = items.Count;
            items.Add(entry);
            var children = entry.Element.Elements(N("node"));
            if (index == 0)
            {
                children = children.Concat(extras);
            }

            foreach (var child in children.Reverse())
            {
                pending.Push((child, index));
            }
        }

        var own = items.Select(i => ReadNodeOwn(i.Element, r)).ToArray();

        // Se ensamblan de las hojas hacia arriba: al recorrer el preorden al revés, cada nodo está
        // completo antes que su padre; los hijos se acumulan al revés y se reordenan al final.
        var childLists = new List<NodeSnapshot>?[items.Count];
        NodeSnapshot? result = null;
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var children = childLists[i];
            children?.Reverse();
            var node = children is null ? own[i] : own[i] with { Children = children };
            var parent = items[i].Parent;
            if (parent >= 0)
            {
                (childLists[parent] ??= []).Add(node);
            }
            else
            {
                result = node;
            }
        }

        return result!;
    }

    private static NodeSnapshot ReadNodeOwn(XElement e, PartReader r)
    {
        var id = r.Guid(e, "id", "un nodo") ?? NewId(r, "un nodo");
        var where = $"el nodo {id}";
        r.CheckKnown(e, where, NodeAttributes, NodeChildren);

        var textElement = e.Element(N("text"));
        if (textElement is null)
        {
            r.Warn($"Falta el texto {De(where)}; se deja vacío.");
        }

        return new NodeSnapshot
        {
            Id = id,
            Kind = r.Enum(e, "kind", NodeKinds, where, NodeKind.Standard),
            Text = textElement?.Value ?? string.Empty,
            NodeTypeId = PartReader.Optional(e, "type") ?? string.Empty,
            Position = new Point2D(r.Double(e, "x", where, 0), r.Double(e, "y", where, 0)),
            Size = ReadSize(e, where, r),
            IsCollapsed = r.Bool(e, "collapsed", where, false),
            BranchLayout = r.OptionalEnum(e, "layout", LayoutKinds, where),
            Notes = e.Element(N("notes"))?.Value,
            Icon = ReadIcon(e.Element(N("icon")), where, r),
            Image = ReadImage(e.Element(N("image")), where, r),
            StyleOverride = e.Element(N("style")) is { } style ? StylesXml.ReadNodeOverride(style, $"el estilo local {De(where)}", r) : null,
            Links = e.Element(N("links")) is { } links ? ReadLinks(links, where, r) : [],
            Branch = e.Element(N("branch")) is { } branch ? ReadBranch(branch, where, r) : null,
        };
    }

    internal static NodeSize ReadSize(XElement e, string where, PartReader r)
    {
        var width = r.OptionalDouble(e, "width", where);
        var height = r.OptionalDouble(e, "height", where);
        if (width is null && height is null)
        {
            return NodeSize.Auto;
        }

        if (width is > 0 and < double.PositiveInfinity && height is > 0 and < double.PositiveInfinity)
        {
            return NodeSize.Fixed(new Size2D(width.Value, height.Value));
        }

        r.Warn($"El tamaño fijo {De(where)} no es válido; se usa tamaño automático.");
        return NodeSize.Auto;
    }

    internal static IconRef? ReadIcon(XElement? e, string where, PartReader r)
    {
        if (e is null)
        {
            return null;
        }

        var iconWhere = $"el icono {De(where)}";
        r.CheckKnown(e, iconWhere, IconAttributes, []);
        var key = PartReader.Optional(e, "key");
        if (string.IsNullOrWhiteSpace(key))
        {
            r.Warn($"El icono {De(where)} no tiene clave; se descarta.");
            return null;
        }

        var size = r.Double(e, "size", iconWhere, IconRef.DefaultSize);
        if (!(size >= IconRef.MinSize && size <= IconRef.MaxSize))
        {
            r.Warn($"El tamaño {De(iconWhere)} debe estar entre {Format(IconRef.MinSize)} y {Format(IconRef.MaxSize)}; se corrige.");
            size = new IconRef(key) { Size = size }.ClampedSize;
        }

        return new IconRef(key)
        {
            Color = r.OptionalColor(e, "color", iconWhere),
            Size = size,
            Placement = r.Enum(e, "placement", IconPlacements, iconWhere, IconPlacement.Left),
        };
    }

    /// <summary>
    /// Imagen de un nodo (desde la versión 1.5). Sin nombre de adjunto válido se descarta; con tamaños que
    /// no sirven se corrigen a partir de los que sí sirven.
    /// </summary>
    private static NodeImage? ReadImage(XElement? e, string where, PartReader r)
    {
        if (e is null)
        {
            return null;
        }

        var imageWhere = $"la imagen {De(where)}";
        r.CheckKnown(e, imageWhere, ImageAttributes, []);
        var asset = PartReader.Optional(e, "asset");
        if (!TmmDocument.IsValidAssetName(asset))
        {
            r.Warn($"La imagen {De(where)} no indica un adjunto válido; se descarta.");
            return null;
        }

        var natural = ReadPositiveSize(e, "naturalWidth", "naturalHeight", imageWhere, r);
        var size = ReadPositiveSize(e, "width", "height", imageWhere, r);
        if (natural is null && size is null)
        {
            r.Warn($"La imagen {De(where)} no tiene un tamaño válido; se descarta.");
            return null;
        }

        if (natural is null || size is null)
        {
            r.Warn($"Falta un tamaño válido {De(imageWhere)}; se usa el otro.");
        }

        var image = new NodeImage(asset!, natural ?? size!.Value, size ?? natural!.Value);
        // Se tolera la diferencia de redondeo de un archivo escrito a mano o por otra versión.
        var clamped = image.WithWidth(image.Size.Width);
        if (!Close(clamped.Size.Width, image.Size.Width) || !Close(clamped.Size.Height, image.Size.Height))
        {
            r.Warn($"El tamaño {De(imageWhere)} no mantiene la proporción o se sale de los límites; se corrige.");
            return clamped;
        }

        return image;
    }

    private static bool Close(double a, double b) => Math.Abs(a - b) <= 1e-6 * Math.Max(1, Math.Max(Math.Abs(a), Math.Abs(b)));

    private static Size2D? ReadPositiveSize(XElement e, string widthAttribute, string heightAttribute, string where, PartReader r)
    {
        var width = r.OptionalDouble(e, widthAttribute, where);
        var height = r.OptionalDouble(e, heightAttribute, where);
        return width is > 0 and < double.PositiveInfinity && height is > 0 and < double.PositiveInfinity
            ? new Size2D(width.Value, height.Value)
            : null;
    }

    private static List<LinkRef> ReadLinks(XElement e, string where, PartReader r)
    {
        r.CheckKnown(e, $"los enlaces {De(where)}", [], LinksChildren);
        var result = new List<LinkRef>();
        foreach (var linkElement in e.Elements(N("link")))
        {
            var linkWhere = $"un enlace {De(where)}";
            r.CheckKnown(linkElement, linkWhere, LinkAttributes, []);
            var kindText = PartReader.Optional(linkElement, "kind");
            var target = PartReader.Optional(linkElement, "target");
            var label = PartReader.Optional(linkElement, "label");
            if (kindText is null || !LinkKinds.TryParse(kindText, out var kind))
            {
                r.Warn(kindText is null
                    ? $"Se descarta {linkWhere}: le falta la clase."
                    : $"Se descarta {linkWhere}: la clase «{kindText}» no se reconoce.");
            }
            else if (string.IsNullOrWhiteSpace(target))
            {
                r.Warn($"Se descarta {linkWhere}: le falta el destino.");
            }
            else if (kind == LinkKind.Node)
            {
                if (Guid.TryParseExact(target, "D", out var nodeId))
                {
                    result.Add(LinkRef.ToNode(nodeId, label));
                }
                else
                {
                    r.Warn($"Se descarta {linkWhere}: «{target}» no es un identificador de nodo.");
                }
            }
            else
            {
                result.Add(LinkRef.ToExternal(kind, target, label));
            }
        }

        return result;
    }

    private static BranchSnapshot ReadBranch(XElement e, string nodeWhere, PartReader r)
    {
        var where = $"la rama {De(nodeWhere)}";
        r.CheckKnown(e, where, BranchAttributes, LineChildren);
        return new BranchSnapshot
        {
            Id = r.Guid(e, "id", where) ?? NewId(r, where),
            ConnectorTypeId = PartReader.Optional(e, "type") ?? string.Empty,
            Label = PartReader.Optional(e, "label"),
            StyleOverride = e.Element(N("style")) is { } style ? StylesXml.ReadConnectorOverride(style, $"el estilo local {De(where)}", r) : null,
            ControlPoints = ReadPoints(e.Element(N("controlPoints")), where, r),
        };
    }

    private static ConnectorSnapshot? ReadConnector(XElement e, PartReader r)
    {
        var id = r.Guid(e, "id", "una conexión") ?? NewId(r, "una conexión");
        var where = $"la conexión {id}";
        r.CheckKnown(e, where, ConnectorAttributes, LineChildren);
        var source = r.Guid(e, "source", where);
        var target = r.Guid(e, "target", where);
        if (source is null || target is null)
        {
            r.Warn($"Se descarta {where}: le falta el origen o el destino.");
            return null;
        }

        return new ConnectorSnapshot
        {
            Id = id,
            SourceId = source.Value,
            TargetId = target.Value,
            ConnectorTypeId = PartReader.Optional(e, "type") ?? string.Empty,
            Label = PartReader.Optional(e, "label"),
            StyleOverride = e.Element(N("style")) is { } style ? StylesXml.ReadConnectorOverride(style, $"el estilo local {De(where)}", r) : null,
            ControlPoints = ReadPoints(e.Element(N("controlPoints")), where, r),
        };
    }

    private static List<Point2D> ReadPoints(XElement? e, string where, PartReader r)
    {
        if (e is null)
        {
            return [];
        }

        var pointsWhere = $"los puntos de control {De(where)}";
        r.CheckKnown(e, pointsWhere, [], PointsChildren);
        var result = new List<Point2D>();
        foreach (var point in e.Elements(N("point")))
        {
            r.CheckKnown(point, pointsWhere, PointAttributes, []);
            var x = r.OptionalDouble(point, "x", pointsWhere);
            var y = r.OptionalDouble(point, "y", pointsWhere);
            if (x is null || y is null)
            {
                r.Warn($"Se descarta un punto de control incompleto {De(where)}.");
                continue;
            }

            result.Add(new Point2D(x.Value, y.Value));
        }

        return result;
    }

    private static GroupSnapshot ReadGroup(XElement e, PartReader r)
    {
        var id = r.Guid(e, "id", "un grupo") ?? NewId(r, "un grupo");
        var where = $"el grupo {id}";
        r.CheckKnown(e, where, GroupAttributes, GroupChildren);
        var members = new List<Guid>();
        foreach (var member in e.Elements(N("member")))
        {
            r.CheckKnown(member, $"un miembro {De(where)}", MemberAttributes, []);
            if (r.Guid(member, "node", $"un miembro {De(where)}") is { } nodeId)
            {
                members.Add(nodeId);
            }
        }

        return new GroupSnapshot
        {
            Id = id,
            MemberIds = members,
            GroupTypeId = PartReader.Optional(e, "type") ?? string.Empty,
            Title = PartReader.Optional(e, "title") ?? string.Empty,
        };
    }

    private static Guid NewId(PartReader r, string where)
    {
        var id = Guid.NewGuid();
        r.Warn($"Se asigna el identificador nuevo {id} a {where}.");
        return id;
    }
}
