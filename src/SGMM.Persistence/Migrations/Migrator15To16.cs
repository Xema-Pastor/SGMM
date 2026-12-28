using System.Xml.Linq;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Migrations;

/// <summary>
/// Convierte un archivo de la versión 1.5 del formato a la 1.6 (plantillas de nodo).
/// </summary>
/// <remarks>
/// La 1.6 solo añade un dato opcional: el elemento <c>&lt;nodeTemplates&gt;</c> de <c>map.xml</c>, con las
/// plantillas de nodo del mapa. Un archivo 1.5 ya es válido en la 1.6: no tiene plantillas.
/// La conversión solo actualiza los números de versión y no genera avisos.
/// </remarks>
internal sealed class Migrator15To16 : IFormatMigrator
{
    /// <inheritdoc />
    public FormatVersion SourceVersion { get; } = new(1, 5);

    /// <inheritdoc />
    public FormatVersion TargetVersion { get; } = new(1, 6);

    /// <inheritdoc />
    public void Migrate(TmmParts parts, ICollection<TmmWarning> warnings)
    {
        ArgumentNullException.ThrowIfNull(parts);
        var target = TargetVersion.ToString();
        SetSchemaVersion(parts.Manifest, target);
        SetSchemaVersion(parts.Map, target);
        if (parts.Styles is { } styles)
        {
            SetSchemaVersion(styles, target);
        }

        if (parts.Manifest.Root?.Element(N("format")) is { } format)
        {
            format.SetAttributeValue("version", target);
        }
    }

    private static void SetSchemaVersion(XDocument document, string version)
    {
        if (document.Root is { } root && root.Attribute("schemaVersion") is not null)
        {
            root.SetAttributeValue("schemaVersion", version);
        }
    }
}
