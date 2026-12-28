using SGMM.Core.Styles;

namespace SGMM.App.Shapes;

/// <summary>
/// Registro de las formas que se pueden dibujar, por identificador. Una forma que no está registrada
/// (por ejemplo, de una biblioteca que no está instalada) se dibuja como un rectángulo, pero el nodo
/// conserva su identificador y se guarda igual.
/// </summary>
public sealed class ShapeRegistry
{
    private readonly Dictionary<string, IShapeRenderer> _byId = new(StringComparer.Ordinal);
    private readonly List<IShapeRenderer> _all = [];

    /// <summary>Crea un registro vacío.</summary>
    public ShapeRegistry()
    {
        Fallback = new BuiltInShapes.RectangleShape();
    }

    /// <summary>Registro de la aplicación, con las formas integradas.</summary>
    public static ShapeRegistry Default { get; } = CreateWithBuiltIns();

    /// <summary>Formas registradas, en el orden en que se registraron.</summary>
    public IReadOnlyList<IShapeRenderer> All => _all;

    /// <summary>Forma con la que se dibujan los identificadores que no están registrados.</summary>
    public IShapeRenderer Fallback { get; }

    /// <summary>Crea un registro con las formas integradas (<see cref="BuiltInShapes.All"/>).</summary>
    public static ShapeRegistry CreateWithBuiltIns()
    {
        var registry = new ShapeRegistry();
        foreach (var shape in BuiltInShapes.All)
        {
            registry.Register(shape);
        }

        return registry;
    }

    /// <summary>Añade una forma.</summary>
    /// <param name="shape">Forma; su identificador debe ser válido (<see cref="ShapeIds.IsValid(string?)"/>) y no estar registrado.</param>
    /// <exception cref="ArgumentException">Si el identificador no es válido o ya está registrado.</exception>
    public void Register(IShapeRenderer shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (!ShapeIds.IsValid(shape.Id))
        {
            throw new ArgumentException($"«{shape.Id}» no es un identificador de forma válido.", nameof(shape));
        }

        if (!_byId.TryAdd(shape.Id, shape))
        {
            throw new ArgumentException($"Ya hay una forma registrada con el identificador «{shape.Id}».", nameof(shape));
        }

        _all.Add(shape);
    }

    /// <summary>
    /// Añade las formas de una biblioteca. Las que tienen el identificador de una forma ya registrada (por
    /// ejemplo, una integrada) se omiten: una biblioteca no puede cambiar las formas que ya existen.
    /// </summary>
    /// <param name="library">Biblioteca.</param>
    /// <returns>Las formas omitidas y por qué; vacía si se han añadido todas.</returns>
    public IReadOnlyList<string> RegisterLibrary(ShapeLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        var skipped = new List<string>();
        foreach (var shape in library.Shapes)
        {
            if (Contains(shape.Id))
            {
                skipped.Add($"Se omite la forma «{shape.Id}» de la biblioteca «{library.Name}»: ya hay una forma con ese identificador.");
                continue;
            }

            Register(shape);
        }

        return skipped;
    }

    /// <summary>Indica si hay una forma registrada con el identificador.</summary>
    /// <param name="id">Identificador.</param>
    public bool Contains(string id) => _byId.ContainsKey(id);

    /// <summary>Forma con el identificador indicado o, si no está registrada, <see cref="Fallback"/>.</summary>
    /// <param name="id">Identificador.</param>
    public IShapeRenderer Get(string? id) => id is not null && _byId.TryGetValue(id, out var shape) ? shape : Fallback;
}
