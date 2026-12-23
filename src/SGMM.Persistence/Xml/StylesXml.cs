using System.Xml.Linq;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Xml;

/// <summary>Contenido de <c>styles.xml</c>.</summary>
internal sealed record StylesData(
    GeneralSettings Settings,
    IReadOnlyList<NodeType> NodeTypes,
    IReadOnlyList<ConnectorType> ConnectorTypes,
    IReadOnlyList<GroupType> GroupTypes);

/// <summary>Escritura y lectura de <c>styles.xml</c>: paleta de estilos y ajustes generales.</summary>
internal static class StylesXml
{
    private static readonly string[] RootAttributes = ["schemaVersion"];
    private static readonly string[] RootChildren = ["settings", "nodeTypes", "connectorTypes", "groupTypes"];
    private static readonly string[] SettingsAttributes = ["background", "menuTheme"];
    private static readonly string[] SettingsChildren = ["grid"];
    private static readonly string[] GridAttributes = ["visible", "spacing", "color", "snapToGrid"];
    private static readonly string[] NodeStyleAttributes =
        ["shape", "fill", "borderColor", "borderThickness", "fontFamily", "fontSize", "bold", "italic", "textColor", "padding"];

    private static readonly string[] ConnectorStyleAttributes = ["color", "thickness", "lineStyle", "routing", "startCap", "endCap"];
    private static readonly string[] NodeTypeAttributes = ["id", "name", .. NodeStyleAttributes];
    private static readonly string[] ConnectorTypeAttributes = ["id", "name", .. ConnectorStyleAttributes];
    private static readonly string[] GroupTypeAttributes = ["id", "name", "shape", "fill", "borderColor", "borderThickness", "borderStyle", "padding"];

    /// <summary>Atributos que admite el elemento <c>&lt;style&gt;</c> de un nodo.</summary>
    public static IReadOnlyCollection<string> NodeOverrideAttributes => NodeStyleAttributes;

    /// <summary>Atributos que admite el elemento <c>&lt;style&gt;</c> de un conector.</summary>
    public static IReadOnlyCollection<string> ConnectorOverrideAttributes => ConnectorStyleAttributes;

