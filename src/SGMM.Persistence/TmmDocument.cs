using SGMM.Core.Model;

namespace SGMM.Persistence;

/// <summary>
/// Contenido de un archivo <c>.tmm</c>: el mapa y sus adjuntos binarios (imágenes incrustadas).
/// </summary>
/// <remarks>
/// Los adjuntos se guardan en la carpeta <c>assets/</c> del paquete y se identifican por su nombre
/// relativo a ella (por ejemplo, <c>logo.png</c> o <c>fotos/obra-01.jpg</c>). El formato los
/// conserva tal cual. Las imágenes de los nodos (<see cref="NodeImage.AssetName"/>) se refieren a ellos
/// por ese nombre; la aplicación guarda además aquí el dibujo de los iconos que usa el mapa.
/// </remarks>
public sealed class TmmDocument
{
    /// <summary>Longitud máxima del nombre de un adjunto.</summary>
    public const int MaxAssetNameLength = 200;

    /// <summary>Crea un documento.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="assets">Adjuntos por nombre; se copian. Véase <see cref="IsValidAssetName"/>.</param>
    /// <exception cref="ArgumentException">Si algún nombre de adjunto no es válido o se repite (sin distinguir mayúsculas).</exception>
    public TmmDocument(MindMap map, IEnumerable<KeyValuePair<string, byte[]>>? assets = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        Map = map;

        var copy = new SortedDictionary<string, ReadOnlyMemory<byte>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, content) in assets ?? [])
        {
            ArgumentNullException.ThrowIfNull(content);
            if (!IsValidAssetName(name))
            {
                throw new ArgumentException($"El nombre de adjunto «{name}» no es válido.", nameof(assets));
            }

            if (!copy.TryAdd(name, content.ToArray()))
            {
                throw new ArgumentException($"El adjunto «{name}» está repetido.", nameof(assets));
            }
        }

        Assets = copy;
    }

    /// <summary>Mapa.</summary>
    public MindMap Map { get; }

    /// <summary>Adjuntos por nombre (sin distinguir mayúsculas), en orden alfabético.</summary>
    public IReadOnlyDictionary<string, ReadOnlyMemory<byte>> Assets { get; }

    /// <summary>
    /// Indica si un nombre de adjunto es válido: de 1 a <see cref="MaxAssetNameLength"/> caracteres,
    /// segmentos separados por <c>/</c> formados por letras ASCII, dígitos, <c>.</c>, <c>_</c> y <c>-</c>,
    /// sin segmentos vacíos ni <c>.</c> o <c>..</c>.
    /// </summary>
    /// <param name="name">Nombre relativo a la carpeta <c>assets/</c>.</param>
    public static bool IsValidAssetName(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > MaxAssetNameLength)
        {
            return false;
        }

        foreach (var segment in name.Split('/'))
        {
            if (segment.Length == 0 || segment is "." or "..")
            {
                return false;
            }

            foreach (var c in segment)
            {
                if (!char.IsAsciiLetterOrDigit(c) && c is not ('.' or '_' or '-'))
                {
                    return false;
                }
            }
        }

        return true;
    }
}
