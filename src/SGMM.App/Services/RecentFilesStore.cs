using System.IO;
using System.Text.Json;

namespace SGMM.App.Services;

/// <summary>
/// Lista de archivos abiertos o guardados recientemente, guardada en
/// <c>%APPDATA%\TYPSA\SGMM\recientes.json</c>.
/// </summary>
/// <remarks>
/// Si el archivo de la lista no existe o está dañado, se empieza con la lista vacía. Los errores al
/// escribirla se ignoran: perder la lista de recientes no debe impedir trabajar.
/// </remarks>
public sealed class RecentFilesStore
{
    /// <summary>Número máximo de archivos que se recuerdan.</summary>
    public const int MaxCount = 10;

    private readonly string _storePath;
    private readonly List<string> _paths;

    /// <summary>Crea el almacén.</summary>
    /// <param name="storePath">Archivo de la lista; por defecto, el de la carpeta de datos del usuario.</param>
    public RecentFilesStore(string? storePath = null)
    {
        _storePath = storePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TYPSA", "SGMM", "recientes.json");
        _paths = Load(_storePath);
    }

    /// <summary>Rutas, de la más reciente a la más antigua.</summary>
    public IReadOnlyList<string> Paths => _paths;

    /// <summary>Pone la ruta la primera de la lista.</summary>
    /// <param name="path">Ruta del archivo.</param>
    public void Add(string path)
    {
        var fullPath = Path.GetFullPath(path);
        _paths.RemoveAll(p => string.Equals(p, fullPath, StringComparison.OrdinalIgnoreCase));
        _paths.Insert(0, fullPath);
        if (_paths.Count > MaxCount)
        {
            _paths.RemoveRange(MaxCount, _paths.Count - MaxCount);
        }

        Save();
    }

    /// <summary>Quita la ruta de la lista (por ejemplo, porque el archivo ya no existe).</summary>
    /// <param name="path">Ruta del archivo.</param>
    public void Remove(string path)
    {
        if (_paths.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase)) > 0)
        {
            Save();
        }
    }

    /// <summary>Quita de la lista los archivos que ya no existen (borrados, movidos o renombrados).</summary>
    /// <returns><see langword="true"/> si se ha quitado alguno.</returns>
    public bool RemoveMissing()
    {
        if (_paths.RemoveAll(p => !File.Exists(p)) == 0)
        {
            return false;
        }

        Save();
        return true;
    }

    private static List<string> Load(string storePath)
    {
        try
        {
            if (!File.Exists(storePath))
            {
                return [];
            }

            var paths = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(storePath)) ?? [];
            return [.. paths.Where(p => !string.IsNullOrWhiteSpace(p)).Take(MaxCount)];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_storePath)!);
            File.WriteAllText(_storePath, JsonSerializer.Serialize(_paths));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // La lista de recientes no es imprescindible.
        }
    }
}
