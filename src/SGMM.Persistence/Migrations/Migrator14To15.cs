using System.Xml.Linq;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Migrations;

/// <summary>
/// Convierte un archivo de la versión 1.4 del formato a la 1.5 (imágenes e iconos).
/// </summary>
/// <remarks>
/// La 1.5 solo añade datos opcionales: el elemento <c>&lt;image&gt;</c> de los nodos (imagen incrustada en
/// <c>assets/</c>) y los atributos <c>color</c>, <c>size</c> y <c>placement</c> de <c>&lt;icon&gt;</c>. Un
/// archivo 1.4 ya es válido en la 1.5: sus iconos toman el tamaño, el color y el lugar predeterminados.
/// La conversión solo actualiza los números de versión y no genera avisos.
/// </remarks>
internal sealed class Migrator14To15 : IFormatMigrator
{
    /// <inheritdoc />
    public FormatVersion SourceVersion { get; } = new(1, 4);

    /// <inheritdoc />
    public FormatVersion TargetVersion { get; } = new(1, 5);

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
