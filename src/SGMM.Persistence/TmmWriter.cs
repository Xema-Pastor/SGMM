using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using SGMM.Persistence.Xml;
using static SGMM.Persistence.Xml.XmlValues;

namespace SGMM.Persistence;

/// <summary>Escribe un <see cref="TmmDocument"/> como paquete <c>.tmm</c> en un flujo.</summary>
/// <remarks>Para guardar en disco use <see cref="TmmFile.Save(TmmDocument, string)"/>, que protege el archivo existente.</remarks>
public static class TmmWriter
{
    /// <summary>Extensiones de adjuntos que ya están comprimidos y se guardan sin volver a comprimir.</summary>
    private static readonly HashSet<string> PrecompressedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".zip",
    };

    private static readonly XmlWriterSettings XmlSettings = new()
    {
        Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        Indent = true,
        IndentChars = "  ",
        NewLineChars = "\n",

        // Conserva los retornos de carro de los textos (\r\n) y los saltos de línea de los atributos,
        // que un lector XML normalizaría si se escribieran tal cual.
        NewLineHandling = NewLineHandling.Entitize,
        CloseOutput = false,
    };

    /// <summary>Escribe el documento tal cual, con la fecha de modificación que tenga el mapa.</summary>
    /// <param name="document">Documento.</param>
    /// <param name="stream">Flujo de destino; queda abierto.</param>
    public static void Write(TmmDocument document, Stream stream) => Write(document, stream, modifiedAt: null);

    /// <summary>Escribe el documento, sustituyendo opcionalmente la fecha de modificación del mapa en el archivo.</summary>
    /// <param name="document">Documento.</param>
    /// <param name="stream">Flujo de destino; queda abierto.</param>
    /// <param name="modifiedAt">Fecha de modificación que se escribe; nula para conservar la del mapa. El mapa no cambia.</param>
    internal static void Write(TmmDocument document, Stream stream, DateTimeOffset? modifiedAt)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(stream);

        var snapshot = document.Map.ToSnapshot();
        if (modifiedAt is { } fecha)
        {
            snapshot = snapshot with { Metadata = snapshot.Metadata with { ModifiedAt = fecha } };
        }

        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8);
        WriteXml(zip, TmmFormat.ManifestEntry, WriteManifest());
        WriteXml(zip, TmmFormat.MapEntry, MapXml.Write(snapshot));
        WriteXml(zip, TmmFormat.StylesEntry, StylesXml.Write(snapshot));
        foreach (var (name, content) in document.Assets)
        {
            var level = PrecompressedExtensions.Contains(Path.GetExtension(name)) ? CompressionLevel.NoCompression : CompressionLevel.Optimal;
            var entry = zip.CreateEntry(TmmFormat.AssetsFolder + name, level);
            using var entryStream = entry.Open();
            entryStream.Write(content.Span);
        }
    }

    private static XDocument WriteManifest() => new(
        new XDeclaration("1.0", "utf-8", null),
        new XElement(
            N("manifest"),
            new XAttribute("schemaVersion", TmmFormat.CurrentVersion.ToString()),
            new XElement(N("format"), new XAttribute("version", TmmFormat.CurrentVersion.ToString())),
            new XElement(
                N("application"),
                new XAttribute("name", TmmFormat.ApplicationName),
                new XAttribute("version", TmmFormat.ApplicationVersion))));

    private static void WriteXml(ZipArchive zip, string entryName, XDocument document)
    {
        var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
        using var entryStream = entry.Open();
        using var writer = XmlWriter.Create(entryStream, XmlSettings);
        document.Save(writer);
    }
}
