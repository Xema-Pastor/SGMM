using System.IO;
using System.Text.Json;

namespace SGMM.App.Services;

/// <summary>Preferencias del usuario que no dependen del mapa.</summary>
public sealed record AppPreferences
{
    /// <summary>Límite por defecto del tamaño de una imagen insertada, en megabytes.</summary>
    public const double DefaultMaxImageSizeMb = 5;

    /// <summary>Límite mínimo que se puede elegir, en megabytes.</summary>
    public const double MinMaxImageSizeMb = 0.1;

    /// <summary>Límite máximo que se puede elegir, en megabytes.</summary>
    public const double MaxMaxImageSizeMb = 100;

    /// <summary>Lado mayor por defecto con el que se inserta una imagen, en unidades del lienzo.</summary>
    public const double DefaultImageInsertSide = 240;

    /// <summary>Minutos por defecto entre copias de recuperación.</summary>
    public const int DefaultAutoSaveMinutes = 5;

    /// <summary>Máximo de minutos entre copias de recuperación que se puede elegir.</summary>
    public const int MaxAutoSaveMinutes = 120;

    /// <summary>Tamaño máximo de una imagen que se inserta, en megabytes.</summary>
    public double MaxImageSizeMb { get; init; } = DefaultMaxImageSizeMb;

    /// <summary>Lado mayor con el que se inserta una imagen (las más pequeñas se insertan a su tamaño).</summary>
    public double ImageInsertSide { get; init; } = DefaultImageInsertSide;

    /// <summary>
    /// Opción experimental: registra al arrancar la biblioteca de prueba de diagrama de flujo
    /// (<see cref="Shapes.ExperimentalShapes"/>). El cambio vale al reiniciar la aplicación.
    /// </summary>
    public bool ExperimentalFlowchartShapes { get; init; }

    /// <summary>
    /// Minutos entre copias de recuperación de un mapa con cambios sin guardar (<see cref="RecoveryStore"/>);
    /// 0 desactiva la recuperación automática.
    /// </summary>
    public int AutoSaveMinutes { get; init; } = DefaultAutoSaveMinutes;

    /// <summary>Límite en bytes, con los valores acotados.</summary>
    public long MaxImageBytes => (long)(Normalized().MaxImageSizeMb * 1024 * 1024);

    /// <summary>Copia con los valores dentro de sus límites.</summary>
    public AppPreferences Normalized() => this with
    {
        MaxImageSizeMb = double.IsFinite(MaxImageSizeMb) ? Math.Clamp(MaxImageSizeMb, MinMaxImageSizeMb, MaxMaxImageSizeMb) : DefaultMaxImageSizeMb,
        ImageInsertSide = double.IsFinite(ImageInsertSide) ? Math.Clamp(ImageInsertSide, 16, 2000) : DefaultImageInsertSide,
        AutoSaveMinutes = Math.Clamp(AutoSaveMinutes, 0, MaxAutoSaveMinutes),
    };
}

/// <summary>
/// Guarda las preferencias en <c>%APPDATA%\TYPSA\SGMM\preferencias.json</c>. Si el archivo no existe o
/// está dañado, se usan los valores por defecto; los errores al escribirlo se ignoran.
/// </summary>
public sealed class AppPreferencesStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string? _path;

    /// <summary>Crea el almacén.</summary>
    /// <param name="path">Archivo; por defecto, el de la carpeta de datos del usuario.</param>
    public AppPreferencesStore(string? path = null)
        : this(path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TYPSA", "SGMM", "preferencias.json"), persist: true)
    {
    }

    private AppPreferencesStore(string? path, bool persist)
    {
        _path = persist ? path : null;
        Current = _path is null ? new AppPreferences() : Load(_path);
    }

    /// <summary>Preferencias actuales.</summary>
    public AppPreferences Current { get; private set; }

    /// <summary>Almacén que no lee ni escribe ningún archivo (para las pruebas).</summary>
    /// <param name="initial">Preferencias iniciales.</param>
    public static AppPreferencesStore InMemory(AppPreferences? initial = null) =>
        new(null, persist: false) { Current = (initial ?? new AppPreferences()).Normalized() };

    /// <summary>Cambia las preferencias y las guarda.</summary>
    /// <param name="preferences">Preferencias nuevas.</param>
    public void Save(AppPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(preferences);
        Current = preferences.Normalized();
        if (_path is null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(Current, JsonOptions));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Perder las preferencias no debe impedir trabajar.
        }
    }

    private static AppPreferences Load(string path)
    {
        try
        {
            return File.Exists(path)
                ? (JsonSerializer.Deserialize<AppPreferences>(File.ReadAllText(path)) ?? new AppPreferences()).Normalized()
                : new AppPreferences();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppPreferences();
        }
    }
}
