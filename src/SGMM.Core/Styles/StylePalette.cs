using System.Collections.ObjectModel;

namespace SGMM.Core.Styles;

/// <summary>
/// Paleta de estilos de un mapa: los estilos de nodo, de conector y de grupo que pueden usar
/// sus elementos. Cada mapa tiene la suya y viaja con él; no hay bibliotecas compartidas.
/// </summary>
/// <remarks>
/// Invariantes: los identificadores no se repiten dentro de cada lista y los estilos de
/// <see cref="BuiltInStyleIds"/> siempre existen. Solo los comandos de Core pueden modificarla.
/// </remarks>
public sealed class StylePalette
{
    private readonly List<NodeType> _nodeTypes = [];
    private readonly List<ConnectorType> _connectorTypes = [];
    private readonly List<GroupType> _groupTypes = [];

    private StylePalette()
    {
        NodeTypes = new ReadOnlyCollection<NodeType>(_nodeTypes);
        ConnectorTypes = new ReadOnlyCollection<ConnectorType>(_connectorTypes);
        GroupTypes = new ReadOnlyCollection<GroupType>(_groupTypes);
    }

    /// <summary>Estilos de nodo.</summary>
    public IReadOnlyList<NodeType> NodeTypes { get; }

    /// <summary>Estilos de conector.</summary>
    public IReadOnlyList<ConnectorType> ConnectorTypes { get; }

    /// <summary>Estilos de grupo.</summary>
    public IReadOnlyList<GroupType> GroupTypes { get; }

    /// <summary>Busca un estilo de nodo por su identificador.</summary>
    /// <param name="id">Identificador del estilo.</param>
    /// <returns>El estilo, o <see langword="null"/> si no existe.</returns>
    public NodeType? FindNodeType(string id) => _nodeTypes.Find(t => t.Id == id);

    /// <summary>Busca un estilo de conector por su identificador.</summary>
    /// <param name="id">Identificador del estilo.</param>
    /// <returns>El estilo, o <see langword="null"/> si no existe.</returns>
    public ConnectorType? FindConnectorType(string id) => _connectorTypes.Find(t => t.Id == id);

    /// <summary>Busca un estilo de grupo por su identificador.</summary>
    /// <param name="id">Identificador del estilo.</param>
    /// <returns>El estilo, o <see langword="null"/> si no existe.</returns>
    public GroupType? FindGroupType(string id) => _groupTypes.Find(t => t.Id == id);

    /// <summary>Crea la paleta inicial de un mapa nuevo, con los estilos de <see cref="BuiltInStyleIds"/>.</summary>
    internal static StylePalette CreateDefault()
    {
        var palette = new StylePalette();
        palette._nodeTypes.AddRange(
        [
            new NodeType
            {
                Id = BuiltInStyleIds.CentralNode,
                Name = "Central",
                Shape = ShapeKind.RoundedRectangle,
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
                Shape = ShapeKind.None,
                Fill = ColorRgba.Transparent,
                BorderThickness = 0,
                Padding = 2,
            },
        ]);
        palette._connectorTypes.AddRange(
        [
            new ConnectorType { Id = BuiltInStyleIds.HierarchicalConnector, Name = "Rama" },
            new ConnectorType
            {
                Id = BuiltInStyleIds.FreeConnector,
                Name = "Relación",
                LineStyle = LineStyle.Dashed,
                EndCap = LineCap.Arrow,
            },
        ]);
        palette._groupTypes.Add(new GroupType { Id = BuiltInStyleIds.DefaultGroup, Name = "Grupo" });
        return palette;
    }

    /// <summary>
    /// Reconstruye una paleta a partir de sus estilos. Descarta los estilos sin Id o con el Id
    /// repetido y añade los integrados que falten; cada corrección se comunica a <paramref name="problem"/>.
    /// </summary>
    /// <param name="nodeTypes">Estilos de nodo.</param>
    /// <param name="connectorTypes">Estilos de conector.</param>
    /// <param name="groupTypes">Estilos de grupo.</param>
    /// <param name="problem">Recibe la descripción de cada corrección (puede lanzar una excepción para abortar).</param>
    internal static StylePalette Restore(
        IEnumerable<NodeType> nodeTypes,
        IEnumerable<ConnectorType> connectorTypes,
        IEnumerable<GroupType> groupTypes,
        Action<string> problem)
    {
        var palette = new StylePalette();
        var defaults = CreateDefault();
        RestoreList(nodeTypes, palette._nodeTypes, defaults._nodeTypes, t => t.Id, "nodo", problem);
        RestoreList(connectorTypes, palette._connectorTypes, defaults._connectorTypes, t => t.Id, "conector", problem);
        RestoreList(groupTypes, palette._groupTypes, defaults._groupTypes, t => t.Id, "grupo", problem);
        return palette;
    }

