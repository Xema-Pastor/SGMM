using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace SGMM.App.Icons;

/// <summary>
/// Biblioteca Tabler Icons (licencia MIT, https://tabler.io/icons): un subconjunto incluido en la aplicación
/// y, si el usuario la descarga, la colección completa de iconos de contorno.
/// </summary>
/// <remarks>
/// <para>
/// El subconjunto (<c>Icons/Tabler/tabler-subset.json</c>, recurso incrustado) lo genera
/// <c>tools/tabler/GenerarSubconjunto.cs</c> a partir de los archivos del paquete npm <c>@tabler/icons</c>.
/// </para>
/// <para>
/// La colección completa se descarga de jsDelivr con la versión fijada en <see cref="Version"/>: dos archivos
/// JSON del paquete (los trazados de todos los iconos y sus metadatos) y la licencia. Cada archivo se
/// comprueba con su huella SHA-256 antes de usarlo, así que un archivo alterado o de otra versión se
/// rechaza. Se guardan en <c>%APPDATA%\TYPSA\SGMM\icons\tabler\&lt;versión&gt;</c>.
/// </para>
/// </remarks>
public sealed class TablerIconProvider : IIconProvider
{
    /// <summary>Identificador de la biblioteca en las claves de los iconos.</summary>
    public const string LibraryId = "tabler";

    /// <summary>Versión del paquete <c>@tabler/icons</c> que se descarga.</summary>
    public const string Version = "3.62.0";

    /// <summary>Dirección base de los archivos del paquete en jsDelivr.</summary>
    public const string CdnBase = "https://cdn.jsdelivr.net/npm/@tabler/icons@" + Version + "/";

    private const string SubsetResource = "SGMM.App.Icons.Tabler.tabler-subset.json";

    /// <summary>Archivos que se descargan, con su huella SHA-256 (en hexadecimal) de la versión fijada.</summary>
    internal static readonly IReadOnlyList<(string Name, string Sha256)> DownloadFiles =
    [
        ("tabler-nodes-outline.json", "E4265BF298DCE3FDAB96D3473021CE648E062E9873D2052F659A617520F0027B"),
        ("icons.json", "043C5F6196BE99171A913CB5FD77C09DAFC2AF638CBA5E313A6B2FF2BE1F34AB"),
        ("LICENSE", "B740A1D46122672DA62833E97F7E7C8A13FA85CBC7445B584B297CC00DDE93DB"),
    ];

