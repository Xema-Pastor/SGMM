using System.IO;
using System.Text.Json;
using SGMM.Core.Styles;
using SGMM.Persistence;

namespace SGMM.App.Services;

/// <summary>Procedencia de una biblioteca de estilos.</summary>
public enum StyleLibrarySource
{
    /// <summary>Estilo de ejemplo incluido en SGMM (solo lectura).</summary>
    Example,

    /// <summary>Biblioteca del usuario, en <see cref="StyleLibraryStore.UserFolder"/>.</summary>
    User,

    /// <summary>Biblioteca de la carpeta corporativa compartida (solo lectura).</summary>
    Corporate,
}

/// <summary>Una biblioteca de estilos disponible, con su procedencia.</summary>
/// <param name="Key">Clave estable (procedencia y archivo), la que se guarda como biblioteca predeterminada.</param>
/// <param name="Source">Procedencia.</param>
/// <param name="Library">Biblioteca.</param>
/// <param name="FilePath">Archivo; <see langword="null"/> en los ejemplos.</param>
public sealed record StyleLibraryEntry(string Key, StyleLibrarySource Source, StyleLibrary Library, string? FilePath)
{
    /// <summary>Indica si se puede borrar desde SGMM (solo las del usuario).</summary>
    public bool CanDelete => Source == StyleLibrarySource.User;
}

/// <summary>Resultado de listar las bibliotecas disponibles.</summary>
/// <param name="Entries">Bibliotecas: primero los ejemplos, después las corporativas y al final las del usuario, cada grupo por nombre.</param>
/// <param name="Problems">Archivos o carpetas que no se han podido leer, para informar al usuario.</param>
public sealed record StyleLibraryListing(IReadOnlyList<StyleLibraryEntry> Entries, IReadOnlyList<string> Problems);

/// <summary>Estilo de ejemplo incluido en SGMM.</summary>
/// <param name="Id">Identificador estable (el nombre del recurso sin extensión).</param>
/// <param name="Library">Biblioteca.</param>
public sealed record ExampleStyleLibrary(string Id, StyleLibrary Library);

/// <summary>
/// Bibliotecas de estilos disponibles y preferencias asociadas: la carpeta del usuario
/// (<c>%APPDATA%\TYPSA\SGMM\styles</c>), la carpeta corporativa compartida, los estilos de ejemplo
/// y la biblioteca predeterminada para los mapas nuevos.
/// </summary>
/// <remarks>
/// <para>Las preferencias (carpeta corporativa y biblioteca predeterminada) se guardan en
/// <c>%APPDATA%\TYPSA\SGMM\estilos.json</c>. Si ese archivo no existe o está dañado, se empieza sin
/// preferencias; los errores al escribirlo se ignoran.</para>
/// <para>La carpeta corporativa es la que configura el usuario o, si no ha configurado ninguna, la de
/// la variable de entorno <see cref="CorporateFolderVariable"/>, para que el departamento de sistemas
/// pueda fijarla en todos los equipos. Las bibliotecas corporativas y los ejemplos son de solo lectura.</para>
/// </remarks>
public sealed class StyleLibraryStore
{
    /// <summary>Variable de entorno con la carpeta corporativa predeterminada.</summary>
    public const string CorporateFolderVariable = "SGMM_ESTILOS_CORPORATIVOS";

    private const string ExamplePrefix = "ejemplo:";
    private const string UserPrefix = "usuario:";
    private const string CorporatePrefix = "corporativa:";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _settingsPath;
    private readonly IReadOnlyList<ExampleStyleLibrary> _examples;
    private readonly string? _environmentCorporateFolder;
    private Preferences _preferences;

    /// <summary>Crea el almacén.</summary>
    /// <param name="examples">Estilos de ejemplo.</param>
    /// <param name="userFolder">Carpeta de las bibliotecas del usuario; por defecto, la de su carpeta de datos.</param>
    /// <param name="settingsPath">Archivo de preferencias; por defecto, el de la carpeta de datos del usuario.</param>
    /// <param name="environmentCorporateFolder">
    /// Carpeta corporativa si el usuario no ha configurado ninguna; por defecto, la de la variable
    /// <see cref="CorporateFolderVariable"/>.
    /// </param>
    public StyleLibraryStore(
        IReadOnlyList<ExampleStyleLibrary> examples,
        string? userFolder = null,
        string? settingsPath = null,
        string? environmentCorporateFolder = null)
    {
        ArgumentNullException.ThrowIfNull(examples);
        var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TYPSA", "SGMM");
        _examples = examples;
        UserFolder = userFolder ?? Path.Combine(dataFolder, "styles");
        _settingsPath = settingsPath ?? Path.Combine(dataFolder, "estilos.json");
        _environmentCorporateFolder = environmentCorporateFolder ?? Environment.GetEnvironmentVariable(CorporateFolderVariable);
        _preferences = LoadPreferences(_settingsPath);
    }

