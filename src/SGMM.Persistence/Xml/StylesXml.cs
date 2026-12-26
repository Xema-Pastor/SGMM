using System.Xml.Linq;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Xml;

/// <summary>Contenido de <c>styles.xml</c> y de una biblioteca <c>.tmmstyle</c>.</summary>
internal sealed record StylesData(
    GeneralSettings Settings,
    IReadOnlyList<NodeType> NodeTypes,
    IReadOnlyList<ConnectorType> ConnectorTypes,
    IReadOnlyList<GroupType> GroupTypes);

/// <summary>Escritura y lectura de <c>styles.xml</c>: paleta de estilos y ajustes generales.</summary>
internal static class StylesXml
{
    /// <summary>Elementos hijos que escribe <see cref="WriteContent"/>, en orden.</summary>
    public static readonly IReadOnlyCollection<string> ContentElements = ["settings", "nodeTypes", "connectorTypes", "groupTypes"];

    private static readonly string[] RootAttributes = ["schemaVersion"];
    private static readonly string[] SettingsAttributes = ["background", "menuTheme", "selectionColor"];
    private static readonly string[] SettingsChildren = ["grid"];
    private static readonly string[] GridAttributes = ["visible", "spacing", "color", "snapToGrid"];
    private static readonly string[] NodeStyleAttributes =
    [
        "shape", "cornerRadius", "fill", "fillStyle", "fillEnd", "borderColor", "borderThickness", "borderStyle", "shadow",
        "padding", "fontFamily", "fontSize", "bold", "italic", "textColor", "textAlign", "minWidth", "minHeight", "maxWidth",
    ];

    private static readonly string[] ConnectorStyleAttributes =
    [
        "color", "thickness", "lineStyle", "routing", "cornerRadius", "startCap", "startCapSize", "endCap", "endCapSize",
        "labelFontFamily", "labelFontSize", "labelBold", "labelItalic", "labelColor", "labelBackground",
    ];
    private static readonly string[] NodeTypeAttributes = ["id", "name", .. NodeStyleAttributes];
    private static readonly string[] ConnectorTypeAttributes = ["id", "name", .. ConnectorStyleAttributes];
    private static readonly string[] GroupTypeAttributes =
    [
        "id", "name", "shape", "cornerRadius", "fill", "borderColor", "borderThickness", "borderStyle", "padding",
        "titleFontFamily", "titleFontSize", "titleBold", "titleColor",
    ];

    /// <summary>Atributos que admite el elemento <c>&lt;style&gt;</c> de un nodo.</summary>
    public static IReadOnlyCollection<string> NodeOverrideAttributes => NodeStyleAttributes;

    /// <summary>Atributos que admite el elemento <c>&lt;style&gt;</c> de un conector.</summary>
    public static IReadOnlyCollection<string> ConnectorOverrideAttributes => ConnectorStyleAttributes;

    public static XDocument Write(MapSnapshot map) => new(
        new XDeclaration("1.0", "utf-8", null),
        new XElement(
            N("styles"),
            new XAttribute("schemaVersion", TmmFormat.CurrentVersion.ToString()),
            WriteContent(new StylesData(map.Settings, map.NodeTypes, map.ConnectorTypes, map.GroupTypes))));

    public static StylesData Read(XElement root, PartReader r)
    {
        r.CheckKnown(root, "la paleta de estilos", RootAttributes, ContentElements);
        return ReadContent(root, r);
    }

