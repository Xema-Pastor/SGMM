using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using SGMM.Core.Model;
using SGMM.Persistence.Xml;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence;

/// <summary>
/// Lee paquetes <c>.tmm</c>. La lectura es tolerante: lo que no se reconoce o no es coherente se
/// ignora o se corrige, y se informa en <see cref="TmmLoadResult.Warnings"/>.
/// </summary>
/// <remarks>
/// Solo se rechaza el archivo (<see cref="TmmFormatException"/>) si no es un paquete ZIP legible, si
/// falta <c>manifest.xml</c> o <c>map.xml</c>, si una parte XML está mal formada, si no hay nodo central
/// o si la versión del formato no se puede leer ni convertir.
/// </remarks>
public sealed class TmmReader
{
    private static readonly string[] ManifestAttributes = ["schemaVersion"];
    private static readonly string[] ManifestChildren = ["format", "application"];
    private static readonly string[] FormatAttributes = ["version"];
    private static readonly string[] ApplicationAttributes = ["name", "version"];

    private static readonly XmlReaderSettings XmlSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        CloseInput = false,
    };

    private readonly IReadOnlyList<IFormatMigrator> _migrators;

    /// <summary>Crea un lector con los migradores de <see cref="DefaultMigrators"/>.</summary>
    public TmmReader()
        : this(DefaultMigrators)
    {
    }

    /// <summary>Crea un lector con los migradores indicados.</summary>
    /// <param name="migrators">Migradores entre versiones del formato.</param>
    /// <exception cref="ArgumentException">Si algún migrador no avanza de versión o hay dos con la misma versión de origen.</exception>
    public TmmReader(IEnumerable<IFormatMigrator> migrators)
    {
        ArgumentNullException.ThrowIfNull(migrators);
        _migrators = [.. migrators];
        foreach (var migrator in _migrators)
        {
            if (migrator.TargetVersion <= migrator.SourceVersion)
            {
                throw new ArgumentException($"El migrador {migrator.GetType().Name} no avanza de versión ({migrator.SourceVersion} → {migrator.TargetVersion}).", nameof(migrators));
            }
        }

        if (_migrators.GroupBy(m => m.SourceVersion).FirstOrDefault(g => g.Count() > 1) is { } duplicated)
        {
            throw new ArgumentException($"Hay varios migradores desde la versión {duplicated.Key}.", nameof(migrators));
        }
    }

    /// <summary>Migradores que usa el lector predeterminado: de la versión 1.0 a la 1.1, de la 1.1 a la 1.2, de la 1.2 a la 1.3, de la 1.3 a la 1.4, de la 1.4 a la 1.5 y de la 1.5 a la 1.6.</summary>
    public static IReadOnlyList<IFormatMigrator> DefaultMigrators { get; } = [new Migrations.Migrator10To11(), new Migrations.Migrator11To12(), new Migrations.Migrator12To13(), new Migrations.Migrator13To14(), new Migrations.Migrator14To15(), new Migrations.Migrator15To16()];

    /// <summary>Lee un paquete.</summary>
    /// <param name="stream">Flujo con el paquete; queda abierto.</param>
    /// <returns>El documento, la versión del archivo y los avisos.</returns>
    /// <exception cref="TmmFormatException">Si el archivo no se puede abrir.</exception>
    public TmmLoadResult Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var warnings = new List<TmmWarning>();

        ZipArchive zip;
        try
        {
            zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        }
        catch (InvalidDataException e)
        {
            throw new TmmFormatException(TmmErrorKind.Corrupt, "El archivo no es un mapa .tmm válido: no es un paquete ZIP o está dañado.", e);
        }

        using (zip)
        {
            var manifest = LoadPart(zip, TmmFormat.ManifestEntry) ?? throw MissingPart(TmmFormat.ManifestEntry);
            var fileVersion = ReadFormatVersion(manifest, new PartReader(TmmFormat.ManifestEntry, warnings));
            var map = LoadPart(zip, TmmFormat.MapEntry) ?? throw MissingPart(TmmFormat.MapEntry);
            var styles = LoadPart(zip, TmmFormat.StylesEntry);

            var parts = new TmmParts(manifest, map, styles);
            Migrate(parts, fileVersion, warnings);

            var document = BuildDocument(parts, zip, warnings);
            return new TmmLoadResult(document, fileVersion, warnings);
        }
    }

    private static TmmFormatException MissingPart(string entry) =>
        new(TmmErrorKind.MissingPart, $"El archivo no es un mapa .tmm válido: falta la parte {entry}.");

    private static XDocument? LoadPart(ZipArchive zip, string entryName)
    {
        var entry = zip.GetEntry(entryName);
        if (entry is null)
        {
            return null;
        }

        try
        {
            using var entryStream = entry.Open();
            using var reader = XmlReader.Create(entryStream, XmlSettings);
            return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        }
        catch (Exception e) when (e is XmlException or InvalidDataException or IOException)
        {
            throw new TmmFormatException(TmmErrorKind.Corrupt, $"El archivo está dañado: no se puede leer la parte {entryName} ({e.Message}).", e);
        }
    }

    private static FormatVersion ReadFormatVersion(XDocument manifest, PartReader r)
    {
        var root = RequireRoot(manifest, "manifest", TmmFormat.ManifestEntry);
        r.CheckKnown(root, "el manifiesto", ManifestAttributes, ManifestChildren);
        if (root.Element(N("application")) is { } application)
        {
            r.CheckKnown(application, "la aplicación del manifiesto", ApplicationAttributes, []);
        }

        var format = root.Element(N("format"));
        if (format is not null)
        {
            r.CheckKnown(format, "la versión del formato", FormatAttributes, []);
        }

        var text = format is null ? null : PartReader.Optional(format, "version");
        if (!FormatVersion.TryParse(text, out var version))
        {
            throw new TmmFormatException(
                TmmErrorKind.UnsupportedVersion,
                text is null
                    ? "El archivo no indica la versión del formato .tmm."
                    : $"No se reconoce la versión «{text}» del formato .tmm.");
        }

        var current = TmmFormat.CurrentVersion;
        if (version.Major > current.Major)
        {
            throw new TmmFormatException(
                TmmErrorKind.UnsupportedVersion,
                $"El archivo usa la versión {version} del formato .tmm, posterior a la que admite esta aplicación ({current}). Actualice SGMM para abrirlo.");
        }

        if (version > current)
        {
            r.Warn($"El archivo usa la versión {version} del formato, posterior a la {current}: se ignorarán los datos que esta versión de SGMM no reconoce.");
        }

        return version;
    }

    private void Migrate(TmmParts parts, FormatVersion fileVersion, List<TmmWarning> warnings)
    {
        var version = fileVersion;
        while (version < TmmFormat.CurrentVersion)
        {
            var migrator = _migrators.FirstOrDefault(m => m.SourceVersion == version)
                ?? throw new TmmFormatException(
                    TmmErrorKind.UnsupportedVersion,
                    $"No se puede abrir un archivo con la versión {version} del formato .tmm: no hay ninguna conversión desde esa versión.");
            migrator.Migrate(parts, warnings);
            version = migrator.TargetVersion;
        }
    }

    private static TmmDocument BuildDocument(TmmParts parts, ZipArchive zip, List<TmmWarning> warnings)
    {
        var mapReader = new PartReader(TmmFormat.MapEntry, warnings);
        var mapRoot = RequireRoot(parts.Map, "map", TmmFormat.MapEntry);
        CheckSchemaVersion(mapRoot, mapReader);
        var snapshot = MapXml.Read(mapRoot, mapReader);

        var stylesReader = new PartReader(TmmFormat.StylesEntry, warnings);
        if (parts.Styles is null)
        {
            stylesReader.Warn("Falta la paleta de estilos; se usan los estilos predeterminados.");
        }
        else
        {
            var stylesRoot = RequireRoot(parts.Styles, "styles", TmmFormat.StylesEntry);
            CheckSchemaVersion(stylesRoot, stylesReader);
            var styles = StylesXml.Read(stylesRoot, stylesReader);
            snapshot = snapshot with
            {
                Settings = styles.Settings,
                NodeTypes = styles.NodeTypes,
                ConnectorTypes = styles.ConnectorTypes,
                GroupTypes = styles.GroupTypes,
            };
        }

        var repairs = new List<string>();
        var map = MindMap.Restore(snapshot, repairs);
        warnings.AddRange(repairs.Select(m => new TmmWarning(TmmFormat.MapEntry, m)));

        var assets = ReadAssets(zip, warnings);
        WarnMissingImages(map, assets, warnings);
        return new TmmDocument(map, assets);
    }

    /// <summary>
    /// Avisa de las imágenes cuyo adjunto no está en el paquete. La referencia se conserva: la aplicación
    /// dibuja un marcador en su lugar.
    /// </summary>
    private static void WarnMissingImages(MindMap map, List<KeyValuePair<string, byte[]>> assets, List<TmmWarning> warnings)
    {
        var names = assets.Select(a => a.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var node in map.Nodes)
        {
            if (node.Image is { } image && !names.Contains(image.AssetName))
            {
                warnings.Add(new TmmWarning(
                    TmmFormat.AssetsFolder + image.AssetName,
                    $"Falta la imagen del nodo {node.Id} en el archivo; se muestra un marcador en su lugar."));
            }
        }
    }

    private static List<KeyValuePair<string, byte[]>> ReadAssets(ZipArchive zip, List<TmmWarning> warnings)
    {
        var assets = new List<KeyValuePair<string, byte[]>>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in zip.Entries)
        {
            var fullName = entry.FullName;
            if (fullName is TmmFormat.ManifestEntry or TmmFormat.MapEntry or TmmFormat.StylesEntry || fullName.EndsWith('/'))
            {
                continue;
            }

            if (!fullName.StartsWith(TmmFormat.AssetsFolder, StringComparison.Ordinal))
            {
                warnings.Add(new TmmWarning(fullName, "Se ignora una entrada desconocida del paquete."));
                continue;
            }

            var name = fullName[TmmFormat.AssetsFolder.Length..];
            if (!TmmDocument.IsValidAssetName(name))
            {
                warnings.Add(new TmmWarning(fullName, "Se ignora el adjunto: su nombre no es válido."));
                continue;
            }

            if (!names.Add(name))
            {
                warnings.Add(new TmmWarning(fullName, "Se ignora el adjunto: está repetido."));
                continue;
            }

            try
            {
                using var entryStream = entry.Open();
                using var buffer = new MemoryStream();
                entryStream.CopyTo(buffer);
                assets.Add(new(name, buffer.ToArray()));
            }
            catch (Exception e) when (e is InvalidDataException or IOException)
            {
                warnings.Add(new TmmWarning(fullName, $"Se descarta el adjunto: está dañado ({e.Message})."));
            }
        }

        return assets;
    }

    private static XElement RequireRoot(XDocument document, string localName, string entryName)
    {
        var root = document.Root;
        return root is not null && root.Name == N(localName)
            ? root
            : throw new TmmFormatException(
                TmmErrorKind.Corrupt,
                $"El archivo no es un mapa .tmm válido: {entryName} no tiene el elemento <{localName}> del espacio de nombres {TmmFormat.XmlNamespace}.");
    }

    private static void CheckSchemaVersion(XElement root, PartReader r)
    {
        var text = PartReader.Optional(root, "schemaVersion");
        if (!FormatVersion.TryParse(text, out var version))
        {
            r.Warn(text is null ? "Falta el atributo schemaVersion." : $"No se reconoce la versión de esquema «{text}».");
            return;
        }

        if (version.Major > TmmFormat.CurrentVersion.Major)
        {
            throw new TmmFormatException(
                TmmErrorKind.UnsupportedVersion,
                $"La parte {r.Part} usa la versión {version} del esquema, posterior a la que admite esta aplicación ({TmmFormat.CurrentVersion}).");
        }
    }
}
