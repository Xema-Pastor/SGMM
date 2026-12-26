using System.Xml.Linq;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence.Migrations;

/// <summary>
/// Convierte un archivo de la versión 1.2 del formato a la 1.3 (nodos libres y grupos ampliados).
/// </summary>
/// <remarks>
/// La 1.3 solo añade elementos y atributos opcionales: la lista <c>&lt;floatingNodes&gt;</c> del mapa,
/// el atributo <c>title</c> de los grupos y, en los estilos de grupo, <c>cornerRadius</c>,
/// <c>titleFontFamily</c>, <c>titleFontSize</c>, <c>titleBold</c> y <c>titleColor</c>. Un archivo 1.2 ya
/// es válido en la 1.3; la conversión solo actualiza los números de versión y no genera avisos. Los
/// nodos que estén en varios grupos los corrige después el modelo, que avisa de ello.
/// </remarks>
internal sealed class Migrator12To13 : IFormatMigrator
{
    /// <inheritdoc />
    public FormatVersion SourceVersion { get; } = new(1, 2);

    /// <inheritdoc />
    public FormatVersion TargetVersion { get; } = new(1, 3);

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
