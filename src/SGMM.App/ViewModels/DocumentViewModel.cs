using System.IO;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Layout;
using SGMM.Persistence;

namespace SGMM.App.ViewModels;

/// <summary>
/// Documento abierto: el mapa, su historial de deshacer y rehacer, la selección y la edición de texto.
/// </summary>
/// <remarks>
/// Todos los cambios del mapa pasan por <see cref="History"/> con comandos de Core.
/// </remarks>
public sealed partial class DocumentViewModel : ObservableObject
{
    /// <summary>Texto de un nodo recién creado.</summary>
    public const string NewNodeText = "Nuevo nodo";

    /// <summary>Si un borrado afecta a más nodos que estos (contados los descendientes), se pide confirmación.</summary>
    public const int DeleteConfirmationThreshold = 10;

    private readonly INodeMeasurer _measurer;
    private readonly IDialogService _dialogs;
    private readonly HashSet<Guid> _selection = [];
    private readonly Dictionary<string, ReadOnlyMemory<byte>> _assets;
    private string? _filePath;
    private Guid? _primaryId;
    private Guid? _editingNodeId;
    private IReadOnlyList<Guid>? _reparentPending;
    private IReadOnlyList<Option<string>> _nodeTypeChoices = [];
    private readonly HashSet<Guid> _connectorSelection = [];
    private IReadOnlyList<Option<string>> _connectorTypeChoices = [];

    /// <summary>Crea el documento.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="filePath">Archivo del que se leyó; <see langword="null"/> si es nuevo.</param>
    /// <param name="assets">Adjuntos del archivo, que se conservan al guardar.</param>
    /// <param name="measurer">Medidas de los nodos, para colocar los nuevos.</param>
    /// <param name="dialogs">Diálogos, para pedir confirmación antes de borrar muchos nodos.</param>
    /// <param name="media">Imágenes e iconos; por defecto, ninguno.</param>
    /// <param name="links">Apertura de los vínculos; por defecto, ninguna.</param>
    public DocumentViewModel(
        MindMap map,
        string? filePath,
        IReadOnlyDictionary<string, ReadOnlyMemory<byte>>? assets,
        INodeMeasurer measurer,
        IDialogService dialogs,
        MediaServices? media = null,
        ILinkLauncher? links = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(measurer);
        ArgumentNullException.ThrowIfNull(dialogs);
        Map = map;
        _filePath = filePath;
        _assets = new Dictionary<string, ReadOnlyMemory<byte>>(assets ?? new Dictionary<string, ReadOnlyMemory<byte>>(), StringComparer.Ordinal);
        _media = media ?? MediaServices.None;
        _measurer = measurer;
        _dialogs = dialogs;
        History.Changed += OnHistoryChanged;

        UndoCommand = new RelayCommand(Undo, () => History.CanUndo);
        RedoCommand = new RelayCommand(Redo, () => History.CanRedo);
        AddChildCommand = new RelayCommand(AddChild, () => PrimarySelectionId is not null);
        AddSiblingCommand = new RelayCommand(AddSibling, () => PrimarySelectionId is not null);
        EditTextCommand = new RelayCommand(() => BeginEdit(PrimarySelectionId!.Value), () => PrimarySelectionId is not null);
        SelectAllCommand = new RelayCommand(() => SetSelection(Map.Nodes.Where(n => !Map.IsHidden(n.Id)).Select(n => n.Id), additive: false));
        DeleteCommand = new RelayCommand(
            DeleteSelection,
            () => DeleteNodesCommand.TopLevel(Map, _selection).Count > 0 || DeleteFreeConnectorsCommand.CanDelete(Map, _connectorSelection));
        DuplicateCommand = new RelayCommand(DuplicateSelection, () => DeleteNodesCommand.TopLevel(Map, _selection).Count > 0);
        ToggleFoldCommand = new RelayCommand(ToggleFoldSelection, () => SetCollapsedCommand.ToggleTarget(Map, _selection) is not null);
        NavigateUpCommand = new RelayCommand(() => Navigate(NavigationDirection.Up));
        NavigateDownCommand = new RelayCommand(() => Navigate(NavigationDirection.Down));
        NavigateLeftCommand = new RelayCommand(() => Navigate(NavigationDirection.Left));
        NavigateRightCommand = new RelayCommand(() => Navigate(NavigationDirection.Right));
        SelectConnectorsCommand = new RelayCommand(() => SelectConnectorsOfSelection(), () => ConnectorsOfSelection().Count > 0);
        ReparentToCommand = new RelayCommand(BeginReparentPick, () => DeleteNodesCommand.TopLevel(Map, _selection).Count > 0);
        ToPlainTextCommand = new RelayCommand(
            () => SetKind(NodeKind.PlainText),
            () => SetNodeKindCommand.WouldChange(Map, _selection, NodeKind.PlainText));
        ToStandardCommand = new RelayCommand(
            () => SetKind(NodeKind.Standard),
            () => SetNodeKindCommand.WouldChange(Map, _selection, NodeKind.Standard));
        ApplyNodeTypeCommand = new RelayCommand<string>(
            id => { if (id is not null) { ApplyNodeType(id); } },
            id => id is not null && Map.Palette.FindNodeType(id) is not null && SetNodeTypeCommand.WouldChange(Map, _selection, id));
        ApplyConnectorTypeCommand = new RelayCommand<string>(
            id => { if (id is not null) { ApplyConnectorType(id); } },
            id => id is not null && SetConnectorTypeCommand.WouldChange(Map, ConnectorTargetIds, id));
        ResetConnectorRouteCommand = new RelayCommand(
            ResetConnectorRoute,
            () => _connectorSelection.Any(id => Map.FindConnector(id) is { ControlPoints.Count: > 0 }));
        ClearStyleOverridesCommand = new RelayCommand(ClearStyleOverrides, () => SelectionHasStyleOverrides);
        GroupCommand = new RelayCommand(GroupSelection, () => GroupNodesCommand.CanGroup(Map, _selection, _groupSelection));
        UngroupCommand = new RelayCommand(UngroupSelection, () => UngroupTargets().Count > 0);
        RemoveFromGroupCommand = new RelayCommand(RemoveSelectionFromGroup, () => SGMM.Core.Commands.RemoveFromGroupCommand.CanRemove(Map, _selection));
        DetachCommand = new RelayCommand(DetachSelection, () => DetachNodesCommand.CanDetach(Map, _selection));
        InsertTextCommand = new RelayCommand(InsertText);
        RemoveGroupTitleCommand = new RelayCommand(() => GroupTitle = string.Empty, () => SelectedGroup is { Title.Length: > 0 });
        InitializeMedia();
        InitializeLinks(links);
        RefreshNodeTypeChoices();
        RefreshConnectorTypeChoices();
        RefreshGroupTypeChoices();
        InitializeLayout();
    }

