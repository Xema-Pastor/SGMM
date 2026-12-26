using System.Xml.Linq;
using SGMM.Core.Styles;
using SGMM.Persistence.Xml;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Migrations;

/// <summary>
/// Convierte un archivo de la versión 1.0 del formato a la 1.1 (tipos de nodo ampliados).
/// </summary>
/// <remarks>
/// <para>La 1.1 solo añade atributos opcionales, así que los datos de la 1.0 siguen siendo válidos. Además:</para>
/// <list type="bullet">
///   <item>
///     Los tipos integrados que conservan exactamente los valores predeterminados de la 1.0 (en la 1.0
///     no había forma de editarlos) se sustituyen por los predeterminados de la 1.1. Si se cambiaron a
///     mano, se conservan.
///   </item>
///   <item>Se añade el tipo integrado «Principal» (<c>nodo.principal</c>), detrás del central, si falta.</item>
///   <item>Los hijos directos del nodo central que usan «Secundario» (<c>nodo.estandar</c>) pasan a «Principal».</item>
/// </list>
/// <para>Nada de esto genera avisos: el mapa se ve como se vería creado con la versión 1.1.</para>
/// </remarks>
internal sealed class Migrator10To11 : IFormatMigrator
{
    // Valores que escribía SGMM 0.3–0.6 (formato 1.0) para los tipos de nodo integrados.
    private static readonly Dictionary<string, Dictionary<string, string>> Defaults10 = new(StringComparer.Ordinal)
    {
        [BuiltInStyleIds.CentralNode] = Attributes10("Central", "roundedRectangle", "#005493FF", "#003C6EFF", "2", "16", "true", "#FFFFFFFF", "14"),
        [BuiltInStyleIds.SecondaryNode] = Attributes10("Estándar", "roundedRectangle", "#FFFFFFFF", "#000000FF", "1", "12", "false", "#000000FF", "8"),
        [BuiltInStyleIds.PlainTextNode] = Attributes10("Texto", "none", "#00000000", "#000000FF", "0", "12", "false", "#000000FF", "2"),
    };

    /// <inheritdoc />
    public FormatVersion SourceVersion { get; } = new(1, 0);

    /// <inheritdoc />
    public FormatVersion TargetVersion { get; } = new(1, 1);

    /// <inheritdoc />
    public void Migrate(TmmParts parts, ICollection<TmmWarning> warnings)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var target = TargetVersion.ToString();
        SetSchemaVersion(parts.Manifest, target);
        SetSchemaVersion(parts.Map, target);
        if (parts.Manifest.Root?.Element(N("format")) is { } format)
        {
            format.SetAttributeValue("version", target);
        }

        if (parts.Styles is { } styles)
        {
            SetSchemaVersion(styles, target);
            if (styles.Root?.Element(N("nodeTypes")) is { } nodeTypes)
            {
                MigrateNodeTypes(nodeTypes);
            }
        }

        // Los hijos del nodo central pasan de «Secundario» a «Principal».
        if (parts.Map.Root?.Element(N("node")) is { } root)
        {
            foreach (var child in root.Elements(N("node")))
            {
                if ((string?)child.Attribute("type") == BuiltInStyleIds.SecondaryNode && (string?)child.Attribute("kind") != "plainText")
                {
                    child.SetAttributeValue("type", BuiltInStyleIds.MainNode);
                }
            }
        }
    }

    private static void MigrateNodeTypes(XElement nodeTypes)
    {
        foreach (var element in nodeTypes.Elements(N("nodeType")).ToList())
        {
            var id = (string?)element.Attribute("id");
            if (id is not null && Defaults10.TryGetValue(id, out var defaults) && HasExactly(element, defaults))
            {
                element.ReplaceWith(StylesXml.WriteNodeType(DefaultOf(id)));
            }
        }

        if (!nodeTypes.Elements(N("nodeType")).Any(e => (string?)e.Attribute("id") == BuiltInStyleIds.MainNode))
        {
            var principal = StylesXml.WriteNodeType(DefaultOf(BuiltInStyleIds.MainNode));
            var central = nodeTypes.Elements(N("nodeType")).FirstOrDefault(e => (string?)e.Attribute("id") == BuiltInStyleIds.CentralNode);
            if (central is null)
            {
                nodeTypes.AddFirst(principal);
            }
            else
            {
                central.AddAfterSelf(principal);
            }
        }
    }

    private static bool HasExactly(XElement element, Dictionary<string, string> expected)
    {
        var attributes = element.Attributes().Where(a => !a.IsNamespaceDeclaration && a.Name.LocalName != "id").ToList();
        return attributes.Count == expected.Count
            && attributes.All(a => a.Name.Namespace == XNamespace.None
                && expected.TryGetValue(a.Name.LocalName, out var value)
                && value == a.Value);
    }

    private static NodeType DefaultOf(string id) => StylePalette.DefaultNodeTypes.Single(t => t.Id == id);

    private static void SetSchemaVersion(XDocument document, string version)
    {
        if (document.Root is { } root && root.Attribute("schemaVersion") is not null)
        {
            root.SetAttributeValue("schemaVersion", version);
        }
    }

    private static Dictionary<string, string> Attributes10(
        string name, string shape, string fill, string borderColor, string borderThickness, string fontSize, string bold, string textColor, string padding) =>
        new(StringComparer.Ordinal)
        {
            ["name"] = name,
            ["shape"] = shape,
            ["fill"] = fill,
            ["borderColor"] = borderColor,
            ["borderThickness"] = borderThickness,
            ["fontFamily"] = "Segoe UI",
            ["fontSize"] = fontSize,
            ["bold"] = bold,
            ["italic"] = "false",
            ["textColor"] = textColor,
            ["padding"] = padding,
        };
}
