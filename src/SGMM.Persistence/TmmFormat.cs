using System.Reflection;

namespace SGMM.Persistence;

/// <summary>
/// Constantes del formato de archivo <c>.tmm</c> (TYPSA Mind Map). Véase <c>docs/formato/README.md</c>.
/// </summary>
public static class TmmFormat
{
    /// <summary>Extensión de los archivos, con el punto.</summary>
    public const string FileExtension = ".tmm";

    /// <summary>Espacio de nombres XML de todas las partes del paquete.</summary>
    public const string XmlNamespace = "urn:typsa:sgmm:tmm";

    /// <summary>Entrada del paquete con la versión del formato y de la aplicación.</summary>
    public const string ManifestEntry = "manifest.xml";

    /// <summary>Entrada del paquete con los nodos, los conectores y los grupos.</summary>
    public const string MapEntry = "map.xml";

    /// <summary>Entrada del paquete con la paleta de estilos y los ajustes generales.</summary>
    public const string StylesEntry = "styles.xml";

    /// <summary>Carpeta del paquete con los adjuntos binarios (imágenes incrustadas).</summary>
    public const string AssetsFolder = "assets/";

    /// <summary>Nombre de la aplicación que se escribe en el manifiesto.</summary>
    public const string ApplicationName = "SGMM";

    /// <summary>Versión del formato que escribe esta versión de la aplicación.</summary>
    public static FormatVersion CurrentVersion { get; } = new(1, 4);

    /// <summary>
    /// Versión de la aplicación que se escribe en el manifiesto (<c>Version</c> de <c>Directory.Build.props</c>,
    /// sin el sufijo <c>+commit</c> que añade el SDK).
    /// </summary>
    public static string ApplicationVersion { get; } = ReadApplicationVersion();

    private static string ReadApplicationVersion()
    {
        var assembly = typeof(TmmFormat).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "0.0.0";
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus < 0 ? version : version[..plus];
    }
}