    /// <summary>Se lanza cuando cambia el contenido del mapa (también al deshacer y rehacer).</summary>
    public event EventHandler? MapChanged;

    /// <summary>Se lanza cuando cambia la selección (de nodos o de conectores).</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Pide a la vista que lleve el foco al cuadro de la etiqueta del conector seleccionado (por
    /// ejemplo, al hacer doble clic en un conector).
    /// </summary>
    public event EventHandler? ConnectorLabelEditRequested;

    /// <summary>
    /// Pide a la vista que desplace el lienzo, si hace falta, para que se vea el nodo indicado
    /// (por ejemplo, al llegar a él con las flechas).
    /// </summary>
    public event EventHandler<Guid>? BringIntoViewRequested;

    /// <summary>Mapa.</summary>
    public MindMap Map { get; }

    /// <summary>Historial de deshacer y rehacer.</summary>
    public UndoRedoStack History { get; } = new();

    /// <summary>Archivo del documento; <see langword="null"/> si aún no se ha guardado.</summary>
    public string? FilePath
    {
        get => _filePath;
        private set
        {
            if (SetProperty(ref _filePath, value))
            {
                OnPropertyChanged(nameof(DisplayName));
            }
        }
    }

    /// <summary>Nombre para la ventana y los mensajes.</summary>
    public string DisplayName => FilePath is null ? "Sin título" : Path.GetFileName(FilePath);

    /// <summary>Indica si hay cambios sin guardar.</summary>
    public bool IsModified => !History.IsAtSavePoint;

    /// <summary>Número de nodos del mapa.</summary>
    public int NodeCount => Map.Nodes.Count;

    /// <summary>Texto de la opción Deshacer del menú.</summary>
    public string UndoHeader => History.UndoDescription is { } d ? $"_Deshacer: {d}" : "_Deshacer";

    /// <summary>Texto de la opción Rehacer del menú.</summary>
    public string RedoHeader => History.RedoDescription is { } d ? $"_Rehacer: {d}" : "_Rehacer";

    /// <summary>Nodos seleccionados.</summary>
    public IReadOnlyCollection<Guid> SelectedIds => _selection;

    /// <summary>Nodo seleccionado en último lugar, sobre el que actúan Tab, Enter y F2.</summary>
    public Guid? PrimarySelectionId => _primaryId;

    /// <summary>Número de nodos seleccionados.</summary>
    public int SelectionCount => _selection.Count;

    /// <summary>Nodo cuyo texto se está editando; <see langword="null"/> si no se edita ninguno.</summary>
    public Guid? EditingNodeId
    {
        get => _editingNodeId;
        private set => SetProperty(ref _editingNodeId, value);
    }

    /// <summary>Deshace el último cambio.</summary>
    public RelayCommand UndoCommand { get; }

    /// <summary>Rehace el último cambio deshecho.</summary>
    public RelayCommand RedoCommand { get; }

    /// <summary>Crea un hijo del nodo seleccionado y empieza a editar su texto.</summary>
    public RelayCommand AddChildCommand { get; }

    /// <summary>Crea un hermano del nodo seleccionado (o un hijo, si es el central) y empieza a editar su texto.</summary>
    public RelayCommand AddSiblingCommand { get; }

    /// <summary>Empieza a editar el texto del nodo seleccionado.</summary>
    public RelayCommand EditTextCommand { get; }

    /// <summary>Selecciona todos los nodos.</summary>
    public RelayCommand SelectAllCommand { get; }

    /// <summary>Borra los nodos seleccionados con sus descendientes (Supr).</summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>Duplica los nodos seleccionados con sus descendientes (Ctrl+D).</summary>
    public RelayCommand DuplicateCommand { get; }

    /// <summary>Pliega las ramas de los nodos seleccionados o, si ya están plegadas, las despliega (Espacio).</summary>
    public RelayCommand ToggleFoldCommand { get; }

    /// <summary>Selecciona el nodo de arriba (flecha arriba).</summary>
    public RelayCommand NavigateUpCommand { get; }

    /// <summary>Selecciona el nodo de abajo (flecha abajo).</summary>
    public RelayCommand NavigateDownCommand { get; }

    /// <summary>Selecciona el nodo de la izquierda (flecha izquierda).</summary>
    public RelayCommand NavigateLeftCommand { get; }

    /// <summary>Selecciona el nodo de la derecha (flecha derecha).</summary>
    public RelayCommand NavigateRightCommand { get; }

    /// <summary>Selecciona los conectores de los nodos seleccionados (<see cref="SelectConnectorsOfSelection"/>).</summary>
    public RelayCommand SelectConnectorsCommand { get; }

    /// <summary>Empieza «Reconectar a…»: el siguiente nodo en el que se haga clic será el nuevo padre de la selección.</summary>
    public RelayCommand ReparentToCommand { get; }

    /// <summary>Convierte los nodos seleccionados en nodos de texto simple.</summary>
    public RelayCommand ToPlainTextCommand { get; }

    /// <summary>Convierte los nodos seleccionados en nodos estándar.</summary>
    public RelayCommand ToStandardCommand { get; }

    /// <summary>Aplica a los nodos seleccionados el tipo indicado (Id del tipo como parámetro).</summary>
    public RelayCommand<string> ApplyNodeTypeCommand { get; }

    /// <summary>Tipos de nodo de la paleta del mapa (Id y nombre), para el panel lateral y el menú Formato.</summary>
    public IReadOnlyList<Option<string>> NodeTypeChoices
    {
        get => _nodeTypeChoices;
        private set => SetProperty(ref _nodeTypeChoices, value);
    }

