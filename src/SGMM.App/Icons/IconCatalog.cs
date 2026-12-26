using SGMM.Core.Model;

namespace SGMM.App.Icons;

/// <summary>
/// Catálogo de iconos de la aplicación: reúne las bibliotecas (<see cref="IIconProvider"/>), resuelve las
/// claves del modelo y busca por texto y categoría para el panel de iconos.
/// </summary>
public sealed class IconCatalog
{
    private readonly List<IIconProvider> _providers = [];

    /// <summary>Crea un catálogo con las bibliotecas indicadas.</summary>
    /// <param name="providers">Bibliotecas, en el orden en que se muestran.</param>
    /// <exception cref="ArgumentException">Si dos bibliotecas tienen el mismo identificador.</exception>
    public IconCatalog(IEnumerable<IIconProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        foreach (var provider in providers)
        {
            if (_providers.Exists(p => string.Equals(p.Id, provider.Id, StringComparison.Ordinal)))
            {
                throw new ArgumentException($"La biblioteca de iconos «{provider.Id}» está repetida.", nameof(providers));
            }

            _providers.Add(provider);
            provider.IconsChanged += (_, _) =>
            {
                Version++;
                IconsChanged?.Invoke(this, EventArgs.Empty);
            };
        }
    }

    /// <summary>Catálogo vacío, sin bibliotecas.</summary>
    public static IconCatalog Empty { get; } = new([]);

    /// <summary>Bibliotecas registradas.</summary>
    public IReadOnlyList<IIconProvider> Providers => _providers;

    /// <summary>Número que aumenta cada vez que cambian los iconos de alguna biblioteca.</summary>
    public int Version { get; private set; }

    /// <summary>Se lanza cuando cambian los iconos de alguna biblioteca.</summary>
    public event EventHandler? IconsChanged;

    /// <summary>Todos los iconos de todas las bibliotecas.</summary>
    public IEnumerable<IconDefinition> All => _providers.SelectMany(p => p.Icons);

    /// <summary>Categorías de todos los iconos, sin repetir y en orden alfabético.</summary>
    public IReadOnlyList<string> Categories =>
        [.. All.Select(i => i.Category).Where(c => c.Length > 0).Distinct(StringComparer.CurrentCulture).Order(StringComparer.CurrentCulture)];

    /// <summary>Busca un icono por su clave (<c>biblioteca:nombre</c>).</summary>
    /// <param name="key">Clave del icono.</param>
    /// <returns>El icono, o <see langword="null"/> si ninguna biblioteca lo tiene.</returns>
    public IconDefinition? Find(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }

        var reference = new IconRef(key);
        var provider = _providers.Find(p => string.Equals(p.Id, reference.Library, StringComparison.Ordinal));
        return provider?.Find(reference.Name);
    }

    /// <summary>
    /// Busca iconos que contengan todas las palabras del texto (en el nombre, la categoría o las palabras
    /// clave, sin distinguir mayúsculas ni tildes), opcionalmente solo de una categoría.
    /// </summary>
    /// <param name="text">Texto de búsqueda; vacío para todos.</param>
    /// <param name="category">Categoría; <see langword="null"/> o vacía para todas.</param>
    public IEnumerable<IconDefinition> Search(string? text, string? category)
    {
        var words = IconDefinition.Normalize(text ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var icons = All;
        if (!string.IsNullOrEmpty(category))
        {
            icons = icons.Where(i => string.Equals(i.Category, category, StringComparison.CurrentCulture));
        }

        return words.Length == 0 ? icons : icons.Where(i => i.Matches(words));
    }
}