    /// <summary>
    /// Elementos <c>&lt;settings&gt;</c>, <c>&lt;nodeTypes&gt;</c>, <c>&lt;connectorTypes&gt;</c> y
    /// <c>&lt;groupTypes&gt;</c>: el contenido de <c>styles.xml</c> y de las bibliotecas <c>.tmmstyle</c>.
    /// </summary>
    public static IEnumerable<XElement> WriteContent(StylesData data)
    {
        var settings = data.Settings;
        yield return new XElement(
            N("settings"),
            new XAttribute("background", Format(settings.Background)),
            new XAttribute("menuTheme", MenuThemes.ToXml(settings.MenuTheme)),
            new XAttribute("selectionColor", Format(settings.SelectionColor)),
            new XElement(
                N("grid"),
                new XAttribute("visible", Format(settings.Grid.IsVisible)),
                new XAttribute("spacing", Format(settings.Grid.Spacing)),
                new XAttribute("color", Format(settings.Grid.Color)),
                new XAttribute("snapToGrid", Format(settings.Grid.SnapToGrid))));
        yield return new XElement(N("nodeTypes"), data.NodeTypes.Select(WriteNodeType));
        yield return new XElement(N("connectorTypes"), data.ConnectorTypes.Select(WriteConnectorType));
        yield return new XElement(N("groupTypes"), data.GroupTypes.Select(WriteGroupType));
    }

    /// <summary>
    /// Lee el contenido que escribe <see cref="WriteContent"/>. No comprueba los atributos ni los hijos
    /// de <paramref name="root"/>: eso lo hace quien conoce el elemento raíz.
    /// </summary>
    public static StylesData ReadContent(XElement root, PartReader r)
    {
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
        XAttribute? A(string name, string? value) => value is null ? null : new XAttribute(name, value);
        return new[]
        {
            A("shape", o.Shape is { } shape ? Clean(shape) : null),
            A("cornerRadius", o.CornerRadius is { } cornerRadius ? Format(cornerRadius) : null),
            A("fill", o.Fill is { } fill ? Format(fill) : null),
            A("fillStyle", o.FillStyle is { } fillStyle ? FillStyles.ToXml(fillStyle) : null),
            A("fillEnd", o.FillEnd is { } fillEnd ? Format(fillEnd) : null),
            A("borderColor", o.BorderColor is { } borderColor ? Format(borderColor) : null),
            A("borderThickness", o.BorderThickness is { } borderThickness ? Format(borderThickness) : null),
            A("borderStyle", o.BorderStyle is { } borderStyle ? LineStyles.ToXml(borderStyle) : null),
            A("shadow", o.HasShadow is { } shadow ? Format(shadow) : null),
            A("padding", o.Padding is { } padding ? Format(padding) : null),
            A("fontFamily", o.FontFamily is { } fontFamily ? Clean(fontFamily) : null),
            A("fontSize", o.FontSize is { } fontSize ? Format(fontSize) : null),
            A("bold", o.IsBold is { } bold ? Format(bold) : null),
            A("italic", o.IsItalic is { } italic ? Format(italic) : null),
            A("textColor", o.TextColor is { } textColor ? Format(textColor) : null),
            A("textAlign", o.TextAlignment is { } textAlign ? TextAligns.ToXml(textAlign) : null),
            A("minWidth", o.MinWidth is { } minWidth ? Format(minWidth) : null),
            A("minHeight", o.MinHeight is { } minHeight ? Format(minHeight) : null),
            A("maxWidth", o.MaxWidth is { } maxWidth ? Format(maxWidth) : null),
        }.OfType<XAttribute>();
    }

