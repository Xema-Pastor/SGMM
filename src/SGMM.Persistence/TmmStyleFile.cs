using System.Text;
using System.Xml;
using System.Xml.Linq;
using SGMM.Core.Styles;
using SGMM.Persistence.Xml;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence;

/// <summary>Resultado de leer una biblioteca de estilos <c>.tmmstyle</c>.</summary>
/// <param name="Library">Biblioteca leída.</param>
/// <param name="FileVersion">Versión del formato con la que se guardó.</param>
/// <param name="Warnings">Avisos de la lectura tolerante; vacío si el archivo estaba completo y era coherente.</param>
public sealed record TmmStyleLoadResult(StyleLibrary Library, FormatVersion FileVersion, IReadOnlyList<TmmWarning> Warnings);

/// <summary>Lee y escribe bibliotecas de estilos <c>.tmmstyle</c>.</summary>
/// <remarks>
/// <para>La lectura es tolerante, como la de los mapas: lo que no se reconoce o no es coherente se
/// ignora o se corrige y se informa en <see cref="TmmStyleLoadResult.Warnings"/>. Solo se rechaza el
/// archivo (<see cref="TmmFormatException"/>) si el XML está mal formado o tiene una DTD, si la raíz
/// no es <c>&lt;styleLibrary&gt;</c> del espacio de nombres del formato o si la versión falta o es
/// de una versión mayor posterior.</para>
/// </remarks>
public static class TmmStyleFile
{
    private const string Part = "biblioteca";
    private static readonly string[] RootAttributes = ["formatVersion", "name", "description"];

