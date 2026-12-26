using System.IO.Compression;

namespace SGMM.Persistence;

/// <summary>Guarda y abre archivos <c>.tmm</c> en disco.</summary>
public static class TmmFile
{
    /// <summary>
    /// Guarda el documento con un guardado seguro: escribe un archivo temporal en la misma carpeta,
    /// comprueba que el paquete se puede abrir y solo entonces sustituye el archivo de destino.
    /// </summary>
    /// <param name="document">Documento.</param>
    /// <param name="path">Ruta del archivo de destino.</param>
    /// <remarks>
    /// Si algo falla antes de la sustitución, el archivo original queda intacto y se borra el temporal.
    /// La sustitución es un cambio de nombre dentro del mismo volumen, que el sistema de archivos hace
    /// de una sola vez.
    /// </remarks>
    /// <exception cref="IOException">Si no se puede escribir o sustituir el archivo.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso para escribir en la carpeta o el archivo es de solo lectura.</exception>
    public static void Save(TmmDocument document, string path) => Save(document, path, TimeProvider.System);

    /// <summary>
    /// Guarda el documento con un guardado seguro y escribe en el archivo, como fecha de modificación,
    /// la hora actual del reloj indicado.
    /// </summary>
    /// <param name="document">Documento.</param>
    /// <param name="path">Ruta del archivo de destino.</param>
    /// <param name="timeProvider">Reloj del que se toma la fecha de modificación.</param>
    /// <remarks>
    /// El mapa en memoria no cambia: la fecha nueva solo queda en el archivo y se ve al volver a abrirlo.
    /// Así guardar no es una modificación del documento ni deja un paso en el historial de deshacer.
    /// </remarks>
    /// <exception cref="IOException">Si no se puede escribir o sustituir el archivo.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso para escribir en la carpeta o el archivo es de solo lectura.</exception>
    public static void Save(TmmDocument document, string path, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        Save(document, path, timeProvider, beforeReplace: null);
    }

    /// <summary>Abre un archivo con el lector predeterminado.</summary>
    /// <param name="path">Ruta del archivo.</param>
    /// <returns>El documento, la versión del archivo y los avisos de la lectura tolerante.</returns>
    /// <exception cref="TmmFormatException">Si el archivo no es un mapa válido.</exception>
    /// <exception cref="IOException">Si el archivo no existe o no se puede leer.</exception>
    public static TmmLoadResult Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new TmmReader().Read(stream);
    }

    /// <summary>Guardado seguro con un punto de intervención antes de sustituir el original (para pruebas).</summary>
    /// <param name="document">Documento.</param>
    /// <param name="path">Ruta del archivo de destino.</param>
    /// <param name="timeProvider">Reloj del que se toma la fecha de modificación.</param>
    /// <param name="beforeReplace">Se llama con la ruta del temporal ya escrito y comprobado, justo antes de sustituir.</param>
    internal static void Save(TmmDocument document, string path, TimeProvider timeProvider, Action<string>? beforeReplace)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath) ?? throw new ArgumentException("La ruta no tiene carpeta.", nameof(path));
        var tempPath = Path.Combine(directory, $"~{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            {
                TmmWriter.Write(document, stream, timeProvider.GetUtcNow());
                stream.Flush(flushToDisk: true);
                stream.Position = 0;
                Verify(stream);
            }

            beforeReplace?.Invoke(tempPath);
            File.Move(tempPath, fullPath, overwrite: true);
        }
        catch
        {
            TryDelete(tempPath);
            throw;
        }
    }

    /// <summary>Comprueba que el paquete recién escrito se puede abrir y tiene las partes obligatorias.</summary>
    private static void Verify(Stream stream)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        foreach (var entry in new[] { TmmFormat.ManifestEntry, TmmFormat.MapEntry, TmmFormat.StylesEntry })
        {
            if (zip.GetEntry(entry) is null)
            {
                throw new IOException($"El archivo temporal no contiene la parte {entry}; no se sustituye el original.");
            }
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // No se puede hacer más: el temporal queda en la carpeta, pero el original está intacto.
        }
    }
}