    /// <summary>Añade un estilo de nodo nuevo.</summary>
    /// <param name="nodeType">Estilo; su Id no puede existir ya.</param>
    internal void AddNodeType(NodeType nodeType) => Add(_nodeTypes, nodeType, t => t.Id);

    /// <summary>Sustituye el estilo de nodo que tiene el mismo Id.</summary>
    /// <param name="nodeType">Nueva versión del estilo.</param>
    /// <returns>La versión anterior, para poder deshacer.</returns>
    internal NodeType ReplaceNodeType(NodeType nodeType) => Replace(_nodeTypes, nodeType, t => t.Id);

    /// <summary>Añade un estilo de conector nuevo.</summary>
    /// <param name="connectorType">Estilo; su Id no puede existir ya.</param>
    internal void AddConnectorType(ConnectorType connectorType) => Add(_connectorTypes, connectorType, t => t.Id);

    /// <summary>Sustituye el estilo de conector que tiene el mismo Id.</summary>
    /// <param name="connectorType">Nueva versión del estilo.</param>
    /// <returns>La versión anterior, para poder deshacer.</returns>
    internal ConnectorType ReplaceConnectorType(ConnectorType connectorType) => Replace(_connectorTypes, connectorType, t => t.Id);

    /// <summary>Añade un estilo de grupo nuevo.</summary>
    /// <param name="groupType">Estilo; su Id no puede existir ya.</param>
    internal void AddGroupType(GroupType groupType) => Add(_groupTypes, groupType, t => t.Id);

    /// <summary>Sustituye el estilo de grupo que tiene el mismo Id.</summary>
    /// <param name="groupType">Nueva versión del estilo.</param>
    /// <returns>La versión anterior, para poder deshacer.</returns>
    internal GroupType ReplaceGroupType(GroupType groupType) => Replace(_groupTypes, groupType, t => t.Id);

    private static void Add<T>(List<T> list, T item, Func<T, string> idOf)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(item);
        var id = idOf(item);
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        if (list.Exists(t => idOf(t) == id))
        {
            throw new InvalidOperationException($"La paleta ya tiene un estilo con el Id «{id}».");
        }

        list.Add(item);
    }

    private static void RestoreList<T>(
        IEnumerable<T> source,
        List<T> target,
        List<T> builtIns,
        Func<T, string> idOf,
        string kind,
        Action<string> problem)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        foreach (var item in source)
        {
            var id = item is null ? null : idOf(item);
            if (item is null || string.IsNullOrWhiteSpace(id))
            {
                problem($"Se descarta un estilo de {kind} sin identificador.");
                continue;
            }

            if (target.Exists(t => idOf(t) == id))
            {
                problem($"El estilo de {kind} «{id}» está repetido; se conserva el primero.");
                continue;
            }

            target.Add(item);
        }

        foreach (var builtIn in builtIns)
        {
            var id = idOf(builtIn);
            if (!target.Exists(t => idOf(t) == id))
            {
                problem($"Falta el estilo integrado de {kind} «{id}»; se añade con sus valores predeterminados.");
                target.Add(builtIn);
            }
        }
    }

    private static T Replace<T>(List<T> list, T item, Func<T, string> idOf)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(item);
        var id = idOf(item);
        var index = list.FindIndex(t => idOf(t) == id);
        if (index < 0)
        {
            throw new KeyNotFoundException($"La paleta no tiene ningún estilo con el Id «{id}».");
        }

        var previous = list[index];
        list[index] = item;
        return previous;
    }
}

/// <summary>
/// Identificadores de los estilos que toda paleta contiene siempre y que el modelo asigna por defecto.
/// </summary>
public static class BuiltInStyleIds
{
    /// <summary>Estilo del nodo central.</summary>
    public const string CentralNode = "nodo.central";

    /// <summary>Estilo de nodo estándar.</summary>
    public const string StandardNode = "nodo.estandar";

    /// <summary>Estilo de nodo de texto plano.</summary>
    public const string PlainTextNode = "nodo.texto";

    /// <summary>Estilo de rama (conector padre-hijo).</summary>
    public const string HierarchicalConnector = "conector.rama";

    /// <summary>Estilo de conexión libre entre dos nodos cualesquiera.</summary>
    public const string FreeConnector = "conector.libre";

    /// <summary>Estilo de grupo predeterminado.</summary>
    public const string DefaultGroup = "grupo.predeterminado";
}
