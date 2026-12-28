using System.Xml.Linq;

namespace SGMM.Persistence;

/// <summary>
/// Convierte las partes XML de un archivo <c>.tmm</c> de una versión del formato a la siguiente.
/// </summary>
/// <remarks>
/// <para>
/// Al abrir un archivo de una versión anterior a <see cref="TmmFormat.CurrentVersion"/>, el lector
/// encadena migradores (de <see cref="SourceVersion"/> a <see cref="TargetVersion"/>) hasta llegar a la
/// versión actual. Si falta algún eslabón, el archivo no se puede abrir.
/// </para>
/// <para>
/// Existen seis migradores: de la 1.0 a la 1.1 (tipos de nodo ampliados), de la 1.1 a la 1.2 (tipos de
/// conector ampliados), de la 1.2 a la 1.3 (nodos libres y grupos ampliados), de la 1.3 a la 1.4
/// (disposiciones automáticas), de la 1.4 a la 1.5 (imágenes e iconos) y de la 1.5 a la 1.6 (plantillas de
/// nodo). Cada migrador nuevo se registra en
/// <see cref="TmmReader.DefaultMigrators"/> y lleva pruebas con archivos reales de la versión de origen.
/// </para>
/// </remarks>
public interface IFormatMigrator
{
    /// <summary>Versión que convierte.</summary>
    FormatVersion SourceVersion { get; }

    /// <summary>Versión que produce; debe ser posterior a <see cref="SourceVersion"/>.</summary>
    FormatVersion TargetVersion { get; }

    /// <summary>
    /// Convierte las partes en su sitio. Debe actualizar también los atributos <c>schemaVersion</c> y la
    /// versión del manifiesto.
    /// </summary>
    /// <param name="parts">Partes XML del archivo.</param>
    /// <param name="warnings">Avisos para el usuario, por ejemplo sobre datos que no tienen equivalente.</param>
    void Migrate(TmmParts parts, ICollection<TmmWarning> warnings);
}

/// <summary>Partes XML de un archivo <c>.tmm</c>, tal como las recibe un <see cref="IFormatMigrator"/>.</summary>
public sealed class TmmParts
{
    /// <summary>Crea el conjunto de partes.</summary>
    /// <param name="manifest">Contenido de <c>manifest.xml</c>.</param>
    /// <param name="map">Contenido de <c>map.xml</c>.</param>
    /// <param name="styles">Contenido de <c>styles.xml</c>, si existe.</param>
    public TmmParts(XDocument manifest, XDocument map, XDocument? styles)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(map);
        Manifest = manifest;
        Map = map;
        Styles = styles;
    }

    /// <summary>Contenido de <c>manifest.xml</c>.</summary>
    public XDocument Manifest { get; set; }

    /// <summary>Contenido de <c>map.xml</c>.</summary>
    public XDocument Map { get; set; }

    /// <summary>Contenido de <c>styles.xml</c>; <see langword="null"/> si el archivo no lo tiene.</summary>
    public XDocument? Styles { get; set; }
}
