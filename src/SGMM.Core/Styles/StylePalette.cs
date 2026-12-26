using System.Collections.ObjectModel;

namespace SGMM.Core.Styles;

/// <summary>
/// Paleta de estilos de un mapa: los estilos de nodo, de conector y de grupo que pueden usar
/// sus elementos. Cada mapa tiene la suya y viaja con él. Las bibliotecas de estilos
/// (<see cref="StyleLibrary"/>) se copian en la paleta al aplicarlas; el mapa no depende de ellas.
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

    /// <summary>
    /// Tipos de nodo integrados con sus valores predeterminados, en orden: Central, Principal,
    /// Secundario y Texto plano.
    /// </summary>
    public static IReadOnlyList<NodeType> DefaultNodeTypes { get; } =
    [
        new NodeType
        {
            Id = BuiltInStyleIds.CentralNode,
            Name = "Central",
            Shape = ShapeIds.RoundedRectangle,
            CornerRadius = 10,
            Fill = new ColorRgba(0, 84, 147),
            BorderColor = new ColorRgba(0, 60, 110),
            BorderThickness = 2,
            HasShadow = true,
            Padding = 14,
            FontSize = 15,
            IsBold = true,
            TextColor = ColorRgba.White,
            MinWidth = 120,
            MinHeight = 48,
            MaxWidth = 320,
        },
        new NodeType
        {
            Id = BuiltInStyleIds.MainNode,
            Name = "Principal",
            Shape = ShapeIds.RoundedRectangle,
            CornerRadius = 8,
            Fill = new ColorRgba(222, 235, 247),
            FillStyle = FillStyle.VerticalGradient,
            FillEnd = new ColorRgba(196, 218, 240),
            BorderColor = new ColorRgba(0, 84, 147),
            BorderThickness = 1.5,
            Padding = 10,
            FontSize = 12,
            IsBold = true,
            TextColor = new ColorRgba(0, 51, 92),
            MinWidth = 80,
            MaxWidth = 280,
        },
        new NodeType
        {
            Id = BuiltInStyleIds.SecondaryNode,
            Name = "Secundario",
            Shape = ShapeIds.RoundedRectangle,
            CornerRadius = 6,
            Fill = ColorRgba.White,
            BorderColor = new ColorRgba(127, 149, 184),
            BorderThickness = 1,
            Padding = 7,
            FontSize = 10.5,
            TextColor = new ColorRgba(31, 41, 51),
            MinWidth = 48,
            MaxWidth = 260,
        },
        new NodeType
        {
            Id = BuiltInStyleIds.PlainTextNode,
            Name = "Texto plano",
            Shape = ShapeIds.None,
            Fill = ColorRgba.Transparent,
            FillEnd = ColorRgba.Transparent,
            BorderThickness = 0,
            Padding = 3,
            FontSize = 10.5,
            TextColor = new ColorRgba(31, 41, 51),
            TextAlignment = TextAlign.Left,
            MinWidth = 24,
            MaxWidth = 300,
        },
    ];

    /// <summary>
    /// Tipos de conector integrados con sus valores predeterminados, en orden: Jerárquico (ramas
    /// padre-hijo) y Relación (conexiones libres).
    /// </summary>
    public static IReadOnlyList<ConnectorType> DefaultConnectorTypes { get; } =
    [
        new ConnectorType
        {
            Id = BuiltInStyleIds.HierarchicalConnector,
            Name = "Jerárquico",
            Color = new ColorRgba(127, 149, 184),
            Thickness = 1.6,
            Routing = ConnectorRouting.Curved,
        },
        new ConnectorType
        {
            Id = BuiltInStyleIds.FreeConnector,
            Name = "Relación",
            Color = new ColorRgba(128, 128, 128),
            Thickness = 1.4,
            LineStyle = LineStyle.Dashed,
            Routing = ConnectorRouting.Curved,
            EndCap = LineCap.ClosedArrow,
            EndCapSize = 9,
            LabelIsItalic = true,
        },
    ];

    /// <summary>Crea la paleta inicial de un mapa nuevo, con los estilos de <see cref="BuiltInStyleIds"/>.</summary>
    internal static StylePalette CreateDefault()
    {
        var palette = new StylePalette();
        palette._nodeTypes.AddRange(DefaultNodeTypes);
        palette._connectorTypes.AddRange(DefaultConnectorTypes);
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

    /// <summary>Quita un estilo de nodo que no sea integrado.</summary>
    /// <param name="id">Id del estilo.</param>
    /// <returns>El estilo quitado y la posición que ocupaba, para poder deshacer.</returns>
    /// <exception cref="InvalidOperationException">Si es un estilo integrado.</exception>
    /// <exception cref="KeyNotFoundException">Si no existe.</exception>
    internal (NodeType NodeType, int Index) RemoveNodeType(string id)
    {
        if (BuiltInStyleIds.IsBuiltInNodeType(id))
        {
            throw new InvalidOperationException($"El tipo de nodo integrado «{id}» no se puede borrar.");
        }

        return Remove(_nodeTypes, id, t => t.Id);
    }

    /// <summary>Vuelve a poner un estilo de nodo en la posición indicada (deshacer un borrado).</summary>
    /// <param name="index">Posición; se acota a la longitud de la lista.</param>
    /// <param name="nodeType">Estilo; su Id no puede existir ya.</param>
    internal void InsertNodeType(int index, NodeType nodeType) => Insert(_nodeTypes, index, nodeType, t => t.Id);

    /// <summary>Quita un estilo de conector que no sea integrado.</summary>
    /// <param name="id">Id del estilo.</param>
    /// <returns>El estilo quitado y la posición que ocupaba, para poder deshacer.</returns>
    /// <exception cref="InvalidOperationException">Si es un estilo integrado.</exception>
    /// <exception cref="KeyNotFoundException">Si no existe.</exception>
    internal (ConnectorType ConnectorType, int Index) RemoveConnectorType(string id)
    {
        if (BuiltInStyleIds.IsBuiltInConnectorType(id))
        {
            throw new InvalidOperationException($"El tipo de conector integrado «{id}» no se puede borrar.");
        }

        return Remove(_connectorTypes, id, t => t.Id);
    }

    /// <summary>Vuelve a poner un estilo de conector en la posición indicada (deshacer un borrado).</summary>
    /// <param name="index">Posición; se acota a la longitud de la lista.</param>
    /// <param name="connectorType">Estilo; su Id no puede existir ya.</param>
    internal void InsertConnectorType(int index, ConnectorType connectorType) => Insert(_connectorTypes, index, connectorType, t => t.Id);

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

    /// <summary>Quita un estilo de grupo que no sea el predeterminado.</summary>
    /// <param name="id">Id del estilo.</param>
    /// <returns>El estilo quitado y la posición que ocupaba, para poder deshacer.</returns>
    /// <exception cref="InvalidOperationException">Si es el estilo de grupo predeterminado.</exception>
    /// <exception cref="KeyNotFoundException">Si no existe.</exception>
    internal (GroupType Removed, int Index) RemoveGroupType(string id)
    {
        if (id == BuiltInStyleIds.DefaultGroup)
        {
            throw new InvalidOperationException($"El tipo de grupo integrado «{id}» no se puede borrar.");
        }

        return Remove(_groupTypes, id, t => t.Id);
    }

    /// <summary>Vuelve a poner un estilo de grupo en la posición indicada (deshacer un borrado).</summary>
    /// <param name="index">Posición; se acota a la longitud de la lista.</param>
    /// <param name="groupType">Estilo; su Id no puede existir ya.</param>
    internal void InsertGroupType(int index, GroupType groupType) => Insert(_groupTypes, index, groupType, t => t.Id);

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

    private static (T Item, int Index) Remove<T>(List<T> list, string id, Func<T, string> idOf)
        where T : class
    {
        var index = list.FindIndex(t => idOf(t) == id);
        if (index < 0)
        {
            throw new KeyNotFoundException($"La paleta no tiene ningún estilo con el Id «{id}».");
        }

        var removed = list[index];
        list.RemoveAt(index);
        return (removed, index);
    }

    private static void Insert<T>(List<T> list, int index, T item, Func<T, string> idOf)
        where T : class
    {
        Add(list, item, idOf);
        list.RemoveAt(list.Count - 1);
        list.Insert(Math.Clamp(index, 0, list.Count), item);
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
    /// <summary>Tipo del nodo central.</summary>
    public const string CentralNode = "nodo.central";

    /// <summary>Tipo «Principal»: el de los hijos directos del nodo central.</summary>
    public const string MainNode = "nodo.principal";

    /// <summary>
    /// Tipo «Secundario»: el de los nodos de segundo nivel en adelante. Conserva el Id del antiguo
    /// estilo «Estándar» para que los archivos anteriores sigan siendo válidos.
    /// </summary>
    public const string SecondaryNode = "nodo.estandar";

    /// <summary>Tipo «Texto plano».</summary>
    public const string PlainTextNode = "nodo.texto";

    /// <summary>
    /// Tipo «Jerárquico»: el de las ramas (conectores padre-hijo). Conserva el Id del antiguo estilo
    /// «Rama» para que los archivos anteriores sigan siendo válidos.
    /// </summary>
    public const string HierarchicalConnector = "conector.rama";

    /// <summary>Estilo de conexión libre entre dos nodos cualesquiera.</summary>
    public const string FreeConnector = "conector.libre";

    /// <summary>Estilo de grupo predeterminado.</summary>
    public const string DefaultGroup = "grupo.predeterminado";

    /// <summary>Indica si el Id es el de un tipo de nodo integrado (que no se puede borrar).</summary>
    /// <param name="id">Id del tipo.</param>
    public static bool IsBuiltInNodeType(string? id) => id is CentralNode or MainNode or SecondaryNode or PlainTextNode;

    /// <summary>Indica si el Id es el de un tipo de conector integrado (que no se puede borrar).</summary>
    /// <param name="id">Id del tipo.</param>
    public static bool IsBuiltInConnectorType(string? id) => id is HierarchicalConnector or FreeConnector;

    /// <summary>
    /// Indica si el Id es el de un tipo «de nivel» (Principal o Secundario): los que se asignan según la
    /// profundidad del nodo y cambian al reconectarlo a otro nivel.
    /// </summary>
    /// <param name="id">Id del tipo.</param>
    public static bool IsLevelNodeType(string? id) => id is MainNode or SecondaryNode;
}