    /// <summary>Carpeta de las bibliotecas del usuario. Se crea al guardar la primera.</summary>
    public string UserFolder { get; }

    /// <summary>Carpeta corporativa configurada por el usuario; <see langword="null"/> si no ha configurado ninguna.</summary>
    public string? ConfiguredCorporateFolder => _preferences.CorporateFolder;

    /// <summary>Carpeta corporativa que se usa: la configurada o, si no hay, la de la variable de entorno.</summary>
    public string? CorporateFolder => Blank(_preferences.CorporateFolder) ?? Blank(_environmentCorporateFolder);

    /// <summary>Clave de la biblioteca predeterminada para los mapas nuevos; <see langword="null"/> si no hay.</summary>
    public string? DefaultKey => _preferences.DefaultLibrary;

    /// <summary>Configura la carpeta corporativa y la guarda en las preferencias.</summary>
    /// <param name="folder">Carpeta; <see langword="null"/> o vacío para usar la de la variable de entorno.</param>
    public void SetCorporateFolder(string? folder)
    {
        _preferences = _preferences with { CorporateFolder = Blank(folder) };
        SavePreferences();
    }

    /// <summary>Marca una biblioteca como predeterminada para los mapas nuevos y lo guarda en las preferencias.</summary>
    /// <param name="key">Clave (<see cref="StyleLibraryEntry.Key"/>); <see langword="null"/> para quitar la predeterminada.</param>
    public void SetDefault(string? key)
    {
        _preferences = _preferences with { DefaultLibrary = Blank(key) };
        SavePreferences();
    }

    /// <summary>
    /// Lista las bibliotecas disponibles. Los archivos que no se pueden leer se omiten y se anotan en
    /// <see cref="StyleLibraryListing.Problems"/>; una carpeta corporativa inaccesible también.
    /// </summary>
    public StyleLibraryListing LoadAll()
    {
        var entries = new List<StyleLibraryEntry>();
        var problems = new List<string>();
        entries.AddRange(_examples
            .Select(e => new StyleLibraryEntry(ExamplePrefix + e.Id, StyleLibrarySource.Example, e.Library, FilePath: null))
            .OrderBy(e => e.Library.Name, StringComparer.CurrentCultureIgnoreCase));

        if (CorporateFolder is { } corporate)
        {
            if (Directory.Exists(corporate))
            {
                entries.AddRange(LoadFolder(corporate, StyleLibrarySource.Corporate, CorporatePrefix, problems));
            }
            else
            {
                problems.Add($"No se encuentra la carpeta corporativa «{corporate}».");
            }
        }

        if (Directory.Exists(UserFolder))
        {
            entries.AddRange(LoadFolder(UserFolder, StyleLibrarySource.User, UserPrefix, problems));
        }

        return new StyleLibraryListing(entries, problems);
    }

    /// <summary>Carga la biblioteca predeterminada para los mapas nuevos.</summary>
    /// <returns>La biblioteca, o <see langword="null"/> si no hay ninguna marcada o ya no se puede leer.</returns>
    public StyleLibrary? LoadDefault()
    {
        if (DefaultKey is not { } key)
        {
            return null;
        }

        if (key.StartsWith(ExamplePrefix, StringComparison.Ordinal))
        {
            var id = key[ExamplePrefix.Length..];
            return _examples.FirstOrDefault(e => e.Id == id)?.Library;
        }

        if (PathOf(key) is not { } path)
        {
            return null;
        }

        try
        {
            return TmmStyleFile.Load(path).Library;
        }
        catch (Exception e) when (e is TmmFormatException or IOException or UnauthorizedAccessException)
        {
            // La biblioteca se ha borrado, movido o dañado: el mapa nuevo usa los estilos predeterminados.
            return null;
        }
    }

    /// <summary>Ruta que tendría en la carpeta del usuario una biblioteca con ese nombre.</summary>
    /// <param name="name">Nombre de la biblioteca.</param>
    public string UserPathFor(string name) => Path.Combine(UserFolder, SafeFileName(name) + TmmStyleFormat.FileExtension);