    private static readonly XmlReaderSettings ReaderSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        CloseInput = false,
    };

    private static readonly XmlWriterSettings WriterSettings = new()
    {
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        Indent = true,
        IndentChars = "  ",
        NewLineChars = "\n",
        NewLineHandling = NewLineHandling.Entitize,
        CloseOutput = false,
    };

    /// <summary>Escribe la biblioteca en un flujo.</summary>
    /// <param name="library">Biblioteca.</param>
    /// <param name="stream">Flujo de destino; queda abierto.</param>
    public static void Write(StyleLibrary library, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(stream);
        using var writer = XmlWriter.Create(stream, WriterSettings);
        ToXml(library).Save(writer);
    }

    /// <summary>Lee una biblioteca de un flujo.</summary>
    /// <param name="stream">Flujo con el XML; queda abierto.</param>
    /// <param name="fallbackName">Nombre que se usa si el archivo no indica el suyo (por ejemplo, el del archivo).</param>
    /// <returns>La biblioteca, la versión del archivo y los avisos.</returns>
    /// <exception cref="TmmFormatException">Si el archivo no es una biblioteca de estilos válida.</exception>
    public static TmmStyleLoadResult Read(Stream stream, string fallbackName = "Estilo sin nombre")
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(fallbackName);

        XDocument document;
        try
        {
            using var reader = XmlReader.Create(stream, ReaderSettings);
            document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        }
        catch (XmlException e)
        {
            throw new TmmFormatException(TmmErrorKind.Corrupt, $"El archivo no es una biblioteca de estilos válida: el XML está dañado ({e.Message}).", e);
        }

        var root = document.Root;
        if (root is null || root.Name != N(TmmStyleFormat.RootElement))
        {
            throw new TmmFormatException(
                TmmErrorKind.Corrupt,
                $"El archivo no es una biblioteca de estilos válida: no tiene el elemento <{TmmStyleFormat.RootElement}> del espacio de nombres {TmmFormat.XmlNamespace}.");
        }

        var warnings = new List<TmmWarning>();
        var r = new PartReader(Part, warnings);
        var version = ReadVersion(root, r);
        r.CheckKnown(root, "la biblioteca", RootAttributes, StylesXml.ContentElements);

        var name = PartReader.Optional(root, "name") is { } n && !string.IsNullOrWhiteSpace(n) ? n.Trim() : null;
        if (name is null)
        {
            r.Warn($"La biblioteca no tiene nombre; se usa «{fallbackName}».");
        }

        var description = PartReader.Optional(root, "description");
        var content = StylesXml.ReadContent(root, r);
        var library = new StyleLibrary
        {
            Name = name ?? fallbackName.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description,
            Settings = content.Settings,
            NodeTypes = Distinct(content.NodeTypes, t => t.Id, "nodo", r),
            ConnectorTypes = Distinct(content.ConnectorTypes, t => t.Id, "conector", r),
            GroupTypes = Distinct(content.GroupTypes, t => t.Id, "grupo", r),
        };
        return new TmmStyleLoadResult(library, version, warnings);
    }

    /// <summary>
    /// Guarda la biblioteca con un guardado seguro: escribe un temporal en la misma carpeta, comprueba
    /// que se puede leer y solo entonces sustituye el archivo de destino.
    /// </summary>
    /// <param name="library">Biblioteca.</param>
    /// <param name="path">Ruta del archivo de destino.</param>
    /// <exception cref="IOException">Si no se puede escribir o sustituir el archivo.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso para escribir.</exception>
    public static void Save(StyleLibrary library, string path)
    {
        ArgumentNullException.ThrowIfNull(library);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath) ?? throw new ArgumentException("La ruta no tiene carpeta.", nameof(path));
        var tempPath = Path.Combine(directory, $"~{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                Write(library, stream);
                stream.Flush(flushToDisk: true);
                stream.Position = 0;
                try
                {
                    Read(stream);
                }
                catch (TmmFormatException e)
                {
                    throw new IOException("El archivo temporal no se puede leer; no se sustituye el original.", e);
                }
            }

            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch
        {
            try
            {
                File.Delete(tempPath);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // El temporal queda en la carpeta, pero el original está intacto.
            }

            throw;
        }
    }

    /// <summary>Abre una biblioteca de un archivo.</summary>
    /// <param name="path">Ruta del archivo.</param>
    /// <returns>La biblioteca, la versión del archivo y los avisos.</returns>
    /// <exception cref="TmmFormatException">Si el archivo no es una biblioteca válida.</exception>
    /// <exception cref="IOException">Si el archivo no existe o no se puede leer.</exception>
    public static TmmStyleLoadResult Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        var fallback = Path.GetFileNameWithoutExtension(path);
        return Read(stream, string.IsNullOrWhiteSpace(fallback) ? "Estilo sin nombre" : fallback);
    }

    private static XDocument ToXml(StyleLibrary library)
    {
        var root = new XElement(
            N(TmmStyleFormat.RootElement),
            new XAttribute("formatVersion", TmmStyleFormat.CurrentVersion.ToString()),
            new XAttribute("name", Clean(library.Name)));
        if (!string.IsNullOrWhiteSpace(library.Description))
        {
            root.Add(new XAttribute("description", Clean(library.Description)));
        }

        root.Add(StylesXml.WriteContent(new StylesData(library.Settings, library.NodeTypes, library.ConnectorTypes, library.GroupTypes)));
        return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
    }

    private static FormatVersion ReadVersion(XElement root, PartReader r)
    {
        var text = PartReader.Optional(root, "formatVersion");
        if (!FormatVersion.TryParse(text, out var version))
        {
            throw new TmmFormatException(
                TmmErrorKind.UnsupportedVersion,
                text is null
                    ? "El archivo no indica la versión del formato de bibliotecas de estilos."
                    : $"No se reconoce la versión «{text}» del formato de bibliotecas de estilos.");
        }

        var current = TmmStyleFormat.CurrentVersion;
        if (version.Major > current.Major)
        {
            throw new TmmFormatException(
                TmmErrorKind.UnsupportedVersion,
                $"La biblioteca usa la versión {version} del formato, posterior a la que admite esta aplicación ({current}). Actualice SGMM para usarla.");
        }

        if (version > current)
        {
            r.Warn($"La biblioteca usa la versión {version} del formato, posterior a la {current}: se ignorarán los datos que esta versión de SGMM no reconoce.");
        }

        return version;
    }

    private static List<T> Distinct<T>(IEnumerable<T> types, Func<T, string> idOf, string kind, PartReader r)
    {
        var result = new List<T>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var type in types)
        {
            var id = idOf(type);
            if (string.IsNullOrWhiteSpace(id))
            {
                r.Warn($"Se descarta un tipo de {kind} sin identificador.");
            }
            else if (!ids.Add(id))
            {
                r.Warn($"El tipo de {kind} «{id}» está repetido; se conserva el primero.");
            }
            else
            {
                result.Add(type);
            }
        }

        return result;
    }
}
