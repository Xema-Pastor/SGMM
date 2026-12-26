using System.Globalization;
using System.Text;
using SGMM.Core.Model;

namespace SGMM.App.Icons;

/// <summary>Trazado de un icono, con la sintaxis del atributo <c>d</c> de SVG.</summary>
/// <param name="PathData">Datos del trazado.</param>
/// <param name="Filled">Si se rellena con el color del icono.</param>
/// <param name="Stroked">Si se traza con el color del icono.</param>
public sealed record IconShape(string PathData, bool Filled = false, bool Stroked = true);

/// <summary>
/// Dibujo de un icono de una biblioteca: trazados SVG en una caja cuadrada. Son solo datos; la vista los
/// convierte en geometría de WPF al dibujarlos.
/// </summary>
public sealed record IconDefinition
{
    /// <summary>Identificador de la biblioteca (la parte de la clave anterior a <c>:</c>).</summary>
    public required string Library { get; init; }

    /// <summary>Nombre del icono en su biblioteca.</summary>
    public required string Name { get; init; }

    /// <summary>Categoría, para mostrarla en el panel de iconos; vacía si no tiene.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Palabras clave para el buscador (en cualquier idioma).</summary>
    public IReadOnlyList<string> Keywords { get; init; } = [];

    /// <summary>Trazados, en orden de dibujo.</summary>
    public required IReadOnlyList<IconShape> Shapes { get; init; }

    /// <summary>Lado de la caja de coordenadas de los trazados.</summary>
    public double ViewBoxSize { get; init; } = 24;

    /// <summary>Grosor del trazo, en unidades de la caja de coordenadas.</summary>
    public double StrokeWidth { get; init; } = 2;

    /// <summary>Clave del icono en el modelo (<see cref="IconRef.Key"/>).</summary>
    public string Key => IconRef.MakeKey(Library, Name);

    /// <summary>Nombre legible: el nombre con espacios en lugar de guiones.</summary>
    public string DisplayName => Name.Replace('-', ' ');

    /// <summary>Texto en el que busca el buscador: nombre, categoría y palabras clave, normalizado.</summary>
    internal string SearchText => field ??= Normalize(string.Join(' ', [Name, DisplayName, Category, .. Keywords]));

    /// <summary>
    /// Normaliza un texto para buscar: minúsculas, sin tildes ni diéresis y con espacios simples.
    /// </summary>
    /// <param name="text">Texto.</param>
    public static string Normalize(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var space = false;
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(c) || c == '-' || c == '_')
            {
                if (!space && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                space = true;
                continue;
            }

            builder.Append(c);
            space = false;
        }

        return builder.ToString().TrimEnd().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Indica si el icono coincide con todas las palabras de una búsqueda ya normalizada.</summary>
    /// <param name="normalizedWords">Palabras de la búsqueda, normalizadas con <see cref="Normalize"/>.</param>
    public bool Matches(IReadOnlyList<string> normalizedWords)
    {
        ArgumentNullException.ThrowIfNull(normalizedWords);
        var text = SearchText;
        return normalizedWords.All(w => text.Contains(w, StringComparison.Ordinal));
    }
}
