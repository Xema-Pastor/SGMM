using System.Globalization;
using SGMM.Core.Model;

namespace SGMM.Core.Styles;

/// <summary>
/// Biblioteca de estilos reutilizable: un conjunto completo de tipos de nodo, de conector y de grupo
/// más la configuración general, independiente de cualquier mapa. Se guarda en archivos
/// <c>.tmmstyle</c> y se aplica a un mapa con <see cref="Commands.ApplyStyleLibraryCommand"/>.
/// </summary>
/// <remarks>
/// Al aplicarla, los tipos se emparejan con los del mapa por su nombre (<see cref="SameName"/>), no por
/// su Id: así una biblioteca sirve para mapas creados por separado. Los Ids de la biblioteca solo se
/// usan como respaldo para los tipos integrados y para los tipos nuevos que se añaden al mapa.
/// </remarks>
public sealed record StyleLibrary
{
    /// <summary>Nombre visible de la biblioteca.</summary>
    public required string Name { get; init; }

    /// <summary>Descripción opcional.</summary>
    public string? Description { get; init; }

    /// <summary>Configuración general (fondo, cuadrícula, tema y color de selección).</summary>
    public GeneralSettings Settings { get; init; } = new();

    /// <summary>Tipos de nodo, en orden.</summary>
    public IReadOnlyList<NodeType> NodeTypes { get; init; } = [];

    /// <summary>Tipos de conector, en orden.</summary>
    public IReadOnlyList<ConnectorType> ConnectorTypes { get; init; } = [];

    /// <summary>Tipos de grupo, en orden.</summary>
    public IReadOnlyList<GroupType> GroupTypes { get; init; } = [];

    /// <summary>Crea una biblioteca con el estilo actual de un mapa: su paleta completa y su configuración general.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="name">Nombre de la biblioteca.</param>
    /// <param name="description">Descripción opcional.</param>
    /// <exception cref="ArgumentException">Si el nombre está vacío.</exception>
    public static StyleLibrary FromMap(MindMap map, string name, string? description = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new StyleLibrary
        {
            Name = name.Trim(),
            Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            Settings = map.Settings,
            NodeTypes = [.. map.Palette.NodeTypes],
            ConnectorTypes = [.. map.Palette.ConnectorTypes],
            GroupTypes = [.. map.Palette.GroupTypes],
        };
    }

    /// <summary>
    /// Indica si dos nombres de tipo se consideran el mismo al emparejar: sin tener en cuenta los
    /// espacios de los extremos, las mayúsculas ni las tildes («Relación» = «relacion»).
    /// </summary>
    /// <param name="a">Primer nombre.</param>
    /// <param name="b">Segundo nombre.</param>
    public static bool SameName(string? a, string? b) =>
        a is not null && b is not null
        && string.Compare(a.Trim(), b.Trim(), CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

    /// <summary>
    /// Indica si el contenido de las dos bibliotecas es el mismo (nombre, descripción, configuración y
    /// los tipos en el mismo orden). La igualdad del registro compara las listas por referencia.
    /// </summary>
    /// <param name="other">Otra biblioteca.</param>
    public bool HasSameContent(StyleLibrary? other) =>
        other is not null
        && Name == other.Name
        && Description == other.Description
        && Settings == other.Settings
        && NodeTypes.SequenceEqual(other.NodeTypes)
        && ConnectorTypes.SequenceEqual(other.ConnectorTypes)
        && GroupTypes.SequenceEqual(other.GroupTypes);
}
