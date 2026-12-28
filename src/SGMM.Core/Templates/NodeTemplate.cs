using System.Text;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Core.Templates;

/// <summary>
/// Plantilla de nodo, al estilo de los patrones de Visio: una estructura de nodos con estilo propio que
/// se replica en el mapa cada vez que se inserta, y unos atributos cuyos valores se piden al insertarla.
/// </summary>
/// <remarks>
/// <para>
/// Las plantillas se guardan con el mapa (<see cref="MindMap.NodeTemplates"/>) y se insertan con
/// <see cref="Commands.InsertNodeTemplateCommand"/>. Insertar una plantilla crea nodos corrientes: el mapa
/// no recuerda de qué plantilla salieron, y cambiar la plantilla no cambia los nodos ya insertados.
/// </para>
/// <para>
/// El texto de cada nodo de la estructura puede llevar marcadores <c>{clave}</c>, que se sustituyen por el
/// valor del atributo con esa clave (o por su valor predeterminado). <c>{{</c> y <c>}}</c> escriben una llave.
/// </para>
/// <para>Esta versión no tiene interfaz para crear ni insertar plantillas: es un punto de extensión.</para>
/// </remarks>
public sealed record NodeTemplate
{
    /// <summary>Número máximo de nodos de la estructura de una plantilla.</summary>
    public const int MaxNodes = 500;

    /// <summary>Número máximo de atributos de una plantilla.</summary>
    public const int MaxAttributes = 50;

    /// <summary>Identificador; las mismas reglas que el de una forma (<see cref="ShapeIds.IsValid"/>).</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Descripción opcional.</summary>
    public string? Description { get; init; }

    /// <summary>Atributos, en el orden en que se piden al insertar.</summary>
    public IReadOnlyList<TemplateAttribute> Attributes { get; init; } = [];

    /// <summary>Nodo superior de la estructura, con sus descendientes.</summary>
    public required TemplateNode Root { get; init; }

    /// <summary>Indica si un texto sirve como identificador de plantilla.</summary>
    /// <param name="id">Texto.</param>
    public static bool IsValidId(string? id) => ShapeIds.IsValid(id);

    /// <summary>Número de nodos de la estructura, contado el superior.</summary>
    public int CountNodes() => Root.Flatten().Count();

    /// <summary>
    /// Comprueba que la plantilla se puede usar y devuelve sus problemas (vacía si no hay ninguno):
    /// identificador válido, nombre no vacío, atributos con clave válida y sin repetir, y estructura con
    /// <see cref="MaxNodes"/> nodos como mucho.
    /// </summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        if (!IsValidId(Id))
        {
            problems.Add($"El identificador «{Id}» de la plantilla no es válido.");
        }

        if (string.IsNullOrWhiteSpace(Name))
        {
            problems.Add($"La plantilla «{Id}» no tiene nombre.");
        }

        if (Root is null)
        {
            problems.Add($"La plantilla «{Id}» no tiene nodos.");
        }
        else if (Root.Flatten().Take(MaxNodes + 1).Count() > MaxNodes)
        {
            problems.Add($"La plantilla «{Id}» tiene más de {MaxNodes} nodos.");
        }

        var attributes = Attributes ?? [];
        if (attributes.Count > MaxAttributes)
        {
            problems.Add($"La plantilla «{Id}» tiene más de {MaxAttributes} atributos.");
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attribute in attributes)
        {
            if (attribute is null || !TemplateAttribute.IsValidKey(attribute.Key))
            {
                problems.Add($"La plantilla «{Id}» tiene un atributo con una clave no válida.");
            }
            else if (!keys.Add(attribute.Key))
            {
                problems.Add($"La plantilla «{Id}» repite el atributo «{attribute.Key}».");
            }
        }