    public static XDocument Write(MapSnapshot map)
    {
        var settings = map.Settings;
        return new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(
                N("styles"),
                new XAttribute("schemaVersion", TmmFormat.CurrentVersion.ToString()),
                new XElement(
                    N("settings"),
                    new XAttribute("background", Format(settings.Background)),
                    new XAttribute("menuTheme", MenuThemes.ToXml(settings.MenuTheme)),
                    new XElement(
                        N("grid"),
                        new XAttribute("visible", Format(settings.Grid.IsVisible)),
                        new XAttribute("spacing", Format(settings.Grid.Spacing)),
                        new XAttribute("color", Format(settings.Grid.Color)),
                        new XAttribute("snapToGrid", Format(settings.Grid.SnapToGrid)))),
                new XElement(N("nodeTypes"), map.NodeTypes.Select(WriteNodeType)),
                new XElement(N("connectorTypes"), map.ConnectorTypes.Select(WriteConnectorType)),
                new XElement(N("groupTypes"), map.GroupTypes.Select(WriteGroupType))));
    }

    public static StylesData Read(XElement root, PartReader r)
    {
        r.CheckKnown(root, "la paleta de estilos", RootAttributes, RootChildren);

        var settings = new GeneralSettings();
        if (root.Element(N("settings")) is { } settingsElement)
        {
            settings = ReadSettings(settingsElement, r);
        }
        else
        {
            r.Warn("Faltan los ajustes generales; se usan los predeterminados.");
        }

        var nodeTypes = root.Elements(N("nodeTypes")).Elements().Where(e => IsListItem(e, "nodeType", "la lista de estilos de nodo", r)).Select(e => ReadNodeType(e, r)).ToList();
        var connectorTypes = root.Elements(N("connectorTypes")).Elements().Where(e => IsListItem(e, "connectorType", "la lista de estilos de conector", r)).Select(e => ReadConnectorType(e, r)).ToList();
        var groupTypes = root.Elements(N("groupTypes")).Elements().Where(e => IsListItem(e, "groupType", "la lista de estilos de grupo", r)).Select(e => ReadGroupType(e, r)).ToList();
        return new StylesData(settings, nodeTypes, connectorTypes, groupTypes);
    }

    /// <summary>Atributos de un cambio local de estilo de nodo; solo los que tienen valor.</summary>
    public static IEnumerable<XAttribute> WriteNodeOverride(NodeStyleOverride o)
    {
        if (o.Shape is { } shape)
        {
            yield return new XAttribute("shape", Shapes.ToXml(shape));
        }

        if (o.Fill is { } fill)
        {
            yield return new XAttribute("fill", Format(fill));
        }

        if (o.BorderColor is { } borderColor)
        {
            yield return new XAttribute("borderColor", Format(borderColor));
        }

        if (o.BorderThickness is { } borderThickness)
        {
            yield return new XAttribute("borderThickness", Format(borderThickness));
        }

        if (o.FontFamily is { } fontFamily)
        {
            yield return new XAttribute("fontFamily", Clean(fontFamily));
        }

        if (o.FontSize is { } fontSize)
        {
            yield return new XAttribute("fontSize", Format(fontSize));
        }

        if (o.IsBold is { } bold)
        {
            yield return new XAttribute("bold", Format(bold));
        }

        if (o.IsItalic is { } italic)
        {
            yield return new XAttribute("italic", Format(italic));
        }

        if (o.TextColor is { } textColor)
        {
            yield return new XAttribute("textColor", Format(textColor));
        }

        if (o.Padding is { } padding)
        {
            yield return new XAttribute("padding", Format(padding));
        }
    }

    public static NodeStyleOverride ReadNodeOverride(XElement e, string where, PartReader r)
    {
        r.CheckKnown(e, where, NodeStyleAttributes, []);
        return new NodeStyleOverride
        {
            Shape = r.OptionalEnum(e, "shape", Shapes, where),
            Fill = r.OptionalColor(e, "fill", where),
            BorderColor = r.OptionalColor(e, "borderColor", where),
            BorderThickness = r.OptionalDouble(e, "borderThickness", where),
            FontFamily = PartReader.Optional(e, "fontFamily"),
            FontSize = r.OptionalDouble(e, "fontSize", where),
            IsBold = r.OptionalBool(e, "bold", where),
            IsItalic = r.OptionalBool(e, "italic", where),
            TextColor = r.OptionalColor(e, "textColor", where),
            Padding = r.OptionalDouble(e, "padding", where),
        };
    }

    /// <summary>Atributos de un cambio local de estilo de conector; solo los que tienen valor.</summary>
    public static IEnumerable<XAttribute> WriteConnectorOverride(ConnectorStyleOverride o)
    {
        if (o.Color is { } color)
        {
            yield return new XAttribute("color", Format(color));
        }

        if (o.Thickness is { } thickness)
        {
            yield return new XAttribute("thickness", Format(thickness));
        }

        if (o.LineStyle is { } lineStyle)
        {
            yield return new XAttribute("lineStyle", LineStyles.ToXml(lineStyle));
        }

        if (o.Routing is { } routing)
        {
            yield return new XAttribute("routing", Routings.ToXml(routing));
        }

        if (o.StartCap is { } startCap)
        {
            yield return new XAttribute("startCap", LineCaps.ToXml(startCap));
        }

        if (o.EndCap is { } endCap)
        {
            yield return new XAttribute("endCap", LineCaps.ToXml(endCap));
        }
    }

    public static ConnectorStyleOverride ReadConnectorOverride(XElement e, string where, PartReader r)
    {
        r.CheckKnown(e, where, ConnectorStyleAttributes, []);
        return new ConnectorStyleOverride
        {
            Color = r.OptionalColor(e, "color", where),
            Thickness = r.OptionalDouble(e, "thickness", where),
            LineStyle = r.OptionalEnum(e, "lineStyle", LineStyles, where),
            Routing = r.OptionalEnum(e, "routing", Routings, where),
            StartCap = r.OptionalEnum(e, "startCap", LineCaps, where),
            EndCap = r.OptionalEnum(e, "endCap", LineCaps, where),
        };
    }

    private static bool IsListItem(XElement e, string localName, string where, PartReader r)
    {
        if (e.Name == N(localName))
        {
            return true;
        }

        r.Warn($"Se ignora el elemento desconocido <{e.Name.LocalName}> {De(where)}.");
        return false;
    }

    private static GeneralSettings ReadSettings(XElement e, PartReader r)
    {
        const string where = "los ajustes generales";
        r.CheckKnown(e, where, SettingsAttributes, SettingsChildren);
        var defaults = new GeneralSettings();
        var grid = defaults.Grid;
        if (e.Element(N("grid")) is { } g)
        {
            const string gridWhere = "la cuadrícula";
            r.CheckKnown(g, gridWhere, GridAttributes, []);
            grid = new GridSettings
            {
                IsVisible = r.Bool(g, "visible", gridWhere, grid.IsVisible),
                Spacing = r.Double(g, "spacing", gridWhere, grid.Spacing),
                Color = r.Color(g, "color", gridWhere, grid.Color),
                SnapToGrid = r.Bool(g, "snapToGrid", gridWhere, grid.SnapToGrid),
            };
        }

        return new GeneralSettings
        {
            Background = r.Color(e, "background", where, defaults.Background),
            MenuTheme = r.Enum(e, "menuTheme", MenuThemes, where, defaults.MenuTheme),
            Grid = grid,
        };
    }

    private static XElement WriteNodeType(NodeType t) => new(
        N("nodeType"),
        new XAttribute("id", Clean(t.Id)),
        new XAttribute("name", Clean(t.Name)),
        new XAttribute("shape", Shapes.ToXml(t.Shape)),
        new XAttribute("fill", Format(t.Fill)),
        new XAttribute("borderColor", Format(t.BorderColor)),
        new XAttribute("borderThickness", Format(t.BorderThickness)),
        new XAttribute("fontFamily", Clean(t.FontFamily)),
        new XAttribute("fontSize", Format(t.FontSize)),
        new XAttribute("bold", Format(t.IsBold)),
        new XAttribute("italic", Format(t.IsItalic)),
        new XAttribute("textColor", Format(t.TextColor)),
        new XAttribute("padding", Format(t.Padding)));

    private static NodeType ReadNodeType(XElement e, PartReader r)
    {
        var id = PartReader.Optional(e, "id") ?? string.Empty;
        var where = $"el estilo de nodo «{id}»";
        r.CheckKnown(e, where, NodeTypeAttributes, []);
        var d = new NodeType { Id = id, Name = r.Required(e, "name", where, id) };
        return d with
        {
            Shape = r.Enum(e, "shape", Shapes, where, d.Shape),
            Fill = r.Color(e, "fill", where, d.Fill),
            BorderColor = r.Color(e, "borderColor", where, d.BorderColor),
            BorderThickness = r.Double(e, "borderThickness", where, d.BorderThickness),
            FontFamily = PartReader.Optional(e, "fontFamily") ?? d.FontFamily,
            FontSize = r.Double(e, "fontSize", where, d.FontSize),
            IsBold = r.Bool(e, "bold", where, d.IsBold),
            IsItalic = r.Bool(e, "italic", where, d.IsItalic),
            TextColor = r.Color(e, "textColor", where, d.TextColor),
            Padding = r.Double(e, "padding", where, d.Padding),
        };
    }

    private static XElement WriteConnectorType(ConnectorType t) => new(
        N("connectorType"),
        new XAttribute("id", Clean(t.Id)),
        new XAttribute("name", Clean(t.Name)),
        new XAttribute("color", Format(t.Color)),
        new XAttribute("thickness", Format(t.Thickness)),
        new XAttribute("lineStyle", LineStyles.ToXml(t.LineStyle)),
        new XAttribute("routing", Routings.ToXml(t.Routing)),
        new XAttribute("startCap", LineCaps.ToXml(t.StartCap)),
        new XAttribute("endCap", LineCaps.ToXml(t.EndCap)));

    private static ConnectorType ReadConnectorType(XElement e, PartReader r)
    {
        var id = PartReader.Optional(e, "id") ?? string.Empty;
        var where = $"el estilo de conector «{id}»";
        r.CheckKnown(e, where, ConnectorTypeAttributes, []);
        var d = new ConnectorType { Id = id, Name = r.Required(e, "name", where, id) };
        return d with
        {
            Color = r.Color(e, "color", where, d.Color),
            Thickness = r.Double(e, "thickness", where, d.Thickness),
            LineStyle = r.Enum(e, "lineStyle", LineStyles, where, d.LineStyle),
            Routing = r.Enum(e, "routing", Routings, where, d.Routing),
            StartCap = r.Enum(e, "startCap", LineCaps, where, d.StartCap),
            EndCap = r.Enum(e, "endCap", LineCaps, where, d.EndCap),
        };
    }

    private static XElement WriteGroupType(GroupType t) => new(
        N("groupType"),
        new XAttribute("id", Clean(t.Id)),
        new XAttribute("name", Clean(t.Name)),
        new XAttribute("shape", Shapes.ToXml(t.Shape)),
        new XAttribute("fill", Format(t.Fill)),
        new XAttribute("borderColor", Format(t.BorderColor)),
        new XAttribute("borderThickness", Format(t.BorderThickness)),
        new XAttribute("borderStyle", LineStyles.ToXml(t.BorderStyle)),
        new XAttribute("padding", Format(t.Padding)));

    private static GroupType ReadGroupType(XElement e, PartReader r)
    {
        var id = PartReader.Optional(e, "id") ?? string.Empty;
        var where = $"el estilo de grupo «{id}»";
        r.CheckKnown(e, where, GroupTypeAttributes, []);
        var d = new GroupType { Id = id, Name = r.Required(e, "name", where, id) };
        return d with
        {
            Shape = r.Enum(e, "shape", Shapes, where, d.Shape),
            Fill = r.Color(e, "fill", where, d.Fill),
            BorderColor = r.Color(e, "borderColor", where, d.BorderColor),
            BorderThickness = r.Double(e, "borderThickness", where, d.BorderThickness),
            BorderStyle = r.Enum(e, "borderStyle", LineStyles, where, d.BorderStyle),
            Padding = r.Double(e, "padding", where, d.Padding),
        };
    }
}