    public static NodeStyleOverride ReadNodeOverride(XElement e, string where, PartReader r)
    {
        r.CheckKnown(e, where, NodeStyleAttributes, []);
        return new NodeStyleOverride
        {
            Shape = r.OptionalShape(e, where),
            CornerRadius = r.OptionalDouble(e, "cornerRadius", where),
            Fill = r.OptionalColor(e, "fill", where),
            FillStyle = r.OptionalEnum(e, "fillStyle", FillStyles, where),
            FillEnd = r.OptionalColor(e, "fillEnd", where),
            BorderColor = r.OptionalColor(e, "borderColor", where),
            BorderThickness = r.OptionalDouble(e, "borderThickness", where),
            BorderStyle = r.OptionalEnum(e, "borderStyle", LineStyles, where),
            HasShadow = r.OptionalBool(e, "shadow", where),
            Padding = r.OptionalDouble(e, "padding", where),
            FontFamily = PartReader.Optional(e, "fontFamily"),
            FontSize = r.OptionalDouble(e, "fontSize", where),
            IsBold = r.OptionalBool(e, "bold", where),
            IsItalic = r.OptionalBool(e, "italic", where),
            TextColor = r.OptionalColor(e, "textColor", where),
            TextAlignment = r.OptionalEnum(e, "textAlign", TextAligns, where),
            MinWidth = r.OptionalDouble(e, "minWidth", where),
            MinHeight = r.OptionalDouble(e, "minHeight", where),
            MaxWidth = r.OptionalDouble(e, "maxWidth", where),
        };
    }

