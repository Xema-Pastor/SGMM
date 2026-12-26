using SGMM.App.Icons;
using SGMM.Core.Geometry;

namespace SGMM.App.Services;

/// <summary>Servicios de imágenes e iconos que usa el documento.</summary>
/// <param name="Icons">Catálogo de iconos.</param>
/// <param name="Images">Lector del tamaño de las imágenes.</param>
/// <param name="Preferences">Preferencias (límite de tamaño de las imágenes).</param>
public sealed record MediaServices(IconCatalog Icons, IImageInspector Images, AppPreferencesStore Preferences)
{
    /// <summary>Descarga de más iconos; <see langword="null"/> si no se ofrece.</summary>
    public IIconDownloadService? Downloads { get; init; }

    /// <summary>Sin iconos y sin poder leer imágenes (para las pruebas que no los usan).</summary>
    public static MediaServices None { get; } = new(IconCatalog.Empty, new NoImages(), AppPreferencesStore.InMemory());

    private sealed class NoImages : IImageInspector
    {
        public Size2D GetNaturalSize(byte[] content, string extension) =>
            throw new FormatException("No hay ningún lector de imágenes.");
    }
}