    /// <summary>
    /// Tipo de los nodos seleccionados; <see langword="null"/> si no hay selección o tienen tipos
    /// distintos. Al asignarlo, se cambia el tipo de todos los seleccionados (se puede deshacer).
    /// </summary>
    public string? SelectedNodeTypeId
    {
        get
        {
            string? common = null;
            foreach (var id in _selection)
            {
                if (!Map.TryGetNode(id, out var node))
                {
                    continue;
                }

                if (common is null)
                {
                    common = node.NodeTypeId;
                }
                else if (common != node.NodeTypeId)
                {
                    return null;
                }
            }

            return common;
        }

        set
        {
            // La lista desplegable escribe null al cambiar sus opciones: no es una petición del usuario.
            if (value is not null)
            {
                ApplyNodeType(value);
            }
        }
    }

    /// <summary>Indica si hay nodos seleccionados.</summary>
    public bool HasSelection => _selection.Count > 0;

    /// <summary>Texto del panel lateral sobre el tipo de la selección.</summary>
    public string SelectionTypeHint => _selection.Count switch
    {
        0 => "Seleccione uno o varios nodos para cambiar su tipo.",
        _ when SelectedNodeTypeId is null => "Los nodos seleccionados tienen tipos distintos. Elija uno para aplicarlo a todos.",
        1 => "El cambio se puede deshacer.",
        var n => $"Se aplica a los {n} nodos seleccionados. El cambio se puede deshacer.",
    };

    /// <summary>Conectores seleccionados. La selección de conectores y la de nodos no se mezclan.</summary>
    public IReadOnlyCollection<Guid> SelectedConnectorIds => _connectorSelection;

    /// <summary>Número de conectores seleccionados.</summary>
    public int ConnectorSelectionCount => _connectorSelection.Count;

    /// <summary>Indica si hay conectores seleccionados.</summary>
    public bool HasConnectorSelection => _connectorSelection.Count > 0;

    /// <summary>Aplica a los conectores del panel lateral el tipo indicado (Id del tipo como parámetro).</summary>
    public RelayCommand<string> ApplyConnectorTypeCommand { get; }

    /// <summary>Quita los puntos de control de los conectores seleccionados: vuelven a su recorrido automático.</summary>
    public RelayCommand ResetConnectorRouteCommand { get; }

    /// <summary>
    /// Quita los cambios locales de estilo de los nodos seleccionados o, si no hay nodos seleccionados,
    /// de los conectores seleccionados: vuelven a verse como su tipo.
    /// </summary>
    public RelayCommand ClearStyleOverridesCommand { get; }

    /// <summary>Tipos de conector de la paleta del mapa (Id y nombre), para el panel lateral y el menú Formato.</summary>
    public IReadOnlyList<Option<string>> ConnectorTypeChoices
    {
        get => _connectorTypeChoices;
        private set => SetProperty(ref _connectorTypeChoices, value);
    }

    /// <summary>
    /// Conectores a los que se aplica un tipo desde el panel lateral o el menú: los seleccionados o,
    /// si hay nodos seleccionados, sus ramas (el conector que los une con su padre).
    /// </summary>
    public IReadOnlyList<Guid> ConnectorTargetIds => _connectorSelection.Count > 0
        ? [.. _connectorSelection]
        : [.. _selection.Select(Map.FindHierarchicalConnector).OfType<Connector>().Select(c => c.Id)];

    /// <summary>Indica si hay conectores a los que aplicar un tipo.</summary>
    public bool HasConnectorTarget => ConnectorTargetIds.Count > 0;

    /// <summary>
    /// Tipo de los conectores del panel lateral (<see cref="ConnectorTargetIds"/>); <see langword="null"/>
    /// si no hay ninguno o tienen tipos distintos. Al asignarlo se cambia el tipo de todos (se puede deshacer).
    /// </summary>
    public string? SelectedConnectorTypeId
    {
        get
        {
            var types = ConnectorTargetIds.Select(id => Map.FindConnector(id)?.ConnectorTypeId).Distinct().ToList();
            return types.Count == 1 ? types[0] : null;
        }

        set
        {
            // La lista desplegable escribe null al cambiar sus opciones: no es una petición del usuario.
            if (value is not null)
            {
                ApplyConnectorType(value);
            }
        }
    }

    /// <summary>Título de la lista de tipos de conector del panel lateral.</summary>
    public string ConnectorTypeCaption => _connectorSelection.Count > 0 ? "Tipo de _conector:" : "Tipo de _rama (unión con el padre):";

    /// <summary>Texto del panel lateral sobre el tipo de conector.</summary>
    public string ConnectorTypeHint => ConnectorTargetIds.Count switch
    {
        0 when _selection.Count > 0 => "El nodo central no tiene rama.",
        0 => "Seleccione un conector (clic en la línea) o los nodos cuyas ramas quiera cambiar.",
        _ when SelectedConnectorTypeId is null => "Tienen tipos distintos. Elija uno para aplicarlo a todos.",
        1 => "El cambio se puede deshacer.",
        var n => $"Se aplica a {n} conectores. El cambio se puede deshacer.",
    };

    /// <summary>
    /// Etiqueta de los conectores seleccionados (vacía si no tienen o si son distintas). Al asignarla
    /// se cambia la de todos (se puede deshacer); un texto vacío quita la etiqueta.
    /// </summary>
    public string ConnectorLabel
    {
        get
        {
            var labels = _connectorSelection.Select(id => Map.FindConnector(id)?.Label).Distinct().ToList();
            return labels.Count == 1 ? labels[0] ?? string.Empty : string.Empty;
        }

        set
        {
            if (_connectorSelection.Count > 0 && SetConnectorLabelCommand.WouldChange(Map, _connectorSelection, value))
            {
                CancelEdit();
                Execute(new SetConnectorLabelCommand(Map, [.. _connectorSelection], value));
            }
        }
    }

    /// <summary>Tema de la interfaz guardado en el mapa.</summary>
    public MenuTheme Theme => Map.Settings.MenuTheme;