    /// <summary>Atributos de un cambio local de estilo de conector; solo los que tienen valor.</summary>
    public static IEnumerable<XAttribute> WriteConnectorOverride(ConnectorStyleOverride o)
    {
        XAttribute? A(string name, string? value) => value is null ? null : new XAttribute(name, value);
        return new[]
        {
            A("color", o.Color is { } color ? Format(color) : null),
            A("thickness", o.Thickness is { } thickness ? Format(thickness) : null),
            A("lineStyle", o.LineStyle is { } lineStyle ? LineStyles.ToXml(lineStyle) : null),
            A("routing", o.Routing is { } routing ? Routings.ToXml(routing) : null),
            A("cornerRadius", o.CornerRadius is { } cornerRadius ? Format(cornerRadius) : null),
            A("startCap", o.StartCap is { } startCap ? LineCaps.ToXml(startCap) : null),
            A("startCapSize", o.StartCapSize is { } startCapSize ? Format(startCapSize) : null),
            A("endCap", o.EndCap is { } endCap ? LineCaps.ToXml(endCap) : null),
            A("endCapSize", o.EndCapSize is { } endCapSize ? Format(endCapSize) : null),
            A("labelFontFamily", o.LabelFontFamily is { } labelFontFamily ? Clean(labelFontFamily) : null),
            A("labelFontSize", o.LabelFontSize is { } labelFontSize ? Format(labelFontSize) : null),
            A("labelBold", o.LabelIsBold is { } labelBold ? Format(labelBold) : null),
            A("labelItalic", o.LabelIsItalic is { } labelItalic ? Format(labelItalic) : null),
            A("labelColor", o.LabelColor is { } labelColor ? Format(labelColor) : null),
            A("labelBackground", o.LabelBackground is { } labelBackground ? Format(labelBackground) : null),
        }.OfType<XAttribute>();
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
            CornerRadius = r.OptionalDouble(e, "cornerRadius", where),
            StartCap = r.OptionalEnum(e, "startCap", LineCaps, where),
            StartCapSize = r.OptionalDouble(e, "startCapSize", where),
            EndCap = r.OptionalEnum(e, "endCap", LineCaps, where),
            EndCapSize = r.OptionalDouble(e, "endCapSize", where),
            LabelFontFamily = PartReader.Optional(e, "labelFontFamily"),
            LabelFontSize = r.OptionalDouble(e, "labelFontSize", where),
            LabelIsBold = r.OptionalBool(e, "labelBold", where),
            LabelIsItalic = r.OptionalBool(e, "labelItalic", where),
            LabelColor = r.OptionalColor(e, "labelColor", where),
            LabelBackground = r.OptionalColor(e, "labelBackground", where),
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
            SelectionColor = r.Color(e, "selectionColor", where, defaults.SelectionColor),
            Grid = grid,
        };
    }

    public static XElement WriteNodeType(NodeType t) => new(
        N("nodeType"),
        new XAttribute("id", Clean(t.Id)),
        new XAttribute("name", Clean(t.Name)),
        new XAttribute("shape", Clean(t.Shape)),
        new XAttribute("cornerRadius", Format(t.CornerRadius)),
        new XAttribute("fill", Format(t.Fill)),
        new XAttribute("fillStyle", FillStyles.ToXml(t.FillStyle)),
        new XAttribute("fillEnd", Format(t.FillEnd)),
        new XAttribute("borderColor", Format(t.BorderColor)),
        new XAttribute("borderThickness", Format(t.BorderThickness)),
        new XAttribute("borderStyle", LineStyles.ToXml(t.BorderStyle)),
        new XAttribute("shadow", Format(t.HasShadow)),
        new XAttribute("padding", Format(t.Padding)),
        new XAttribute("fontFamily", Clean(t.FontFamily)),
        new XAttribute("fontSize", Format(t.FontSize)),
        new XAttribute("bold", Format(t.IsBold)),
        new XAttribute("italic", Format(t.IsItalic)),
        new XAttribute("textColor", Format(t.TextColor)),
        new XAttribute("textAlign", TextAligns.ToXml(t.TextAlignment)),
        new XAttribute("minWidth", Format(t.MinWidth)),
        new XAttribute("minHeight", Format(t.MinHeight)),
        new XAttribute("maxWidth", Format(t.MaxWidth)));

    private static NodeType ReadNodeType(XElement e, PartReader r)
    {
        var id = PartReader.Optional(e, "id") ?? string.Empty;
        var where = $"el estilo de nodo «{id}»";
        r.CheckKnown(e, where, NodeTypeAttributes, []);
        var d = new NodeType { Id = id, Name = r.Required(e, "name", where, id) };
        return d with
        {
            Shape = r.Shape(e, where, d.Shape),
            CornerRadius = r.Double(e, "cornerRadius", where, d.CornerRadius),
            Fill = r.Color(e, "fill", where, d.Fill),
            FillStyle = r.Enum(e, "fillStyle", FillStyles, where, d.FillStyle),
            FillEnd = r.Color(e, "fillEnd", where, d.FillEnd),
            BorderColor = r.Color(e, "borderColor", where, d.BorderColor),
            BorderThickness = r.Double(e, "borderThickness", where, d.BorderThickness),
            BorderStyle = r.Enum(e, "borderStyle", LineStyles, where, d.BorderStyle),
            HasShadow = r.Bool(e, "shadow", where, d.HasShadow),
            Padding = r.Double(e, "padding", where, d.Padding),
            FontFamily = PartReader.Optional(e, "fontFamily") ?? d.FontFamily,
            FontSize = r.Double(e, "fontSize", where, d.FontSize),
            IsBold = r.Bool(e, "bold", where, d.IsBold),
            IsItalic = r.Bool(e, "italic", where, d.IsItalic),
            TextColor = r.Color(e, "textColor", where, d.TextColor),
            TextAlignment = r.Enum(e, "textAlign", TextAligns, where, d.TextAlignment),
            MinWidth = r.Double(e, "minWidth", where, d.MinWidth),
            MinHeight = r.Double(e, "minHeight", where, d.MinHeight),
            MaxWidth = r.Double(e, "maxWidth", where, d.MaxWidth),
        };
    }

    public static XElement WriteConnectorType(ConnectorType t) => new(
        N("connectorType"),
        new XAttribute("id", Clean(t.Id)),
        new XAttribute("name", Clean(t.Name)),
        new XAttribute("color", Format(t.Color)),
        new XAttribute("thickness", Format(t.Thickness)),
        new XAttribute("lineStyle", LineStyles.ToXml(t.LineStyle)),
        new XAttribute("routing", Routings.ToXml(t.Routing)),
        new XAttribute("cornerRadius", Format(t.CornerRadius)),
        new XAttribute("startCap", LineCaps.ToXml(t.StartCap)),
        new XAttribute("startCapSize", Format(t.StartCapSize)),
        new XAttribute("endCap", LineCaps.ToXml(t.EndCap)),
        new XAttribute("endCapSize", Format(t.EndCapSize)),
        new XAttribute("labelFontFamily", Clean(t.LabelFontFamily)),
        new XAttribute("labelFontSize", Format(t.LabelFontSize)),
        new XAttribute("labelBold", Format(t.LabelIsBold)),
        new XAttribute("labelItalic", Format(t.LabelIsItalic)),
        new XAttribute("labelColor", Format(t.LabelColor)),
        new XAttribute("labelBackground", Format(t.LabelBackground)));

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
            CornerRadius = r.Double(e, "cornerRadius", where, d.CornerRadius),
            StartCap = r.Enum(e, "startCap", LineCaps, where, d.StartCap),
            StartCapSize = r.Double(e, "startCapSize", where, d.StartCapSize),
            EndCap = r.Enum(e, "endCap", LineCaps, where, d.EndCap),
            EndCapSize = r.Double(e, "endCapSize", where, d.EndCapSize),
            LabelFontFamily = PartReader.Optional(e, "labelFontFamily") ?? d.LabelFontFamily,
            LabelFontSize = r.Double(e, "labelFontSize", where, d.LabelFontSize),
            LabelIsBold = r.Bool(e, "labelBold", where, d.LabelIsBold),
            LabelIsItalic = r.Bool(e, "labelItalic", where, d.LabelIsItalic),
            LabelColor = r.Color(e, "labelColor", where, d.LabelColor),
            LabelBackground = r.Color(e, "labelBackground", where, d.LabelBackground),
        };
    }

    private static XElement WriteGroupType(GroupType t) => new(
        N("groupType"),
        new XAttribute("id", Clean(t.Id)),
        new XAttribute("name", Clean(t.Name)),
        new XAttribute("shape", Clean(t.Shape)),
        new XAttribute("cornerRadius", Format(t.CornerRadius)),
        new XAttribute("fill", Format(t.Fill)),
        new XAttribute("borderColor", Format(t.BorderColor)),
        new XAttribute("borderThickness", Format(t.BorderThickness)),
        new XAttribute("borderStyle", LineStyles.ToXml(t.BorderStyle)),
        new XAttribute("padding", Format(t.Padding)),
        new XAttribute("titleFontFamily", Clean(t.TitleFontFamily)),
        new XAttribute("titleFontSize", Format(t.TitleFontSize)),
        new XAttribute("titleBold", Format(t.TitleIsBold)),
        new XAttribute("titleColor", Format(t.TitleColor)));

    private static GroupType ReadGroupType(XElement e, PartReader r)
    {
        var id = PartReader.Optional(e, "id") ?? string.Empty;
        var where = $"el estilo de grupo «{id}»";
        r.CheckKnown(e, where, GroupTypeAttributes, []);
        var d = new GroupType { Id = id, Name = r.Required(e, "name", where, id) };
        return d with
        {
            Shape = r.Shape(e, where, d.Shape),
            Fill = r.Color(e, "fill", where, d.Fill),
            BorderColor = r.Color(e, "borderColor", where, d.BorderColor),
            BorderThickness = r.Double(e, "borderThickness", where, d.BorderThickness),
            BorderStyle = r.Enum(e, "borderStyle", LineStyles, where, d.BorderStyle),
            Padding = r.Double(e, "padding", where, d.Padding),
            CornerRadius = r.Double(e, "cornerRadius", where, d.CornerRadius),
            TitleFontFamily = PartReader.Optional(e, "titleFontFamily") ?? d.TitleFontFamily,
            TitleFontSize = r.Double(e, "titleFontSize", where, d.TitleFontSize),
            TitleIsBold = r.Bool(e, "titleBold", where, d.TitleIsBold),
            TitleColor = r.Color(e, "titleColor", where, d.TitleColor),
        };
    }
}
