using System.Xml.Linq;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Templates;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Xml;

/// <summary>
/// Escritura y lectura de las plantillas de nodo de <c>map.xml</c> (elemento <c>&lt;nodeTemplates&gt;</c>, desde
/// la versión 1.6). Los nodos de una plantilla son elementos <c>&lt;templateNode&gt;</c> anidados: no tienen
/// identificador ni rama, y su posición es un desplazamiento (<c>dx</c>, <c>dy</c>) respecto de su padre.
/// </summary>
/// <remarks>Los recorridos son iterativos para admitir estructuras muy profundas.</remarks>
internal static class TemplatesXml
{
    private static readonly string[] ListChildren = ["nodeTemplate"];
    private static readonly string[] TemplateAttributes = ["id", "name"];
    private static readonly string[] TemplateChildren = ["description", "attributes", "templateNode"];
    private static readonly string[] AttributesChildren = ["attribute"];
    private static readonly string[] AttributeAttributes = ["key", "name", "default"];
    private static readonly string[] NodeAttributes = ["kind", "type", "dx", "dy", "width", "height"];
    private static readonly string[] NodeChildren = ["text", "notes", "icon", "style", "templateNode"];

    /// <summary>Elemento <c>&lt;nodeTemplates&gt;</c>; <see langword="null"/> si no hay plantillas.</summary>
    public static XElement? Write(IReadOnlyList<NodeTemplate> templates) =>
        templates.Count == 0 ? null : new XElement(N("nodeTemplates"), templates.Select(WriteTemplate));

    private static XElement WriteTemplate(NodeTemplate t) => new(
        N("nodeTemplate"),
        new XAttribute("id", Clean(t.Id)),
        new XAttribute("name", Clean(t.Name)),
        string.IsNullOrEmpty(t.Description) ? null : new XElement(N("description"), Clean(t.Description)),
        t.Attributes.Count == 0 ? null : new XElement(N("attributes"), t.Attributes.Select(WriteAttribute)),
        WriteTree(t.Root));

    private static XElement WriteAttribute(TemplateAttribute a) => new(
        N("attribute"),
        new XAttribute("key", Clean(a.Key)),
        new XAttribute("name", Clean(a.Name)),
        string.IsNullOrEmpty(a.DefaultValue) ? null : new XAttribute("default", Clean(a.DefaultValue)));

