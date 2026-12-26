namespace SGMM.Persistence;

/// <summary>
/// Constantes del formato de bibliotecas de estilos <c>.tmmstyle</c>. Véase <c>docs/formato/README.md</c>.
/// </summary>
/// <remarks>
/// Una biblioteca es un único documento XML (no un paquete ZIP) con el mismo vocabulario que la parte
/// <c>styles.xml</c> de los mapas y en su mismo espacio de nombres (<see cref="TmmFormat.XmlNamespace"/>).
/// Su versión es independiente de la del formato <c>.tmm</c>.
/// </remarks>
public static class TmmStyleFormat
{
    /// <summary>Extensión de los archivos, con el punto.</summary>
    public const string FileExtension = ".tmmstyle";

    /// <summary>Elemento raíz.</summary>
    public const string RootElement = "styleLibrary";

    /// <summary>Versión del formato de bibliotecas que escribe esta versión de la aplicación.</summary>
    public static FormatVersion CurrentVersion { get; } = new(1, 1);
}
