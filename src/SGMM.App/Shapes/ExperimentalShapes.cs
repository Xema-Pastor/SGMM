using System.IO;
using SGMM.App.Services;

namespace SGMM.App.Shapes;

/// <summary>
/// Bibliotecas de formas incluidas en la aplicación que aún son experimentales. Solo se registran si el
/// usuario activa la opción correspondiente (Herramientas &gt; Opciones), y el cambio vale al reiniciar.
/// </summary>
/// <remarks>
/// Un mapa que usa estas formas se abre igual sin la opción: los nodos se dibujan como rectángulos y
/// conservan el identificador de su forma al guardar.
/// </remarks>
public static class ExperimentalShapes
{
    /// <summary>Recurso con la biblioteca de prueba de diagrama de flujo.</summary>
    public const string FlowchartResource = "SGMM.App.Shapes.Libraries.diagrama-de-flujo" + ShapeLibrary.FileExtension;

    /// <summary>Lee la biblioteca de diagrama de flujo incluida en la aplicación.</summary>
    /// <exception cref="ShapeLibraryException">Si el recurso falta o no se puede leer.</exception>
    public static ShapeLibrary LoadFlowchart()
    {
        using var stream = typeof(ExperimentalShapes).Assembly.GetManifestResourceStream(FlowchartResource)
            ?? throw new ShapeLibraryException($"Falta el recurso {FlowchartResource}.");
        return ShapeLibrary.Load(stream, Path.GetFileName(FlowchartResource));
    }

    /// <summary>Registra las bibliotecas experimentales que las preferencias activan.</summary>
    /// <param name="registry">Registro de formas.</param>
    /// <param name="preferences">Preferencias del usuario.</param>
    /// <returns>Avisos (formas omitidas o biblioteca que no se ha podido leer); vacía si todo ha ido bien.</returns>
    public static IReadOnlyList<string> Register(ShapeRegistry registry, AppPreferences preferences)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(preferences);
        if (!preferences.ExperimentalFlowchartShapes)
        {
            return [];
        }

        try
        {
            var library = LoadFlowchart();
            return [.. library.Warnings, .. registry.RegisterLibrary(library)];
        }
        catch (ShapeLibraryException e)
        {
            return [e.Message];
        }
    }
}