    private static XElement WriteTree(TemplateNode top)
    {
        var topElement = WriteNode(top);
        var pending = new Stack<(TemplateNode Node, XElement Element)>();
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

    private static XElement WriteNode(TemplateNode n) => new(
        N("templateNode"),
        new XAttribute("kind", NodeKinds.ToXml(n.Kind)),
        n.NodeTypeId is null ? null : new XAttribute("type", Clean(n.NodeTypeId)),
        new XAttribute("dx", Format(n.Offset.X)),
        new XAttribute("dy", Format(n.Offset.Y)),
        n.Size.IsAuto ? null : new XAttribute("width", Format(n.Size.FixedSize.Width)),
        n.Size.IsAuto ? null : new XAttribute("height", Format(n.Size.FixedSize.Height)),
        new XElement(N("text"), Clean(n.Text)),
        n.Notes is null ? null : new XElement(N("notes"), Clean(n.Notes)),
        n.Icon is null ? null : MapXml.WriteIcon(n.Icon),
        n.StyleOverride is null ? null : new XElement(N("style"), StylesXml.WriteNodeOverride(n.StyleOverride)));

    // ───────────────────────────── Lectura ─────────────────────────────

    /// <summary>
    /// Lee las plantillas de un elemento <c>&lt;nodeTemplates&gt;</c>. Se descartan, con un aviso, las que no
    /// tienen nodos o no son válidas; las repetidas las descarta el modelo al reconstruir el mapa.
    /// </summary>
    public static IEnumerable<NodeTemplate> Read(XElement list, PartReader r)
    {
        r.CheckKnown(list, "la lista de plantillas", [], ListChildren);
        foreach (var e in list.Elements(N("nodeTemplate")))
        {
            if (ReadTemplate(e, r) is { } template)
            {
                yield return template;
            }
        }
    }

    private static NodeTemplate? ReadTemplate(XElement e, PartReader r)
    {
        var id = PartReader.Optional(e, "id") ?? string.Empty;
        var where = $"la plantilla «{id}»";
        r.CheckKnown(e, where, TemplateAttributes, TemplateChildren);
        var nodes = e.Elements(N("templateNode")).ToList();
        if (nodes.Count == 0)
        {
            r.Warn($"Se descarta {where}: no tiene nodos.");
            return null;
        }

        if (nodes.Count > 1)
        {
            r.Warn($"{Capitalize(where)} tiene {nodes.Count} nodos superiores; se conserva el primero.");
        }

        var template = new NodeTemplate
        {
            Id = id,
            Name = r.Required(e, "name", where, id),
            Description = e.Element(N("description"))?.Value,
            Attributes = [.. e.Elements(N("attributes")).SelectMany(a => ReadAttributes(a, where, r))],
            Root = ReadTree(nodes[0], where, r),
        };

        if (template.Validate() is [var problem, ..])
        {
            r.Warn($"{problem} Se descarta.");
            return null;
        }

        return template;
    }

    private static IEnumerable<TemplateAttribute> ReadAttributes(XElement list, string where, PartReader r)
    {
        var listWhere = $"los atributos {De(where)}";
        r.CheckKnown(list, listWhere, [], AttributesChildren);
        foreach (var e in list.Elements(N("attribute")))
        {
            r.CheckKnown(e, listWhere, AttributeAttributes, []);
            var key = PartReader.Optional(e, "key") ?? string.Empty;
            yield return new TemplateAttribute(key, r.Required(e, "name", $"el atributo «{key}» {De(where)}", key), PartReader.Optional(e, "default") ?? string.Empty);
        }
    }

    /// <summary>Lee la estructura de una plantilla, de las hojas hacia arriba y sin recursión.</summary>
    private static TemplateNode ReadTree(XElement top, string where, PartReader r)
    {
        var items = new List<(XElement Element, int Parent)>();
        var pending = new Stack<(XElement Element, int Parent)>();
        pending.Push((top, -1));
        while (pending.TryPop(out var entry))
        {
            var index = items.Count;
            items.Add(entry);

            // Con más nodos de los que admite la plantilla ya se va a descartar: no se sigue leyendo.
            if (items.Count > NodeTemplate.MaxNodes)
            {
                break;
            }

            foreach (var child in entry.Element.Elements(N("templateNode")).Reverse())
            {
                pending.Push((child, index));
            }
        }

        var own = items.Select(i => ReadNodeOwn(i.Element, where, r)).ToArray();
        var childLists = new List<TemplateNode>?[items.Count];
        TemplateNode? result = null;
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

    private static TemplateNode ReadNodeOwn(XElement e, string templateWhere, PartReader r)
    {
        var where = $"un nodo {De(templateWhere)}";
        r.CheckKnown(e, where, NodeAttributes, NodeChildren);
        return new TemplateNode
        {
            Kind = r.Enum(e, "kind", NodeKinds, where, NodeKind.Standard),
            NodeTypeId = PartReader.Optional(e, "type"),
            Offset = new Point2D(r.Double(e, "dx", where, 0), r.Double(e, "dy", where, 0)),
            Size = MapXml.ReadSize(e, where, r),
            Text = e.Element(N("text"))?.Value ?? string.Empty,
            Notes = e.Element(N("notes"))?.Value,
            Icon = MapXml.ReadIcon(e.Element(N("icon")), where, r),
            StyleOverride = e.Element(N("style")) is { } style ? StylesXml.ReadNodeOverride(style, $"el estilo local {De(where)}", r) : null,
        };
    }

    private static string Capitalize(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];
}