    /// <summary>Indica si se está esperando a que el usuario elija el nuevo padre («Reconectar a…»).</summary>
    public bool IsPickingParent => _reparentPending is not null;

    /// <summary>Nodos que se reconectarán al elegir el nuevo padre; vacío si no se está eligiendo.</summary>
    public IReadOnlyList<Guid> PendingReparentIds => _reparentPending ?? [];

    /// <summary>Indicación para la barra de estado; vacía si no hay ninguna.</summary>
    public string StatusHint => IsPickingParent
        ? "Haga clic en el nuevo padre (Esc para cancelar)."
        : string.Empty;

    // ───────────────────────────── Selección ─────────────────────────────

    /// <summary>Indica si el nodo está seleccionado.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public bool IsSelected(Guid nodeId) => _selection.Contains(nodeId);

    /// <summary>Selecciona solo el nodo indicado.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <remarks>
    /// Si el nodo está en un grupo en el que no se ha entrado, se selecciona el grupo entero; si se
    /// había entrado en otro grupo, se sale de él.
    /// </remarks>
    public void SelectOnly(Guid nodeId)
    {
        LeaveEnteredGroupUnlessMember(nodeId);
        if (UnitGroupOf(nodeId) is { } group)
        {
            SelectGroupOnly(group.Id, nodeId);
            return;
        }

        if (_selection.Count == 1 && _selection.Contains(nodeId) && _connectorSelection.Count == 0 && _groupSelection.Count == 0)
        {
            return;
        }

        _connectorSelection.Clear();
        _groupSelection.Clear();
        _selection.Clear();
        _selection.Add(nodeId);
        _primaryId = nodeId;
        OnSelectionChanged();
    }

    /// <summary>Añade el nodo a la selección o lo quita si ya estaba (Ctrl+clic).</summary>
    /// <param name="nodeId">Id del nodo.</param>
    /// <remarks>Si el nodo está en un grupo en el que no se ha entrado, se añade o se quita el grupo entero.</remarks>
    public void ToggleSelection(Guid nodeId)
    {
        LeaveEnteredGroupUnlessMember(nodeId);
        if (UnitGroupOf(nodeId) is { } group)
        {
            ToggleGroupSelection(group.Id);
            return;
        }

        _connectorSelection.Clear();
        if (_selection.Remove(nodeId))
        {
            if (_primaryId == nodeId)
            {
                _primaryId = _selection.Count > 0 ? _selection.Last() : null;
            }
        }
        else
        {
            _selection.Add(nodeId);
            _primaryId = nodeId;
        }

        OnSelectionChanged();
    }

    /// <summary>Selecciona los nodos indicados (por ejemplo, con el rectángulo de selección).</summary>
    /// <param name="nodeIds">Nodos.</param>
    /// <param name="additive">Si es <see langword="true"/>, se añaden a la selección actual.</param>
    /// <remarks>
    /// Un nodo de un grupo en el que no se ha entrado selecciona el grupo entero. Dentro de un grupo,
    /// solo se seleccionan sus miembros.
    /// </remarks>
    public void SetSelection(IEnumerable<Guid> nodeIds, bool additive)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        _connectorSelection.Clear();
        if (!additive)
        {
            _selection.Clear();
            _groupSelection.Clear();
            _primaryId = null;
        }

        var entered = EnteredGroup;
        foreach (var id in nodeIds)
        {
            if (!Map.ContainsNode(id) || (entered is not null && !entered.MemberIds.Contains(id)))
            {
                continue;
            }

            if (UnitGroupOf(id) is { } group)
            {
                if (_groupSelection.Add(group.Id))
                {
                    _selection.UnionWith(group.MemberIds);
                    _primaryId = id;
                }
            }
            else if (_selection.Add(id))
            {
                _primaryId = id;
            }
        }