    /// <summary>Nombres en español de las categorías de Tabler.</summary>
    private static readonly Dictionary<string, string> CategoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Animals"] = "Animales", ["Arrows"] = "Flechas", ["Badges"] = "Insignias", ["Brand"] = "Marcas",
        ["Buildings"] = "Edificios", ["Charts"] = "Gráficos", ["Communication"] = "Comunicación",
        ["Computers"] = "Informática", ["Currencies"] = "Monedas", ["Database"] = "Bases de datos",
        ["Design"] = "Diseño", ["Development"] = "Desarrollo", ["Devices"] = "Dispositivos",
        ["Document"] = "Documentos", ["E-commerce"] = "Comercio", ["Electrical"] = "Electricidad",
        ["Extensions"] = "Extensiones", ["Food"] = "Comida", ["Games"] = "Juegos", ["Gender"] = "Género",
        ["Gestures"] = "Gestos", ["Health"] = "Salud", ["Laundry"] = "Lavandería", ["Letters"] = "Letras",
        ["Logic"] = "Lógica", ["Map"] = "Mapas", ["Math"] = "Matemáticas", ["Media"] = "Multimedia",
        ["Mood"] = "Estados de ánimo", ["Nature"] = "Naturaleza", ["Numbers"] = "Números",
        ["Photography"] = "Fotografía", ["Shapes"] = "Formas", ["Sport"] = "Deporte", ["Symbols"] = "Símbolos",
        ["System"] = "Sistema", ["Text"] = "Texto", ["Vehicles"] = "Vehículos", ["Version control"] = "Control de versiones",
        ["Weather"] = "Tiempo", ["Zodiac"] = "Zodiaco",
    };

    private readonly string _downloadFolder;
    private List<IconDefinition> _icons;
    private Dictionary<string, IconDefinition> _byName;

    /// <summary>Crea la biblioteca con el subconjunto incluido y, si está descargada, la colección completa.</summary>
    /// <param name="iconsRoot">
    /// Carpeta de los iconos descargados; por defecto, <c>%APPDATA%\TYPSA\SGMM\icons</c>.
    /// </param>
    public TablerIconProvider(string? iconsRoot = null)
    {
        var root = iconsRoot ?? DefaultIconsRoot;
        _downloadFolder = Path.Combine(root, LibraryId, Version);
        _icons = LoadEmbeddedSubset();
        _byName = Index(_icons);
        IncludedCount = _icons.Count;
        TryLoadDownloaded();
    }

    /// <summary>Carpeta de los iconos descargados de todas las bibliotecas.</summary>
    public static string DefaultIconsRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TYPSA", "SGMM", "icons");

    /// <inheritdoc />
    public string Id => LibraryId;

    /// <inheritdoc />
    public string DisplayName => "Tabler Icons";

    /// <inheritdoc />
    public IReadOnlyList<IconDefinition> Icons => _icons;

    /// <summary>Número de iconos incluidos en la aplicación.</summary>
    public int IncludedCount { get; }

    /// <summary>Si la colección completa está descargada y cargada.</summary>
    public bool IsFullSetAvailable { get; private set; }

    /// <summary>Carpeta en la que se guarda la colección completa.</summary>
    public string DownloadFolder => _downloadFolder;

    /// <inheritdoc />
    public event EventHandler? IconsChanged;

    /// <inheritdoc />
    public IconDefinition? Find(string name) => _byName.GetValueOrDefault(name);

    /// <summary>
    /// Descarga la colección completa de jsDelivr, comprueba las huellas y la carga. Si algo falla no se
    /// guarda nada y siguen disponibles los iconos que ya había.
    /// </summary>
    /// <param name="http">Cliente HTTP.</param>
    /// <param name="progress">Progreso, de 0 a 1.</param>
    /// <param name="cancellationToken">Cancelación.</param>
    /// <exception cref="InvalidDataException">Si un archivo descargado no tiene la huella esperada.</exception>
    /// <exception cref="HttpRequestException">Si falla la descarga.</exception>
    public async Task DownloadFullSetAsync(HttpClient http, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(http);
        var contents = new List<(string Name, byte[] Bytes)>();
        for (var i = 0; i < DownloadFiles.Count; i++)
        {
            var (name, sha256) = DownloadFiles[i];
            var bytes = await http.GetByteArrayAsync(new Uri(CdnBase + name), cancellationToken).ConfigureAwait(false);
            VerifyHash(name, bytes, sha256);
            contents.Add((name, bytes));
            progress?.Report((i + 1) / (double)DownloadFiles.Count);
        }

        // Comprueba que se pueden leer antes de guardarlos.
        var icons = ParseFullSet(contents[0].Bytes, contents[1].Bytes);
        Directory.CreateDirectory(_downloadFolder);
        foreach (var (name, bytes) in contents)
        {
            var target = Path.Combine(_downloadFolder, name);
            var temporary = target + ".tmp";
            await File.WriteAllBytesAsync(temporary, bytes, cancellationToken).ConfigureAwait(false);
            File.Move(temporary, target, overwrite: true);
        }

        SetFullSet(icons);
    }

    /// <summary>Lee la colección completa descargada si existe y está intacta.</summary>
    /// <returns><see langword="true"/> si se ha cargado.</returns>
    public bool TryLoadDownloaded()
    {
        try
        {
            var nodes = ReadVerified("tabler-nodes-outline.json");
            var metadata = ReadVerified("icons.json");
            if (nodes is null || metadata is null)
            {
                return false;
            }

            SetFullSet(ParseFullSet(nodes, metadata));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            // Una descarga dañada no debe impedir usar los iconos incluidos.
            return false;
        }
    }

    /// <summary>Nombre en español de una categoría de Tabler.</summary>
    /// <param name="category">Categoría, en inglés.</param>
    internal static string TranslateCategory(string? category) =>
        string.IsNullOrWhiteSpace(category) ? "Otros" : CategoryNames.GetValueOrDefault(category.Trim(), category.Trim());

    /// <summary>Lee el subconjunto con el formato de <c>tabler-subset.json</c>.</summary>
    /// <param name="json">Contenido del archivo.</param>
    internal static List<IconDefinition> ParseSubset(Stream json)
    {
        using var document = JsonDocument.Parse(json);
        var result = new List<IconDefinition>();
        foreach (var icon in document.RootElement.GetProperty("icons").EnumerateArray())
        {
            var shapes = icon.GetProperty("paths").EnumerateArray().Select(ReadShape).Where(s => s is not null).Select(s => s!).ToList();
            var keywords = Strings(icon, "es").Concat(Strings(icon, "tags")).Distinct(StringComparer.Ordinal).ToList();
            result.Add(new IconDefinition
            {
                Library = LibraryId,
                Name = icon.GetProperty("name").GetString()!,
                Category = TranslateCategory(icon.TryGetProperty("category", out var c) ? c.GetString() : null),
                Keywords = keywords,
                Shapes = shapes,
            });
        }

        return result;
    }

    /// <summary>
    /// Lee la colección completa a partir de los dos archivos del paquete: <c>tabler-nodes-outline.json</c>
    /// (nombre → lista de elementos <c>["path", {"d": …}]</c>) e <c>icons.json</c> (nombre → metadatos).
    /// </summary>
    internal static List<IconDefinition> ParseFullSet(byte[] nodesJson, byte[] metadataJson)
    {
        using var nodes = JsonDocument.Parse(nodesJson);
        using var metadata = JsonDocument.Parse(metadataJson);
        var result = new List<IconDefinition>();
        foreach (var icon in nodes.RootElement.EnumerateObject())
        {
            var shapes = new List<IconShape>();
            foreach (var element in icon.Value.EnumerateArray())
            {
                if (element.ValueKind == JsonValueKind.Array && element.GetArrayLength() == 2
                    && element[0].GetString() == "path" && ReadShape(element[1]) is { } shape)
                {
                    shapes.Add(shape);
                }
            }

            if (shapes.Count == 0)
            {
                continue;
            }

            string? category = null;
            IReadOnlyList<string> tags = [];
            if (metadata.RootElement.TryGetProperty(icon.Name, out var meta))
            {
                category = meta.TryGetProperty("category", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null;
                tags = [.. Strings(meta, "tags")];
            }

            result.Add(new IconDefinition
            {
                Library = LibraryId,
                Name = icon.Name,
                Category = TranslateCategory(category),
                Keywords = tags,
                Shapes = shapes,
            });
        }

        return result;
    }

    private static void VerifyHash(string name, byte[] bytes, string expected)
    {
        var actual = Convert.ToHexString(SHA256.HashData(bytes));
        if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"El archivo «{name}» descargado no coincide con el de Tabler Icons {Version} (huella SHA-256 distinta). No se ha guardado.");
        }
    }

    private static IconShape? ReadShape(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty("d", out var d) || d.GetString() is not { Length: > 0 } data)
        {
            return null;
        }

        // En el subconjunto: "fill": true / "stroke": false. En el paquete: "fill": "currentColor" / "stroke": "none".
        var filled = element.TryGetProperty("fill", out var fill)
            && (fill.ValueKind == JsonValueKind.True || (fill.ValueKind == JsonValueKind.String && fill.GetString() is { } f && f != "none"));
        var stroked = !element.TryGetProperty("stroke", out var stroke)
            || !(stroke.ValueKind == JsonValueKind.False || (stroke.ValueKind == JsonValueKind.String && stroke.GetString() == "none"));
        return new IconShape(data, filled, stroked);
    }

    private static IEnumerable<string> Strings(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        // Los metadatos de Tabler a veces tienen números como etiquetas.
        return array.EnumerateArray().Select(t => t.ValueKind == JsonValueKind.String ? t.GetString() : t.ToString())
            .Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t!);
    }

    private static List<IconDefinition> LoadEmbeddedSubset()
    {
        using var stream = typeof(TablerIconProvider).Assembly.GetManifestResourceStream(SubsetResource)
            ?? throw new InvalidOperationException($"Falta el recurso {SubsetResource}.");
        return ParseSubset(stream);
    }

    private static Dictionary<string, IconDefinition> Index(IEnumerable<IconDefinition> icons)
    {
        var result = new Dictionary<string, IconDefinition>(StringComparer.Ordinal);
        foreach (var icon in icons)
        {
            result.TryAdd(icon.Name, icon);
        }

        return result;
    }

    private byte[]? ReadVerified(string name)
    {
        var path = Path.Combine(_downloadFolder, name);
        if (!File.Exists(path))
        {
            return null;
        }

        var bytes = File.ReadAllBytes(path);
        VerifyHash(name, bytes, DownloadFiles.First(f => f.Name == name).Sha256);
        return bytes;
    }

    /// <summary>
    /// Pone la colección completa: primero los iconos incluidos (con sus palabras clave en español) y
    /// después el resto, en orden alfabético.
    /// </summary>
    private void SetFullSet(List<IconDefinition> full)
    {
        var included = _icons.Take(IncludedCount).ToList();
        var names = included.Select(i => i.Name).ToHashSet(StringComparer.Ordinal);
        var rest = full.Where(i => !names.Contains(i.Name)).OrderBy(i => i.Name, StringComparer.Ordinal);
        _icons = [.. included, .. rest];
        _byName = Index(_icons);
        IsFullSetAvailable = true;
        IconsChanged?.Invoke(this, EventArgs.Empty);
    }
}