        return problems;
    }

    /// <summary>
    /// Valores con los que se rellena la plantilla: los indicados para las claves que tiene, y el valor
    /// predeterminado para las demás. Se ignoran las claves que la plantilla no tiene.
    /// </summary>
    /// <param name="values">Valores indicados; <see langword="null"/> para usar los predeterminados.</param>
    public IReadOnlyDictionary<string, string> ResolveValues(IReadOnlyDictionary<string, string>? values)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var attribute in Attributes ?? [])
        {
            if (attribute is null || result.ContainsKey(attribute.Key))
            {
                continue;
            }

            result[attribute.Key] = values is not null && values.TryGetValue(attribute.Key, out var value) && value is not null
                ? value
                : attribute.DefaultValue;
        }

        return result;
    }

    /// <summary>
    /// Sustituye los marcadores <c>{clave}</c> de un texto por sus valores. Un marcador cuya clave no está
    /// en <paramref name="values"/> se deja tal cual; <c>{{</c> y <c>}}</c> escriben una llave.
    /// </summary>
    /// <param name="text">Texto con marcadores.</param>
    /// <param name="values">Valor de cada clave.</param>
    public static string Fill(string text, IReadOnlyDictionary<string, string> values)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(values);
        var result = new StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if ((c == '{' || c == '}') && i + 1 < text.Length && text[i + 1] == c)
            {
                result.Append(c);
                i += 2;
                continue;
            }

            if (c == '{')
            {
                var end = text.IndexOf('}', i + 1);
                if (end > i && values.TryGetValue(text[(i + 1)..end], out var value))
                {
                    result.Append(value);
                    i = end + 1;
                    continue;
                }
            }

            result.Append(c);
            i++;
        }

        return result.ToString();
    }
}

/// <summary>
/// Atributo de una plantilla: un dato que se pide al insertarla (por ejemplo, «responsable» o «fecha»)
/// y que se escribe en el texto de los nodos donde aparece <c>{clave}</c>.
/// </summary>
/// <param name="Key">Clave: letras ASCII, cifras, punto, guion y guion bajo (<see cref="IsValidKey"/>).</param>
/// <param name="Name">Nombre visible.</param>
/// <param name="DefaultValue">Valor si no se indica otro al insertar.</param>
public sealed record TemplateAttribute(string Key, string Name, string DefaultValue = "")
{
    /// <summary>Indica si un texto sirve como clave de atributo.</summary>
    /// <param name="key">Texto.</param>
    public static bool IsValidKey(string? key) => ShapeIds.IsValid(key);
}

/// <summary>Nodo de la estructura de una plantilla, con sus hijos.</summary>
public sealed record TemplateNode
{
    /// <summary>Texto; puede llevar marcadores <c>{clave}</c> de los atributos.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>Clase de nodo.</summary>
    public NodeKind Kind { get; init; } = NodeKind.Standard;

    /// <summary>
    /// Estilo de la paleta; <see langword="null"/> para el que corresponde a su posición en el mapa. Si
    /// al insertar el estilo no está en la paleta, también se usa el que corresponde.
    /// </summary>
    public string? NodeTypeId { get; init; }

    /// <summary>Cambios locales de estilo.</summary>
    public NodeStyleOverride? StyleOverride { get; init; }

    /// <summary>Tamaño.</summary>
    public NodeSize Size { get; init; } = NodeSize.Auto;

    /// <summary>Icono.</summary>
    public IconRef? Icon { get; init; }

    /// <summary>Notas; también admiten marcadores.</summary>
    public string? Notes { get; init; }

    /// <summary>
    /// Desplazamiento de su esquina superior izquierda respecto de la de su padre en la plantilla; en el
    /// nodo superior, respecto del punto donde se inserta.
    /// </summary>
    public Point2D Offset { get; init; }

    /// <summary>Hijos, en orden.</summary>
    public IReadOnlyList<TemplateNode> Children { get; init; } = [];

    /// <summary>Este nodo y todos sus descendientes, en preorden (sin recursión).</summary>
    public IEnumerable<TemplateNode> Flatten()
    {
        var pending = new Stack<TemplateNode>();
        pending.Push(this);
        while (pending.TryPop(out var node))
        {
            yield return node;
            var children = node.Children ?? [];
            for (var i = children.Count - 1; i >= 0; i--)
            {
                if (children[i] is { } child)
                {
                    pending.Push(child);
                }
            }
        }
    }
}
