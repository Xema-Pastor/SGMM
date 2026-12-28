using System.IO;
using System.Text.Json;
using SGMM.Persistence;

namespace SGMM.App.Services;

/// <summary>Copia de recuperación que dejó una sesión de SGMM que no se cerró bien.</summary>
/// <param name="FolderPath">Carpeta de la sesión.</param>
/// <param name="MapPath">Archivo <c>.tmm</c> con la copia.</param>
/// <param name="OriginalPath">Archivo del mapa cuando se hizo la copia; <see langword="null"/> si no se había guardado nunca.</param>
/// <param name="DisplayName">Nombre del mapa para los mensajes.</param>
/// <param name="SavedAt">Hora de la copia.</param>
public sealed record RecoverableMap(string FolderPath, string MapPath, string? OriginalPath, string DisplayName, DateTimeOffset SavedAt);

/// <summary>
/// Copias de recuperación (autoguardado) de los mapas con cambios sin guardar, en
/// <c>%LOCALAPPDATA%\TYPSA\SGMM\Recuperacion</c>.
/// </summary>
/// <remarks>
/// <para>
/// Cada ejecución de SGMM tiene su propia carpeta (<see cref="RecoverySession"/>) con un archivo de
/// bloqueo que mantiene abierto mientras dura. Si SGMM se cierra bien, borra su carpeta; si se cierra
/// de forma inesperada, Windows libera el bloqueo y la carpeta queda huérfana: al arrancar, otra
/// ejecución la encuentra con <see cref="FindRecoverable"/> y ofrece recuperar el mapa. Así varias
/// ventanas de SGMM abiertas a la vez no se confunden las copias.
/// </para>
/// <para>
/// Los errores de disco se ignoran: perder una copia de recuperación no debe impedir trabajar.
/// </para>
/// </remarks>
public sealed class RecoveryStore
{
    /// <summary>Nombre del archivo de bloqueo de una sesión.</summary>
    internal const string LockFileName = "sesion.lock";

    /// <summary>Nombre de la copia del mapa.</summary>
    internal const string MapFileName = "mapa.tmm";

    /// <summary>Nombre de los datos de la copia (archivo original, nombre y hora).</summary>
    internal const string InfoFileName = "info.json";

    /// <summary>Crea el almacén.</summary>
    /// <param name="root">Carpeta de las copias; por defecto, la de los datos locales del usuario.</param>
    public RecoveryStore(string? root = null)
    {
        Root = root ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TYPSA", "SGMM", "Recuperacion");
    }

    /// <summary>Carpeta de las copias.</summary>
    public string Root { get; }

    /// <summary>Empieza la sesión de esta ejecución (su carpeta se crea con la primera copia).</summary>
    public RecoverySession StartSession() => new(Path.Combine(Root, Guid.NewGuid().ToString("N")));

    /// <summary>
    /// Copias de las sesiones que no se cerraron bien, de la más reciente a la más antigua. Borra de
    /// paso las carpetas abandonadas que no tienen copia.
    /// </summary>
    public IReadOnlyList<RecoverableMap> FindRecoverable()
    {
        var result = new List<RecoverableMap>();
        string[] folders;
        try
        {
            folders = Directory.Exists(Root) ? Directory.GetDirectories(Root) : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return result;
        }

        foreach (var folder in folders)
        {
            if (IsInUse(folder))
            {
                continue;
            }

            var mapPath = Path.Combine(folder, MapFileName);
            if (!File.Exists(mapPath))
            {
                Discard(folder);
                continue;
            }

            var info = ReadInfo(Path.Combine(folder, InfoFileName));
            var savedAt = info?.SavedAt ?? File.GetLastWriteTimeUtc(mapPath);
            var name = string.IsNullOrWhiteSpace(info?.DisplayName) ? "Sin título" : info.DisplayName;
            result.Add(new RecoverableMap(folder, mapPath, info?.OriginalPath, name, savedAt));
        }

        return [.. result.OrderByDescending(r => r.SavedAt)];
    }

    /// <summary>Borra una copia (ya recuperada o que el usuario no quiere).</summary>
    /// <param name="map">Copia.</param>
    public static void Discard(RecoverableMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        Discard(map.FolderPath);
    }

    internal static void Discard(string folder)
    {
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Se volverá a intentar la próxima vez.
        }
    }

    /// <summary>Indica si la carpeta pertenece a una ejecución de SGMM que sigue abierta.</summary>
    private static bool IsInUse(string folder)
    {
        var lockPath = Path.Combine(folder, LockFileName);
        if (!File.Exists(lockPath))
        {
            return false;
        }

        try
        {
            using var stream = new FileStream(lockPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static RecoveryInfo? ReadInfo(string path)
    {
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<RecoveryInfo>(File.ReadAllText(path)) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Datos de una copia, en <c>info.json</c>.</summary>
    internal sealed record RecoveryInfo(string? OriginalPath, string DisplayName, DateTimeOffset SavedAt);
}

/// <summary>
/// Copia de recuperación de una ejecución de SGMM: guarda el mapa abierto en su carpeta y la borra al
/// terminar bien (<see cref="Dispose"/>).
/// </summary>
public sealed class RecoverySession : IDisposable
{
    private FileStream? _lock;
    private bool _disposed;

    internal RecoverySession(string folder)
    {
        Folder = folder;
    }

    /// <summary>Carpeta de la sesión.</summary>
    public string Folder { get; }

    /// <summary>Indica si hay una copia guardada.</summary>
    public bool HasCopy => File.Exists(Path.Combine(Folder, RecoveryStore.MapFileName));

    /// <summary>Guarda (o sustituye) la copia del mapa.</summary>
    /// <param name="document">Mapa y adjuntos.</param>
    /// <param name="originalPath">Archivo del mapa; <see langword="null"/> si no se ha guardado nunca.</param>
    /// <param name="displayName">Nombre del mapa para los mensajes.</param>
    /// <param name="timeProvider">Reloj; por defecto, el del sistema.</param>
    /// <returns><see langword="true"/> si se ha guardado.</returns>
    public bool Save(TmmDocument document, string? originalPath, string displayName, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var now = (timeProvider ?? TimeProvider.System).GetUtcNow();
        try
        {
            Directory.CreateDirectory(Folder);
            _lock ??= new FileStream(Path.Combine(Folder, RecoveryStore.LockFileName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

            // Primero la copia (guardado seguro: la anterior sigue entera si algo falla) y después sus datos.
            TmmFile.Save(document, Path.Combine(Folder, RecoveryStore.MapFileName), timeProvider ?? TimeProvider.System);
            var info = new RecoveryStore.RecoveryInfo(originalPath, displayName, now);
            File.WriteAllText(Path.Combine(Folder, RecoveryStore.InfoFileName), JsonSerializer.Serialize(info));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Borra la copia (el mapa se ha guardado o ya no tiene cambios), sin terminar la sesión.</summary>
    public void Clear()
    {
        if (_disposed)
        {
            return;
        }

        foreach (var name in new[] { RecoveryStore.MapFileName, RecoveryStore.InfoFileName })
        {
            try
            {
                File.Delete(Path.Combine(Folder, name));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // Si queda, se sustituye con la próxima copia o se borra al terminar.
            }
        }
    }

    /// <summary>Termina la sesión: suelta el bloqueo y borra la carpeta con la copia.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _lock?.Dispose();
        _lock = null;
        if (Directory.Exists(Folder))
        {
            RecoveryStore.Discard(Folder);
        }
    }
}