    /// <summary>
    /// Guarda una biblioteca en la carpeta del usuario, en el archivo que corresponde a su nombre
    /// (<see cref="UserPathFor"/>). Si ya existe, lo sustituye.
    /// </summary>
    /// <param name="library">Biblioteca.</param>
    /// <returns>La entrada de la biblioteca guardada.</returns>
    /// <exception cref="IOException">Si no se puede escribir.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso.</exception>
    public StyleLibraryEntry SaveToUserFolder(StyleLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        Directory.CreateDirectory(UserFolder);
        var path = UserPathFor(library.Name);
        TmmStyleFile.Save(library, path);
        return new StyleLibraryEntry(UserPrefix + Path.GetFileName(path), StyleLibrarySource.User, library, path);
    }

    /// <summary>
    /// Copia una biblioteca a la carpeta del usuario. Si ya hay un archivo con ese nombre, se le
    /// añade un número: nunca se sustituye una biblioteca existente al importar.
    /// </summary>
    /// <param name="sourcePath">Archivo <c>.tmmstyle</c>.</param>
    /// <returns>La entrada de la biblioteca importada y los avisos de la lectura.</returns>
    /// <exception cref="TmmFormatException">Si el archivo no es una biblioteca de estilos válida.</exception>
    /// <exception cref="IOException">Si no se puede leer o escribir.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso.</exception>
    public (StyleLibraryEntry Entry, IReadOnlyList<TmmWarning> Warnings) Import(string sourcePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        var result = TmmStyleFile.Load(sourcePath);
        Directory.CreateDirectory(UserFolder);
        var path = UniqueUserPath(result.Library.Name);
        TmmStyleFile.Save(result.Library, path);
        return (new StyleLibraryEntry(UserPrefix + Path.GetFileName(path), StyleLibrarySource.User, result.Library, path), result.Warnings);
    }

    /// <summary>Guarda una copia de la biblioteca en el archivo indicado.</summary>
    /// <param name="library">Biblioteca.</param>
    /// <param name="path">Archivo de destino.</param>
    /// <exception cref="IOException">Si no se puede escribir.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso.</exception>
    public static void Export(StyleLibrary library, string path) => TmmStyleFile.Save(library, path);

    /// <summary>
    /// Borra una biblioteca del usuario. Si era la predeterminada, deja de haber predeterminada.
    /// </summary>
    /// <param name="entry">Biblioteca; debe ser del usuario.</param>
    /// <exception cref="InvalidOperationException">Si no es una biblioteca del usuario.</exception>
    /// <exception cref="IOException">Si no se puede borrar.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso.</exception>
    public void Delete(StyleLibraryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!entry.CanDelete || entry.FilePath is null)
        {
            throw new InvalidOperationException("Solo se pueden borrar las bibliotecas del usuario.");
        }

