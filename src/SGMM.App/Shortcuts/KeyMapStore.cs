using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace SGMM.App.Shortcuts;

/// <summary>
/// Lee y guarda el mapa de atajos en <c>%APPDATA%\TYPSA\SGMM\keymap.xml</c>.
/// </summary>
/// <remarks>
/// <para>Solo se guardan los comandos cuyos atajos se han cambiado; los demás usan los de por defecto.
/// Así, un comando nuevo de una versión posterior trae su atajo aunque el usuario ya tenga el archivo.</para>
/// <code>
/// &lt;keymap xmlns="urn:typsa:sgmm:keymap" version="1.0"&gt;
///   &lt;command id="Duplicate"&gt;&lt;shortcut&gt;Ctrl+Shift+D&lt;/shortcut&gt;&lt;/command&gt;
///   &lt;command id="Print" /&gt;  &lt;!-- sin atajo --&gt;
/// &lt;/keymap&gt;
/// </code>
/// <para>La lectura es tolerante: si el archivo no existe o está dañado se usan los atajos por defecto,
/// y se ignoran los comandos que no se conocen y las combinaciones que no se entienden.</para>
/// </remarks>
public sealed class KeyMapStore
{
    /// <summary>Espacio de nombres del XML.</summary>
    public static readonly XNamespace Namespace = "urn:typsa:sgmm:keymap";

    private const string FormatVersion = "1.0";

    /// <summary>Crea el almacén.</summary>
    /// <param name="path">Archivo; por defecto, el de la carpeta de datos del usuario.</param>
    public KeyMapStore(string? path = null)
    {
        Path = path ?? System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TYPSA", "SGMM", "keymap.xml");
    }

    /// <summary>Ruta del archivo.</summary>
    public string Path { get; }

    /// <summary>Lee el mapa de atajos; si no se puede leer, devuelve el de por defecto.</summary>
    /// <param name="registry">Registro de comandos.</param>
    public KeyMap Load(CommandRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        var map = new KeyMap(registry);
        try
        {
            if (File.Exists(Path))
            {
                map.Load(Parse(XDocument.Load(Path)));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or XmlException)
        {
            // Un archivo de atajos ilegible no debe impedir trabajar: se usan los de por defecto.
        }

        return map;
    }

    /// <summary>
    /// Guarda el mapa de atajos. Escribe primero un temporal en la misma carpeta y después sustituye el archivo.
    /// </summary>
    /// <param name="map">Mapa de atajos.</param>
    /// <exception cref="IOException">Si no se puede escribir.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso.</exception>
    public void Save(KeyMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!;
        Directory.CreateDirectory(folder);
        var temp = System.IO.Path.Combine(folder, $".keymap-{Guid.NewGuid():N}.tmp");
        try
        {
            ToXml(map).Save(temp);
            File.Move(temp, Path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }

    /// <summary>Documento XML con los atajos cambiados del mapa.</summary>
    /// <param name="map">Mapa de atajos.</param>
    public static XDocument ToXml(KeyMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XComment(" Atajos de teclado de SGMM. Solo están los que se han cambiado; los demás son los de por defecto. "),
            new XElement(
                Namespace + "keymap",
                new XAttribute("version", FormatVersion),
                map.GetCustomizations().Select(c => new XElement(
                    Namespace + "command",
                    new XAttribute("id", c.Key),
                    c.Value.Select(chord => new XElement(Namespace + "shortcut", chord.ToStorageString()))))));
    }

    /// <summary>Atajos cambiados que contiene el documento. Lo que no se entiende se ignora.</summary>
    /// <param name="document">Documento.</param>
    public static IReadOnlyList<KeyValuePair<string, IReadOnlyList<KeyChord>>> Parse(XDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var root = document.Root;
        if (root is null || root.Name != Namespace + "keymap")
        {
            return [];
        }

        var result = new List<KeyValuePair<string, IReadOnlyList<KeyChord>>>();
        foreach (var command in root.Elements(Namespace + "command"))
        {
            var id = (string?)command.Attribute("id");
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            var shortcuts = command.Elements(Namespace + "shortcut").ToList();
            var chords = new List<KeyChord>();
            foreach (var shortcut in shortcuts)
            {
                if (KeyChord.TryParse(shortcut.Value, out var chord))
                {
                    chords.Add(chord);
                }
            }

            if (shortcuts.Count > 0 && chords.Count == 0)
            {
                // No se entiende ninguno de sus atajos: el comando se queda con los de por defecto.
                continue;
            }

            result.Add(KeyValuePair.Create(id.Trim(), (IReadOnlyList<KeyChord>)chords));
        }

        return result;
    }
}
