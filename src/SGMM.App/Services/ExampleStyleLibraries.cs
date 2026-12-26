using System.IO;
using SGMM.Persistence;

namespace SGMM.App.Services;

/// <summary>
/// Estilos de ejemplo incluidos en SGMM: los archivos <c>Styles\*.tmmstyle</c> del proyecto,
/// incrustados como recursos (Corporativo TYPSA, Clásico y Alto contraste).
/// </summary>
public static class ExampleStyleLibraries
{
    private const string ResourcePrefix = "SGMM.App.Styles.";

    /// <summary>Lee los estilos de ejemplo. Un recurso que no se pueda leer se omite.</summary>
    public static IReadOnlyList<ExampleStyleLibrary> Load()
    {
        var assembly = typeof(ExampleStyleLibraries).Assembly;
        var examples = new List<ExampleStyleLibrary>();
        foreach (var resource in assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) && n.EndsWith(TmmStyleFormat.FileExtension, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(resource);
            if (stream is null)
            {
                continue;
            }

            var id = resource[ResourcePrefix.Length..^TmmStyleFormat.FileExtension.Length];
            try
            {
                examples.Add(new ExampleStyleLibrary(id, TmmStyleFile.Read(stream, id).Library));
            }
            catch (TmmFormatException)
            {
                // Las pruebas comprueban que los ejemplos se leen sin avisos; aquí no debe ocurrir.
            }
        }

        return examples;
    }
}
