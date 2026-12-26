using System.Xml.Linq;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Migrations;

/// <summary>
/// Convierte un archivo de la versión 1.3 del formato a la 1.4 (disposiciones automáticas).
/// </summary>
/// <remarks>
/// La 1.4 solo añade datos opcionales: el elemento <c>&lt;layout&gt;</c> del mapa (disposición y
/// separación entre nodos) y el atributo <c>layout</c> de los nodos (disposición propia de una rama). Un
/// archivo 1.3 ya es válido en la 1.4 y, sin <c>&lt;layout&gt;</c>, su disposición es la libre: al abrirlo,
/// ningún nodo cambia de sitio. La conversión solo actualiza los números de versión y no genera avisos.
/// </remarks>
internal sealed class Migrator13To14 : IFormatMigrator
{
    /// <inheritdoc />
    public FormatVersion SourceVersion { get; } = new(1, 3);

    /// <inheritdoc />
    public FormatVersion TargetVersion { get; } = new(1, 4);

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
