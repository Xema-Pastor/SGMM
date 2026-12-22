namespace SGMM.Core.Styles;

/// <summary>
/// Biblioteca de estilos: el conjunto de tipos visuales y ajustes generales al que hace
/// referencia un mapa. Varios mapas pueden compartir la misma biblioteca.
/// </summary>
public sealed record StyleLibrary
{
    /// <summary>Identificador de la biblioteca predeterminada.</summary>
    public const string DefaultId = "sgmm.predeterminada";

    /// <summary>Identificador estable de la biblioteca.</summary>
    public required string Id { get; init; }

    /// <summary>Nombre visible.</summary>
    public required string Name { get; init; }

    /// <summary>Tipos de nodo.</summary>
    public IReadOnlyList<NodeType> NodeTypes { get; init; } = [];

    /// <summary>Tipos de conector.</summary>
    public IReadOnlyList<ConnectorType> ConnectorTypes { get; init; } = [];

    /// <summary>Tipos de grupo.</summary>
    public IReadOnlyList<GroupType> GroupTypes { get; init; } = [];

    /// <summary>Ajustes generales.</summary>
    public GeneralSettings Settings { get; init; } = new();

    /// <summary>Busca un tipo de nodo por su identificador.</summary>
    /// <param name="id">Identificador del tipo.</param>
    /// <returns>El tipo, o <see langword="null"/> si no existe.</returns>
    public NodeType? FindNodeType(string id) => NodeTypes.FirstOrDefault(t => t.Id == id);

    /// <summary>Busca un tipo de conector por su identificador.</summary>
    /// <param name="id">Identificador del tipo.</param>
    /// <returns>El tipo, o <see langword="null"/> si no existe.</returns>
    public ConnectorType? FindConnectorType(string id) => ConnectorTypes.FirstOrDefault(t => t.Id == id);

    /// <summary>Busca un tipo de grupo por su identificador.</summary>
    /// <param name="id">Identificador del tipo.</param>
    /// <returns>El tipo, o <see langword="null"/> si no existe.</returns>
    public GroupType? FindGroupType(string id) => GroupTypes.FirstOrDefault(t => t.Id == id);

    /// <summary>
    /// Crea la biblioteca predeterminada, que contiene todos los tipos de <see cref="BuiltInStyleIds"/>.
    /// </summary>
    public static StyleLibrary CreateDefault() => new()
    {
        Id = DefaultId,
        Name = "Predeterminada",
        NodeTypes =
        [
            new NodeType
            {
                Id = BuiltInStyleIds.CentralNode,
                Name = "Central",
                Shape = ShapeRef.RoundedRectangle,
                Fill = new ColorRgba(0, 84, 147),
                BorderColor = new ColorRgba(0, 60, 110),
                BorderThickness = 2,
                FontSize = 16,
                IsBold = true,
                TextColor = ColorRgba.White,
                Padding = 14,
            },
            new NodeType { Id = BuiltInStyleIds.StandardNode, Name = "Estándar" },
            new NodeType
            {
                Id = BuiltInStyleIds.PlainTextNode,
                Name = "Texto",
                Shape = ShapeRef.None,
                Fill = ColorRgba.Transparent,
                BorderThickness = 0,
                Padding = 2,
            },
        ],
        ConnectorTypes =
        [
            new ConnectorType { Id = BuiltInStyleIds.HierarchicalConnector, Name = "Jerárquico" },
            new ConnectorType
            {
                Id = BuiltInStyleIds.FreeConnector,
                Name = "Relación",
                LineStyle = LineStyle.Dashed,
                EndCap = LineCap.Arrow,
            },
        ],
        GroupTypes =
        [
            new GroupType { Id = BuiltInStyleIds.DefaultGroup, Name = "Grupo" },
        ],
    };
}

/// <summary>
/// Identificadores de los tipos visuales que existen en toda biblioteca predeterminada.
/// </summary>
public static class BuiltInStyleIds
{
    /// <summary>Tipo del nodo central.</summary>
    public const string CentralNode = "nodo.central";

    /// <summary>Tipo de nodo estándar.</summary>
    public const string StandardNode = "nodo.estandar";

    /// <summary>Tipo de nodo de texto plano.</summary>
    public const string PlainTextNode = "nodo.texto";

    /// <summary>Tipo de conector padre-hijo.</summary>
    public const string HierarchicalConnector = "conector.jerarquico";

    /// <summary>Tipo de conector libre entre dos nodos cualesquiera.</summary>
    public const string FreeConnector = "conector.libre";

    /// <summary>Tipo de grupo predeterminado.</summary>
    public const string DefaultGroup = "grupo.predeterminado";
}
