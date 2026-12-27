using System.Text.RegularExpressions;

namespace SGMM.Core.Model;

/// <summary>
/// Reglas de los destinos de los vínculos: URL escritas en el texto, rutas relativas al archivo del
/// mapa, carpetas y archivos ejecutables. No consulta el sistema de archivos.
/// </summary>
/// <remarks>
/// Una carpeta se guarda como un enlace <see cref="LinkKind.File"/> cuya ruta termina en un separador
/// (<c>\</c> o <c>/</c>); así se distingue de un archivo sin cambiar el formato.
/// </remarks>
public static partial class LinkTargets
{
    // Extensiones que ejecutan código al abrirlas (o que pueden apuntar a algo que lo hace).
    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".com", ".bat", ".cmd", ".ps1", ".psm1", ".psd1", ".vbs", ".vbe", ".js", ".jse",
        ".wsf", ".wsh", ".msi", ".msp", ".scr", ".pif", ".cpl", ".hta", ".jar", ".reg", ".lnk",
        ".url", ".msc", ".application", ".appref-ms", ".gadget", ".scf", ".inf", ".sys", ".dll",
    };

    private static readonly HashSet<string> SafeSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "http", "https", "mailto", "ftp",
    };

    /// <summary>
    /// El vínculo que se abre desde un nodo: su primer enlace o, si no tiene ninguno, la primera URL
    /// escrita en su texto (véase <see cref="FindUrls"/>).
    /// </summary>
    /// <param name="node">Nodo.</param>
    /// <returns>El vínculo, o <see langword="null"/> si no tiene.</returns>
    public static LinkRef? EffectiveLink(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (node.Links.Count > 0)
        {
            return node.Links[0];
        }

        var urls = FindUrls(node.Text);
        return urls.Count > 0 ? LinkRef.ToExternal(LinkKind.Url, NormalizeUrl(urls[0])) : null;
    }

    /// <summary>
    /// URL escritas en un texto: las que empiezan por <c>http://</c>, <c>https://</c> o <c>www.</c>, sin
    /// los signos de puntuación que las siguen (un punto final, una coma, un paréntesis de cierre sin
    /// abrir…).
    /// </summary>
    /// <param name="text">Texto.</param>
    /// <returns>Las URL, en el orden en el que aparecen.</returns>
    public static IReadOnlyList<string> FindUrls(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var urls = new List<string>();
        foreach (Match match in UrlPattern().Matches(text))
        {
            var url = TrimTrailingPunctuation(match.Value);
            var hostStart = url.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? 4 : url.IndexOf("://", StringComparison.Ordinal) + 3;
            if (url.Length > hostStart)
            {
                urls.Add(url);
            }
        }

        return urls;
    }

    /// <summary>
    /// Completa una dirección web: sin esquema (por ejemplo, <c>www.typsa.com</c>), le pone
    /// <c>https://</c>. Las que ya tienen esquema (<c>http:</c>, <c>mailto:</c>…) no cambian.
    /// </summary>
    /// <param name="url">Dirección.</param>
    public static string NormalizeUrl(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        var trimmed = url.Trim();
        return HasScheme(trimmed) ? trimmed : "https://" + trimmed;
    }

    /// <summary>
    /// Indica si una dirección se puede abrir sin preguntar: una URL absoluta con esquema
    /// <c>http</c>, <c>https</c>, <c>mailto</c> o <c>ftp</c>. Las demás (<c>file:</c>, protocolos de
    /// otras aplicaciones…) necesitan confirmación.
    /// </summary>
    /// <param name="url">Dirección.</param>
    public static bool IsSafeUrl(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        return Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && SafeSchemes.Contains(uri.Scheme);
    }

    /// <summary>
    /// Indica si abrir la ruta puede ejecutar un programa o un script (<c>.exe</c>, <c>.bat</c>,
    /// <c>.ps1</c>, <c>.vbs</c>, <c>.lnk</c>…), para pedir confirmación antes.
    /// </summary>
    /// <param name="path">Ruta del archivo.</param>
    public static bool IsExecutable(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var trimmed = path.Trim().TrimEnd('.', ' ');
        return !IsFolder(trimmed) && ExecutableExtensions.Contains(Path.GetExtension(trimmed));
    }

    /// <summary>Indica si la ruta de un enlace a archivo es una carpeta (termina en un separador).</summary>
    /// <param name="path">Ruta.</param>
    public static bool IsFolder(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return path.EndsWith('\\') || path.EndsWith('/');
    }

    /// <summary>Añade un separador al final de la ruta, si no lo tiene, para marcarla como carpeta.</summary>
    /// <param name="path">Ruta de la carpeta.</param>
    public static string AsFolder(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return IsFolder(path) ? path : path + Path.DirectorySeparatorChar;
    }

    /// <summary>
    /// Ruta absoluta de un enlace a archivo o carpeta. Una ruta relativa se toma desde la carpeta del
    /// archivo del mapa.
    /// </summary>
    /// <param name="target">Ruta guardada en el enlace.</param>
    /// <param name="mapFilePath">Archivo del mapa; <see langword="null"/> si no se ha guardado.</param>
    /// <returns>
    /// La ruta absoluta; o <see langword="null"/> si está vacía, no es válida, o es relativa y el mapa
    /// no tiene archivo.
    /// </returns>
    public static string? ResolvePath(string target, string? mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(target);
        var path = target.Trim();
        if (path.Length == 0)
        {
            return null;
        }

        try
        {
            if (Path.IsPathFullyQualified(path))
            {
                return Path.GetFullPath(path);
            }

            if (MapFolder(mapFilePath) is not { } folder || Path.IsPathRooted(path))
            {
                // Las rutas como «\carpeta» o «C:carpeta» dependen de la unidad o la carpeta actual.
                return null;
            }

            return Path.GetFullPath(Path.Combine(folder, path));
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    /// Ruta de un archivo o carpeta relativa a la carpeta del archivo del mapa (por ejemplo,
    /// <c>..\Informes\informe.pdf</c>). Conserva el separador final de las carpetas.
    /// </summary>
    /// <param name="fullPath">Ruta absoluta.</param>
    /// <param name="mapFilePath">Archivo del mapa.</param>
    /// <returns>
    /// La ruta relativa; o <see langword="null"/> si no se puede expresar así (otra unidad u otro
    /// servidor) o alguna de las rutas no es válida.
    /// </returns>
    public static string? MakeRelative(string fullPath, string mapFilePath)
    {
        ArgumentNullException.ThrowIfNull(fullPath);
        ArgumentNullException.ThrowIfNull(mapFilePath);
        if (MapFolder(mapFilePath) is not { } folder)
        {
            return null;
        }

        try
        {
            if (!Path.IsPathFullyQualified(fullPath))
            {
                return null;
            }

            var relative = Path.GetRelativePath(folder, Path.GetFullPath(fullPath));
            if (Path.IsPathRooted(relative))
            {
                return null;
            }

            return IsFolder(fullPath) ? AsFolder(relative) : relative;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static string? MapFolder(string? mapFilePath)
    {
        if (string.IsNullOrWhiteSpace(mapFilePath))
        {
            return null;
        }

        try
        {
            return Path.IsPathFullyQualified(mapFilePath) ? Path.GetDirectoryName(Path.GetFullPath(mapFilePath)) : null;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static bool HasScheme(string url) =>
        url.Contains("://", StringComparison.Ordinal) || SchemePrefix().IsMatch(url);

    private static string TrimTrailingPunctuation(string url)
    {
        var end = url.Length;
        while (end > 0)
        {
            var c = url[end - 1];
            if (c is '.' or ',' or ';' or ':' or '!' or '?' or '\'' or '"' or '»' or '”' or '’' or '…')
            {
                end--;
            }
            else if (c is ')' or ']' or '}' && !IsBalanced(url.AsSpan(0, end), c))
            {
                end--;
            }
            else
            {
                break;
            }
        }

        return url[..end];
    }

    // Un paréntesis de cierre forma parte de la URL si tiene su apertura dentro (p. ej., Wikipedia).
    private static bool IsBalanced(ReadOnlySpan<char> url, char close)
    {
        var open = close switch { ')' => '(', ']' => '[', _ => '{' };
        var depth = 0;
        foreach (var c in url)
        {
            if (c == open)
            {
                depth++;
            }
            else if (c == close)
            {
                depth--;
            }
        }

        return depth >= 0;
    }

    [GeneratedRegex(@"(?:https?://|www\.)[^\s<>""«»]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UrlPattern();

    // Esquemas que no llevan «//» («mailto:», «tel:»…): una lista cerrada, para no confundirlos con «C:».
    [GeneratedRegex(@"^(?:mailto|tel|news|urn):", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SchemePrefix();
}