        File.Delete(entry.FilePath);
        if (string.Equals(DefaultKey, entry.Key, StringComparison.OrdinalIgnoreCase))
        {
            SetDefault(null);
        }
    }

    /// <summary>
    /// Indica si cambiar el nombre de una biblioteca del usuario a <paramref name="name"/> chocaría con
    /// otra biblioteca de la carpeta del usuario.
    /// </summary>
    /// <param name="entry">Biblioteca que se renombra.</param>
    /// <param name="name">Nombre nuevo.</param>
    public bool WouldCollide(StyleLibraryEntry entry, string name)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(name);
        var path = UserPathFor(name.Trim());
        return !SamePath(path, entry.FilePath) && File.Exists(path);
    }

    /// <summary>
    /// Cambia el nombre y la descripción de una biblioteca del usuario. Si el nombre cambia, el
    /// archivo pasa a llamarse como el nombre nuevo (<see cref="UserPathFor"/>) y, si era la
    /// predeterminada, lo sigue siendo.
    /// </summary>
    /// <param name="entry">Biblioteca; debe ser del usuario.</param>
    /// <param name="name">Nombre nuevo; no puede estar vacío.</param>
    /// <param name="description">Descripción nueva; vacía o <see langword="null"/> para quitarla.</param>
    /// <returns>La entrada de la biblioteca con sus datos nuevos.</returns>
    /// <exception cref="InvalidOperationException">
    /// Si no es una biblioteca del usuario o si ya hay otra con ese nombre (<see cref="WouldCollide"/>).
    /// </exception>
    /// <exception cref="IOException">Si no se puede escribir.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso.</exception>
    public StyleLibraryEntry UpdateProperties(StyleLibraryEntry entry, string name, string? description)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (!entry.CanDelete || entry.FilePath is null)
        {
            throw new InvalidOperationException("Solo se pueden cambiar las bibliotecas del usuario.");
        }

        if (WouldCollide(entry, name))
        {
            throw new InvalidOperationException($"Ya hay una biblioteca «{name.Trim()}» en Mis estilos.");
        }

        var library = entry.Library with { Name = name.Trim(), Description = Blank(description) };
        var path = UserPathFor(library.Name);
        var key = UserPrefix + Path.GetFileName(path);
        TmmStyleFile.Save(library, path);
        if (!SamePath(path, entry.FilePath))
        {
            // El archivo nuevo ya está escrito: si falla el borrado del antiguo, la biblioteca aparece dos veces, pero no se pierde.
            File.Delete(entry.FilePath);
            if (IsDefault(entry.Key))
            {
                SetDefault(key);
            }
        }

        return new StyleLibraryEntry(key, StyleLibrarySource.User, library, path);
    }

    /// <summary>Indica si la clave es la de la biblioteca predeterminada.</summary>
    /// <param name="key">Clave.</param>
    public bool IsDefault(string key) => string.Equals(DefaultKey, key, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Nombre de archivo válido para una biblioteca: sin los caracteres que Windows no admite y de 80
    /// caracteres como mucho. Sin extensión.
    /// </summary>
    /// <param name="name">Nombre de la biblioteca.</param>
    public static string SafeFileName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string([.. name.Select(c => invalid.Contains(c) || char.IsControl(c) ? '_' : c)]).Trim().TrimEnd('.');
        if (cleaned.Length > 80)
        {
            cleaned = cleaned[..80].TrimEnd();
        }

        return cleaned.Length == 0 ? "Estilo" : cleaned;
    }

    private string UniqueUserPath(string name)
    {
        var path = UserPathFor(name);
        var baseName = Path.GetFileNameWithoutExtension(path);
        for (var n = 2; File.Exists(path); n++)
        {
            path = Path.Combine(UserFolder, $"{baseName} ({n}){TmmStyleFormat.FileExtension}");
        }

        return path;
    }

    private string? PathOf(string key)
    {
        var (prefix, folder) = key.StartsWith(UserPrefix, StringComparison.Ordinal) ? (UserPrefix, UserFolder)
            : key.StartsWith(CorporatePrefix, StringComparison.Ordinal) ? (CorporatePrefix, CorporateFolder)
            : (null, null);
        if (prefix is null || folder is null)
        {
            return null;
        }

        var fileName = key[prefix.Length..];
        return fileName.Length == 0 || fileName != Path.GetFileName(fileName) ? null : Path.Combine(folder, fileName);
    }

    private static IEnumerable<StyleLibraryEntry> LoadFolder(string folder, StyleLibrarySource source, string prefix, List<string> problems)
    {
        string[] files;
        try
        {
            files = Directory.GetFiles(folder, "*" + TmmStyleFormat.FileExtension);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            problems.Add($"No se puede leer la carpeta «{folder}»: {e.Message}");
            return [];
        }

        var entries = new List<StyleLibraryEntry>();
        foreach (var file in files)
        {
            try
            {
                var library = TmmStyleFile.Load(file).Library;
                entries.Add(new StyleLibraryEntry(prefix + Path.GetFileName(file), source, library, file));
            }
            catch (Exception e) when (e is TmmFormatException or IOException or UnauthorizedAccessException)
            {
                problems.Add($"Se omite «{Path.GetFileName(file)}»: {e.Message}");
            }
        }

        return entries.OrderBy(e => e.Library.Name, StringComparer.CurrentCultureIgnoreCase);
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static bool SamePath(string a, string? b) =>
        b is not null && string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    private static Preferences LoadPreferences(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path)) ?? new Preferences(null, null);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            // Unas preferencias ilegibles no deben impedir trabajar: se empieza sin ellas.
        }

        return new Preferences(null, null);
    }

    private void SavePreferences()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_settingsPath))!);
            File.WriteAllText(_settingsPath, JsonSerializer.Serialize(_preferences, JsonOptions));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Perder las preferencias no debe impedir trabajar.
        }
    }

    /// <summary>Contenido de <c>estilos.json</c>.</summary>
    /// <param name="CorporateFolder">Carpeta corporativa configurada.</param>
    /// <param name="DefaultLibrary">Clave de la biblioteca predeterminada.</param>
    private sealed record Preferences(
        [property: System.Text.Json.Serialization.JsonPropertyName("carpetaCorporativa")] string? CorporateFolder,
        [property: System.Text.Json.Serialization.JsonPropertyName("predeterminada")] string? DefaultLibrary);
}
