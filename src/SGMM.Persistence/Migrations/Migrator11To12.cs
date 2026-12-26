using System.Xml.Linq;
using SGMM.Core.Styles;
using SGMM.Persistence.Xml;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Migrations;

/// <summary>
/// Convierte un archivo de la versión 1.1 del formato a la 1.2 (tipos de conector ampliados).
/// </summary>
/// <remarks>
/// <para>La 1.2 añade atributos opcionales y valores nuevos a los estilos de conector. Además:</para>
/// <list type="bullet">
///   <item>
///     La terminación <c>arrow</c> pasa a llamarse <c>closedArrow</c> (ahora también hay
///     <c>openArrow</c>), en los tipos de conector y en los estilos locales de ramas y conexiones.
///   </item>
///   <item>
///     Los tipos de conector integrados que conservan exactamente los valores predeterminados de la 1.1
///     (hasta la 0.7 no había forma de editarlos, y se dibujaban con un aspecto fijo) se sustituyen por
///     los predeterminados de la 1.2: «Rama» pasa a llamarse «Jerárquico», y los dos se ven igual que se
///     veían. Si se cambiaron a mano, se conservan.
///   </item>
/// </list>
/// <para>Nada de esto genera avisos.</para>
/// </remarks>
internal sealed class Migrator11To12 : IFormatMigrator
{
    // Valores que escribía SGMM 0.3–0.7 (formatos 1.0 y 1.1) para los tipos de conector integrados.
    private static readonly Dictionary<string, Dictionary<string, string>> Defaults11 = new(StringComparer.Ordinal)
    {
        [BuiltInStyleIds.HierarchicalConnector] = Attributes11("Rama", "solid", "none"),
        [BuiltInStyleIds.FreeConnector] = Attributes11("Relación", "dashed", "arrow"),
    };

    /// <inheritdoc />
    public FormatVersion SourceVersion { get; } = new(1, 1);

    /// <inheritdoc />
    public FormatVersion TargetVersion { get; } = new(1, 2);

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
            if (styles.Root?.Element(N("connectorTypes")) is { } connectorTypes)
            {
                MigrateConnectorTypes(connectorTypes);
            }
        }

        // Estilos locales de las ramas (<branch><style>) y de las conexiones libres (<connector><style>).
        if (parts.Map.Root is { } map)
        {
            foreach (var style in map.Descendants(N("style")).Where(s => s.Parent?.Name == N("branch") || s.Parent?.Name == N("connector")))
            {
                RenameArrowCaps(style);
            }
        }
    }

    private static void MigrateConnectorTypes(XElement connectorTypes)
    {
        foreach (var element in connectorTypes.Elements(N("connectorType")).ToList())
        {
            var id = (string?)element.Attribute("id");
            if (id is not null && Defaults11.TryGetValue(id, out var defaults) && HasExactly(element, defaults))
            {
                element.ReplaceWith(StylesXml.WriteConnectorType(StylePalette.DefaultConnectorTypes.Single(t => t.Id == id)));
            }
            else
            {
                RenameArrowCaps(element);
            }
        }
    }

    private static void RenameArrowCaps(XElement element)
    {
        foreach (var name in new[] { "startCap", "endCap" })
        {
            if ((string?)element.Attribute(name) == "arrow")
            {
                element.SetAttributeValue(name, "closedArrow");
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

    private static void SetSchemaVersion(XDocument document, string version)
    {
        if (document.Root is { } root && root.Attribute("schemaVersion") is not null)
        {
            root.SetAttributeValue("schemaVersion", version);
        }
    }

    private static Dictionary<string, string> Attributes11(string name, string lineStyle, string endCap) =>
        new(StringComparer.Ordinal)
        {
            ["name"] = name,
            ["color"] = "#000000FF",
            ["thickness"] = "1.5",
            ["lineStyle"] = lineStyle,
            ["routing"] = "curved",
            ["startCap"] = "none",
            ["endCap"] = endCap,
        };
}
