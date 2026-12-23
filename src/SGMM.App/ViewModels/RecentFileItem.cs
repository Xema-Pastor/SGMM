namespace SGMM.App.ViewModels;

/// <summary>Elemento del menú de archivos recientes.</summary>
/// <param name="Path">Ruta completa del archivo.</param>
/// <param name="Number">Posición en la lista, empezando en 1.</param>
public sealed record RecentFileItem(string Path, int Number)
{
    /// <summary>Texto del menú: número de acceso rápido y nombre del archivo.</summary>
    public string Header => Number < 10
        ? $"_{Number} {EscapeAccessKeys(System.IO.Path.GetFileName(Path))}"
        : EscapeAccessKeys(System.IO.Path.GetFileName(Path));

    // En WPF el guion bajo marca la tecla de acceso: hay que duplicarlo para mostrarlo.
    private static string EscapeAccessKeys(string text) => text.Replace("_", "__", StringComparison.Ordinal);
}