        OnSelectionChanged();
    }

    /// <summary>Vacía la selección y sale del grupo en el que se hubiera entrado.</summary>
    public void ClearSelection()
    {
        var left = SetEnteredGroup(null);
        if (_selection.Count == 0 && _connectorSelection.Count == 0 && _groupSelection.Count == 0)
        {
            if (left)
            {
                OnSelectionChanged();
            }

            return;
        }

        _selection.Clear();
        _connectorSelection.Clear();
        _groupSelection.Clear();
        _primaryId = null;
        OnSelectionChanged();
    }

    /// <summary>Indica si el conector está seleccionado.</summary>
    /// <param name="connectorId">Id del conector.</param>
    public bool IsConnectorSelected(Guid connectorId) => _connectorSelection.Contains(connectorId);

    /// <summary>Selecciona solo el conector indicado (y ningún nodo).</summary>
    /// <param name="connectorId">Id del conector.</param>
    public void SelectConnectorOnly(Guid connectorId)
    {
        if (Map.FindConnector(connectorId) is null
            || (_connectorSelection.Count == 1 && _connectorSelection.Contains(connectorId) && _selection.Count == 0))
        {
            return;
        }

        CancelEdit();
        _selection.Clear();
        _groupSelection.Clear();
        _primaryId = null;
        _connectorSelection.Clear();
        _connectorSelection.Add(connectorId);
        OnSelectionChanged();
    }

    /// <summary>
    /// Selecciona los conectores que tocan a los nodos seleccionados (la unión con su padre, las de sus
    /// hijos y sus conexiones libres), en lugar de los nodos. Así se llega a un conector con el teclado.
    /// Solo cuenta los que se ven: los de las ramas plegadas no.
    /// </summary>
    /// <returns><see langword="true"/> si ha seleccionado alguno.</returns>
    public bool SelectConnectorsOfSelection()
    {
        var ids = ConnectorsOfSelection();
        if (ids.Count == 0)
        {
            return false;
        }

        CancelEdit();
        _selection.Clear();
        _groupSelection.Clear();
        _primaryId = null;
        _connectorSelection.Clear();
        _connectorSelection.UnionWith(ids);
        OnSelectionChanged();
        return true;
    }

    private List<Guid> ConnectorsOfSelection() =>
    [
        .. Map.Connectors
            .Where(c => (_selection.Contains(c.SourceId) || _selection.Contains(c.TargetId)) && !Map.IsHidden(c.SourceId) && !Map.IsHidden(c.TargetId))
            .Select(c => c.Id),
    ];

    /// <summary>Añade el conector a la selección o lo quita si ya estaba (Ctrl+clic). Deselecciona los nodos.</summary>
    /// <param name="connectorId">Id del conector.</param>
    public void ToggleConnectorSelection(Guid connectorId)
    {
        if (Map.FindConnector(connectorId) is null)
        {
            return;
        }

        CancelEdit();
        _selection.Clear();
        _groupSelection.Clear();
        _primaryId = null;
        if (!_connectorSelection.Remove(connectorId))
        {
            _connectorSelection.Add(connectorId);
        }

        OnSelectionChanged();
    }

    /// <summary>Selecciona el conector y pide a la vista que lleve el foco a su etiqueta (doble clic).</summary>
    /// <param name="connectorId">Id del conector.</param>
    public void BeginConnectorLabelEdit(Guid connectorId)
    {
        if (Map.FindConnector(connectorId) is null)
        {
            return;
        }

        SelectConnectorOnly(connectorId);
        ConnectorLabelEditRequested?.Invoke(this, EventArgs.Empty);
    }

    // ───────────────────────────── Cambios del mapa ─────────────────────────────

    /// <summary>
    /// Mueve los nodos indicados y sus descendientes como un único paso de deshacer.
    /// </summary>
    /// <remarks>
    /// En la disposición libre se quedan donde se sueltan. En una automática, los que cuelgan de una
    /// rama automática cambian de lugar entre sus hermanos según dónde se sueltan y el mapa se recoloca
    /// (véase <see cref="HasAutomaticLayout"/>).
    /// </remarks>
    /// <param name="nodeIds">Nodos arrastrados.</param>
    /// <param name="dx">Desplazamiento horizontal en unidades del lienzo.</param>
    /// <param name="dy">Desplazamiento vertical en unidades del lienzo.</param>
    public void MoveNodes(IEnumerable<Guid> nodeIds, double dx, double dy)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        var ids = nodeIds.Where(Map.ContainsNode).ToList();
        if (ids.Count == 0 || (dx == 0 && dy == 0))
        {
            return;
        }

        var move = MoveNodesCommand.WithDescendantsAndConnectors(Map, ids, dx, dy);
        if (HasAutomaticLayout)
        {
            MoveNodesWithAutomaticLayout(ids, move);
        }
        else
        {
            History.Execute(move);
        }
    }

    /// <summary>
    /// Indica si los nodos se pueden reconectar a <paramref name="newParentId"/>: alguno cambia de
    /// padre y ninguno es el nuevo padre ni un antepasado suyo (se crearía un ciclo).
    /// </summary>
    /// <param name="nodeIds">Nodos que se reconectan (se ignoran el central y los descendientes de otros de la lista).</param>
    /// <param name="newParentId">Nuevo padre.</param>
    public bool CanReparent(IEnumerable<Guid> nodeIds, Guid newParentId)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        if (!Map.ContainsNode(newParentId))
        {
            return false;
        }

        var topLevel = DeleteNodesCommand.TopLevel(Map, nodeIds.Where(Map.ContainsNode));
        return topLevel.Count > 0
            && topLevel.All(id => Map.CanReparent(id, newParentId))
            && topLevel.Any(id => Map.GetNode(id).ParentId != newParentId);
    }

    /// <summary>
    /// Reconecta los nodos (con sus subárboles) a un nuevo padre y los coloca junto a él, como un
    /// único paso de deshacer. No hace nada si la reconexión no es posible.
    /// </summary>
    /// <param name="nodeIds">Nodos que se reconectan.</param>
    /// <param name="newParentId">Nuevo padre.</param>
    /// <returns><see langword="true"/> si se ha reconectado algún nodo.</returns>
    public bool Reparent(IEnumerable<Guid> nodeIds, Guid newParentId)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        var ids = nodeIds.ToList();
        if (!CanReparent(ids, newParentId))
        {
            return false;
        }

        CancelEdit();
        var moving = DeleteNodesCommand.TopLevel(Map, ids.Where(Map.ContainsNode))
            .Where(id => Map.GetNode(id).ParentId != newParentId)
            .ToList();
        using var transaction = History.BeginTransaction(moving.Count == 1 ? "Reconectar nodo" : "Reconectar nodos");
        ExpandIfCollapsed(newParentId);
        foreach (var id in moving)
        {
            // Se calcula antes de reconectar: así el nodo se coloca debajo de los hijos que ya tiene el nuevo padre.
            var node = Map.GetNode(id);
            var target = NewNodePlacement.ForChild(Map, newParentId, SizeOf(node), SizeOf);
            Execute(new ReparentNodeCommand(Map, id, newParentId));
            var (dx, dy) = (target.X - node.Position.X, target.Y - node.Position.Y);
            if (dx != 0 || dy != 0)
            {
                Execute(MoveNodesCommand.WithDescendantsAndConnectors(Map, [id], dx, dy));
            }
        }

        Relayout(balance: false);
        transaction.Commit();
        return true;
    }

    /// <summary>Termina «Reconectar a…» con el nodo elegido como nuevo padre.</summary>
    /// <param name="newParentId">Nodo en el que se ha hecho clic.</param>
    /// <returns><see langword="true"/> si se ha reconectado; si el nodo no es válido, se sigue esperando.</returns>
    public bool CompleteReparentPick(Guid newParentId)
    {
        if (_reparentPending is not { } pending || !CanReparent(pending, newParentId))
        {
            return false;
        }

        CancelReparentPick();
        return Reparent(pending, newParentId);
    }

    /// <summary>Cancela «Reconectar a…».</summary>
    public void CancelReparentPick()
    {
        if (_reparentPending is null)
        {
            return;
        }

        _reparentPending = null;
        OnPropertyChanged(nameof(IsPickingParent));
        OnPropertyChanged(nameof(StatusHint));
    }

    /// <summary>
    /// Indica si se puede crear una conexión libre entre dos nodos: existen, son distintos y no
    /// están ya conectados de forma libre.
    /// </summary>
    /// <param name="sourceId">Nodo de origen.</param>
    /// <param name="targetId">Nodo de destino.</param>
    public bool CanConnect(Guid sourceId, Guid targetId) =>
        sourceId != targetId
        && Map.ContainsNode(sourceId)
        && Map.ContainsNode(targetId)
        && !AddFreeConnectorCommand.Exists(Map, sourceId, targetId);

    /// <summary>Crea una conexión libre entre dos nodos, si es posible.</summary>
    /// <param name="sourceId">Nodo de origen.</param>
    /// <param name="targetId">Nodo de destino.</param>
    /// <returns><see langword="true"/> si se ha creado.</returns>
    public bool Connect(Guid sourceId, Guid targetId)
    {
        if (!CanConnect(sourceId, targetId))
        {
            return false;
        }

        CancelEdit();
        Execute(new AddFreeConnectorCommand(Map, sourceId, targetId));
        return true;
    }

    /// <summary>
    /// Cambia los puntos de control de un conector (al arrastrarlos en el lienzo), si cambian.
    /// </summary>
    /// <param name="connectorId">Conector.</param>
    /// <param name="controlPoints">Puntos nuevos.</param>
    /// <returns><see langword="true"/> si ha cambiado.</returns>
    public bool SetControlPoints(Guid connectorId, IReadOnlyList<Point2D> controlPoints)
    {
        ArgumentNullException.ThrowIfNull(controlPoints);
        if (!SetConnectorControlPointsCommand.WouldChange(Map, connectorId, controlPoints)
            || controlPoints.Any(p => !double.IsFinite(p.X) || !double.IsFinite(p.Y)))
        {
            return false;
        }

        CancelEdit();
        Execute(new SetConnectorControlPointsCommand(Map, connectorId, controlPoints));
        return true;
    }

    /// <summary>Empieza a editar el texto de un nodo.</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public void BeginEdit(Guid nodeId)
    {
        if (!Map.ContainsNode(nodeId))
        {
            return;
        }

        SelectOnly(nodeId);
        EditingNodeId = nodeId;
    }

    /// <summary>
    /// Termina la edición y aplica el texto, si ha cambiado. Un texto vacío o solo con espacios no
    /// se aplica (el nodo conserva el que tenía), salvo en un nodo con imagen o icono, que puede
    /// quedarse sin texto.
    /// </summary>
    /// <param name="text">Texto escrito.</param>
    public void CommitEdit(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (EditingNodeId is not Guid id)
        {
            return;
        }

        EditingNodeId = null;
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        if (Map.TryGetNode(id, out var node) && node.Text != normalized
            && (normalized.Length > 0 || node.Image is not null || node.Icon is not null))
        {
            Execute(new SetNodeTextCommand(Map, id, normalized));
        }
    }

    /// <summary>Termina la edición sin cambiar el texto.</summary>
    public void CancelEdit() => EditingNodeId = null;

    /// <summary>Guarda el documento en el archivo indicado.</summary>
    /// <param name="path">Ruta.</param>
    /// <exception cref="IOException">Si no se puede escribir.</exception>
    /// <exception cref="UnauthorizedAccessException">Si no hay permiso.</exception>
    public void SaveTo(string path)
    {
        TmmFile.Save(new TmmDocument(Map, AssetsToSave()), path);
        FilePath = Path.GetFullPath(path);
        History.MarkSaved();
    }

    /// <summary>
    /// Pliega la rama del nodo o, si está plegada, la despliega (por ejemplo, al pulsar su indicador).
    /// </summary>
    /// <param name="nodeId">Nodo.</param>
    /// <returns><see langword="true"/> si ha cambiado.</returns>
    public bool ToggleFold(Guid nodeId)
    {
        if (SetCollapsedCommand.ToggleTarget(Map, [nodeId]) is not bool collapse)
        {
            return false;
        }

        CancelEdit();
        Execute(new SetCollapsedCommand(Map, [nodeId], collapse));
        return true;
    }

    private void ToggleFoldSelection()
    {
        if (SetCollapsedCommand.ToggleTarget(Map, _selection) is not bool collapse)
        {
            return;
        }

        CancelEdit();
        CancelReparentPick();
        Execute(new SetCollapsedCommand(Map, [.. _selection], collapse));
    }

    private void ExpandIfCollapsed(Guid nodeId)
    {
        if (SetCollapsedCommand.WouldChange(Map, [nodeId], collapsed: false))
        {
            Execute(new SetCollapsedCommand(Map, [nodeId], collapsed: false));
        }
    }

    private void DuplicateSelection()
    {
        CancelEdit();
        CancelReparentPick();
        var topLevel = DeleteNodesCommand.TopLevel(Map, _selection);
        if (topLevel.Count == 0)
        {
            return;
        }

        // Cada copia se coloca justo debajo del subárbol de su original.
        var command = new DuplicateNodesCommand(Map, topLevel, id =>
        {
            var node = Map.GetNode(id);
            var bottom = Map.GetDescendants(id).Append(node).Max(n => n.Position.Y + SizeOf(n).Height);
            return (0, bottom - node.Position.Y + NewNodePlacement.VerticalGap);
        });
        Execute(command);
        SetSelection(command.Copies.Select(c => c.Id), additive: false);
        if (PrimarySelectionId is Guid primary)
        {
            BringIntoViewRequested?.Invoke(this, primary);
        }
    }

    private void Navigate(NavigationDirection direction)
    {
        CancelEdit();
        if (PrimarySelectionId is not Guid from || !Map.ContainsNode(from))
        {
            // Sin selección, las flechas empiezan por el nodo central.
            SelectOnly(Map.Root.Id);
            BringIntoViewRequested?.Invoke(this, Map.Root.Id);
            return;
        }

        if (NodeNavigation.Find(Map, from, direction, SizeOf) is Guid target)
        {
            SelectOnly(target);
            BringIntoViewRequested?.Invoke(this, target);
        }
    }

    private void DeleteSelection()
    {
        CancelEdit();
        CancelReparentPick();
        if (_connectorSelection.Count > 0)
        {
            if (DeleteFreeConnectorsCommand.CanDelete(Map, _connectorSelection))
            {
                Execute(new DeleteFreeConnectorsCommand(Map, [.. _connectorSelection]));
            }

            return;
        }

        var topLevel = DeleteNodesCommand.TopLevel(Map, _selection);
        if (topLevel.Count == 0)
        {
            return;
        }

        var count = DeleteNodesCommand.CountAffected(Map, topLevel);
        if (count > DeleteConfirmationThreshold
            && !_dialogs.Confirm($"Se van a borrar {count} nodos (los seleccionados y todos sus descendientes).\n\n¿Quiere continuar? Podrá deshacerlo con Edición > Deshacer."))
        {
            return;
        }

        // Tras borrar queda seleccionado el padre del nodo principal, para seguir trabajando con el teclado.
        var focusId = PrimarySelectionId is Guid primary && topLevel.Contains(primary) ? primary : topLevel[0];
        var parentId = Map.GetNode(focusId).ParentId;
        Execute(new DeleteNodesCommand(Map, topLevel));
        if (parentId is Guid p && Map.ContainsNode(p))
        {
            SelectOnly(p);
        }
    }

    private void BeginReparentPick()
    {
        CancelEdit();
        var topLevel = DeleteNodesCommand.TopLevel(Map, _selection);
        if (topLevel.Count == 0)
        {
            return;
        }

        _reparentPending = topLevel;
        OnPropertyChanged(nameof(IsPickingParent));
        OnPropertyChanged(nameof(StatusHint));
    }

    /// <summary>
    /// Abre el editor de tipos de nodo y aplica los cambios aceptados como un único paso de deshacer.
    /// </summary>
    /// <param name="options">Formas y fuentes disponibles.</param>
    public void EditNodeTypes(StyleOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        CancelEdit();
        CancelReparentPick();
        var editor = new NodeTypesViewModel(Map, options, _dialogs, SelectedNodeTypeId);
        if (_dialogs.ShowNodeTypes(editor) && editor.BuildCommand() is { } command)
        {
            Execute(command);
        }
    }

    /// <summary>
    /// Abre el editor de tipos de conector y aplica los cambios aceptados como un único paso de deshacer.
    /// </summary>
    /// <param name="options">Fuentes disponibles.</param>
    public void EditConnectorTypes(StyleOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        CancelEdit();
        CancelReparentPick();
        var editor = new ConnectorTypesViewModel(Map, options, _dialogs, SelectedConnectorTypeId);
        if (_dialogs.ShowConnectorTypes(editor) && editor.BuildCommand() is { } command)
        {
            Execute(command);
        }
    }

    /// <summary>Abre la configuración general y aplica los cambios aceptados (se pueden deshacer).</summary>
    public void EditGeneralSettings()
    {
        CancelEdit();
        CancelReparentPick();
        var editor = new GeneralSettingsViewModel(Map.Settings, _dialogs);
        if (_dialogs.ShowGeneralSettings(editor) && editor.ToSettings() is var settings && settings != Map.Settings)
        {
            Execute(new SetGeneralSettingsCommand(Map, settings));
        }
    }

    /// <summary>
    /// Aplica una biblioteca de estilos al mapa en un único paso de deshacer (véase
    /// <see cref="ApplyStyleLibraryCommand"/>: los tipos se emparejan por nombre).
    /// </summary>
    /// <param name="library">Biblioteca.</param>
    /// <returns>El comando aplicado, o <see langword="null"/> si el mapa ya tenía ese estilo.</returns>
    public ApplyStyleLibraryCommand? ApplyStyleLibrary(StyleLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        CancelEdit();
        CancelReparentPick();
        var command = new ApplyStyleLibraryCommand(Map, library);
        if (!command.HasChanges)
        {
            return null;
        }

        Execute(command);
        return command;
    }

    /// <summary>
    /// Cambia los cambios locales de estilo de los nodos seleccionados (un paso de deshacer). No hace
    /// nada si no hay nodos seleccionados o si ninguno cambiaría.
    /// </summary>
    /// <param name="change">Calcula los cambios locales nuevos de un nodo a partir de los actuales.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <returns><see langword="true"/> si se ha cambiado algo.</returns>
    public bool ApplyNodeStyleOverride(Func<NodeStyleOverride?, NodeStyleOverride?> change, string description)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!SetNodeStyleOverrideCommand.WouldChange(Map, _selection, change))
        {
            return false;
        }

        CancelEdit();
        Execute(new SetNodeStyleOverrideCommand(Map, [.. _selection], change, description));
        return true;
    }

    /// <summary>
    /// Cambia los cambios locales de estilo de los conectores seleccionados (un paso de deshacer). No
    /// hace nada si no hay conectores seleccionados o si ninguno cambiaría.
    /// </summary>
    /// <param name="change">Calcula los cambios locales nuevos de un conector a partir de los actuales.</param>
    /// <param name="description">Descripción para el menú Deshacer.</param>
    /// <returns><see langword="true"/> si se ha cambiado algo.</returns>
    public bool ApplyConnectorStyleOverride(Func<ConnectorStyleOverride?, ConnectorStyleOverride?> change, string description)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!SetConnectorStyleOverrideCommand.WouldChange(Map, _connectorSelection, change))
        {
            return false;
        }

        CancelEdit();
        Execute(new SetConnectorStyleOverrideCommand(Map, [.. _connectorSelection], change, description));
        return true;
    }

    /// <summary>Indica si alguno de los nodos o conectores seleccionados tiene cambios locales de estilo.</summary>
    public bool SelectionHasStyleOverrides =>
        _selection.Any(id => Map.TryGetNode(id, out var node) && node.StyleOverride is not null)
        || _connectorSelection.Any(id => Map.FindConnector(id)?.StyleOverride is not null);

    private void ClearStyleOverrides()
    {
        if (_selection.Count > 0)
        {
            ApplyNodeStyleOverride(_ => null, "Quitar los cambios de formato");
        }
        else
        {
            ApplyConnectorStyleOverride(_ => null, "Quitar los cambios de formato");
        }
    }

    private void ApplyNodeType(string nodeTypeId)
    {
        if (Map.Palette.FindNodeType(nodeTypeId) is not null && SetNodeTypeCommand.WouldChange(Map, _selection, nodeTypeId))
        {
            CancelEdit();
            Execute(new SetNodeTypeCommand(Map, [.. _selection], nodeTypeId));
        }
    }

    private void ApplyConnectorType(string connectorTypeId)
    {
        var targets = ConnectorTargetIds;
        if (SetConnectorTypeCommand.WouldChange(Map, targets, connectorTypeId))
        {
            CancelEdit();
            Execute(new SetConnectorTypeCommand(Map, targets, connectorTypeId));
        }
    }

    private void ResetConnectorRoute()
    {
        var commands = _connectorSelection
            .Where(id => Map.FindConnector(id) is { ControlPoints.Count: > 0 })
            .Select(id => (IUndoableCommand)new SetConnectorControlPointsCommand(Map, id, []))
            .ToList();
        if (commands.Count == 0)
        {
            return;
        }

        CancelEdit();
        Execute(commands.Count == 1 ? commands[0] : new CompositeCommand("Restablecer el recorrido de los conectores", commands));
    }

    private void RefreshConnectorTypeChoices()
    {
        var choices = Map.Palette.ConnectorTypes.Select(t => new Option<string>(t.Id, t.Name)).ToList();
        if (!choices.SequenceEqual(ConnectorTypeChoices))
        {
            ConnectorTypeChoices = choices;
        }
    }

    private void RefreshNodeTypeChoices()
    {
        var choices = Map.Palette.NodeTypes.Select(t => new Option<string>(t.Id, t.Name)).ToList();
        if (!choices.SequenceEqual(NodeTypeChoices))
        {
            NodeTypeChoices = choices;
        }
    }

    private void OnSelectionTypeChanged()
    {
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(SelectedNodeTypeId));
        OnPropertyChanged(nameof(SelectionTypeHint));
        OnPropertyChanged(nameof(HasConnectorSelection));
        OnPropertyChanged(nameof(HasConnectorTarget));
        OnPropertyChanged(nameof(SelectedConnectorTypeId));
        OnPropertyChanged(nameof(ConnectorTypeCaption));
        OnPropertyChanged(nameof(ConnectorTypeHint));
        OnPropertyChanged(nameof(ConnectorLabel));
        OnGroupSelectionChanged();
    }

    private void SetKind(NodeKind kind)
    {
        if (SetNodeKindCommand.WouldChange(Map, _selection, kind))
        {
            CancelEdit();
            Execute(new SetNodeKindCommand(Map, [.. _selection], kind));
        }
    }

    private void Undo()
    {
        CancelEdit();
        CancelReparentPick();
        if (History.CanUndo)
        {
            History.Undo();
        }
    }

    private void Redo()
    {
        CancelEdit();
        CancelReparentPick();
        if (History.CanRedo)
        {
            History.Redo();
        }
    }

    private void AddChild()
    {
        if (PrimarySelectionId is Guid parentId)
        {
            CreateNode(parentId, index: null);
        }
    }

    private void AddSibling()
    {
        if (PrimarySelectionId is not Guid id || !Map.TryGetNode(id, out var node))
        {
            return;
        }

        if (node.ParentId is not Guid parentId)
        {
            // El central no tiene hermanos: Enter sobre él crea un hijo.
            CreateNode(node.Id, index: null);
            return;
        }

        var siblings = Map.GetChildren(parentId);
        var index = 0;
        while (index < siblings.Count && siblings[index].Id != id)
        {
            index++;
        }

        CreateNode(parentId, index + 1, besideId: id);
    }

    private Size2D SizeOf(Node node) => _measurer.SizeOf(Map, node);

    private void CreateNode(Guid parentId, int? index, Guid? besideId = null)
    {
        CancelEdit();
        var size = _measurer.SizeOfNewNode(Map, NewNodeText, Map.GetDefaultNodeTypeId(parentId, NodeKind.Standard));
        var position = NewNodePlacement.ForChild(Map, parentId, size, SizeOf, NewChildSide(parentId, besideId));
        var command = new AddChildNodeCommand(Map, parentId, NewNodeText, position, index);

        // Un hijo de una rama plegada no se vería: se despliega en el mismo paso de deshacer.
        using var transaction = History.BeginTransaction(command.Description);
        ExpandIfCollapsed(parentId);
        Execute(command);
        Relayout(balance: false);
        transaction.Commit();

        BeginEdit(command.CreatedNode!.Id);
        BringIntoViewRequested?.Invoke(this, command.CreatedNode.Id);
    }

    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        // Lo que se deshizo puede haber quitado nodos seleccionados, y al plegar una rama sus nodos dejan de verse.
        var removed = _selection.RemoveWhere(id => !Map.ContainsNode(id) || Map.IsHidden(id));
        removed += _connectorSelection.RemoveWhere(id => Map.FindConnector(id) is not { } c || Map.IsHidden(c.SourceId) || Map.IsHidden(c.TargetId));
        removed += PruneGroupSelection();
        if (_primaryId is Guid p && !_selection.Contains(p))
        {
            _primaryId = _selection.Count > 0 ? _selection.Last() : null;
        }

        if (EditingNodeId is Guid editing && (!Map.ContainsNode(editing) || Map.IsHidden(editing)))
        {
            EditingNodeId = null;
        }

        OnPropertyChanged(nameof(IsModified));
        OnPropertyChanged(nameof(NodeCount));
        OnPropertyChanged(nameof(UndoHeader));
        OnPropertyChanged(nameof(RedoHeader));
        OnPropertyChanged(nameof(Theme));
        RefreshNodeTypeChoices();
        RefreshConnectorTypeChoices();
        RefreshGroupTypeChoices();
        RefreshLayoutChoices();
        OnSelectionTypeChanged();
        MapChanged?.Invoke(this, EventArgs.Empty);
        if (removed > 0)
        {
            OnSelectionChanged();
        }

        RelayCommand.RaiseCanExecuteChanged();
    }

    private void OnSelectionChanged()
    {
        OnPropertyChanged(nameof(SelectionCount));
        OnPropertyChanged(nameof(ConnectorSelectionCount));
        OnPropertyChanged(nameof(PrimarySelectionId));
        OnSelectionTypeChanged();
        RefreshLayoutChoices();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        RelayCommand.RaiseCanExecuteChanged();
    }
}
