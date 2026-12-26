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
public sealed class DocumentViewModel : ObservableObject
{
    /// <summary>Texto de un nodo recién creado.</summary>
    public const string NewNodeText = "Nuevo nodo";

    /// <summary>Si un borrado afecta a más nodos que estos (contados los descendientes), se pide confirmación.</summary>
    public const int DeleteConfirmationThreshold = 10;

    private readonly INodeMeasurer _measurer;
    private readonly IDialogService _dialogs;
    private readonly HashSet<Guid> _selection = [];
    private readonly IReadOnlyDictionary<string, ReadOnlyMemory<byte>> _assets;
    private string? _filePath;
    private Guid? _primaryId;
    private Guid? _editingNodeId;
    private IReadOnlyList<Guid>? _reparentPending;
    private IReadOnlyList<Option<string>> _nodeTypeChoices = [];

    /// <summary>Crea el documento.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="filePath">Archivo del que se leyó; <see langword="null"/> si es nuevo.</param>
    /// <param name="assets">Adjuntos del archivo, que se conservan al guardar.</param>
    /// <param name="measurer">Medidas de los nodos, para colocar los nuevos.</param>
    /// <param name="dialogs">Diálogos, para pedir confirmación antes de borrar muchos nodos.</param>
    public DocumentViewModel(
        MindMap map,
        string? filePath,
        IReadOnlyDictionary<string, ReadOnlyMemory<byte>>? assets,
        INodeMeasurer measurer,
        IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(measurer);
        ArgumentNullException.ThrowIfNull(dialogs);
        Map = map;
        _filePath = filePath;
        _assets = assets ?? new Dictionary<string, ReadOnlyMemory<byte>>();
        _measurer = measurer;
        _dialogs = dialogs;
        History.Changed += OnHistoryChanged;

        UndoCommand = new RelayCommand(Undo, () => History.CanUndo);
        RedoCommand = new RelayCommand(Redo, () => History.CanRedo);
        AddChildCommand = new RelayCommand(AddChild, () => PrimarySelectionId is not null);
        AddSiblingCommand = new RelayCommand(AddSibling, () => PrimarySelectionId is not null);
        EditTextCommand = new RelayCommand(() => BeginEdit(PrimarySelectionId!.Value), () => PrimarySelectionId is not null);
        SelectAllCommand = new RelayCommand(() => SetSelection(Map.Nodes.Where(n => !Map.IsHidden(n.Id)).Select(n => n.Id), additive: false));
        DeleteCommand = new RelayCommand(DeleteSelection, () => DeleteNodesCommand.TopLevel(Map, _selection).Count > 0);
        DuplicateCommand = new RelayCommand(DuplicateSelection, () => DeleteNodesCommand.TopLevel(Map, _selection).Count > 0);
        ToggleFoldCommand = new RelayCommand(ToggleFoldSelection, () => SetCollapsedCommand.ToggleTarget(Map, _selection) is not null);
        NavigateUpCommand = new RelayCommand(() => Navigate(NavigationDirection.Up));
        NavigateDownCommand = new RelayCommand(() => Navigate(NavigationDirection.Down));
        NavigateLeftCommand = new RelayCommand(() => Navigate(NavigationDirection.Left));
        NavigateRightCommand = new RelayCommand(() => Navigate(NavigationDirection.Right));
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
        RefreshNodeTypeChoices();
    }

    /// <summary>Se lanza cuando cambia el contenido del mapa (también al deshacer y rehacer).</summary>
    public event EventHandler? MapChanged;

    /// <summary>Se lanza cuando cambia la selección.</summary>
    public event EventHandler? SelectionChanged;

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
    public void SelectOnly(Guid nodeId)
    {
        if (_selection.Count == 1 && _selection.Contains(nodeId))
        {
            return;
        }

        _selection.Clear();
        _selection.Add(nodeId);
        _primaryId = nodeId;
        OnSelectionChanged();
    }

    /// <summary>Añade el nodo a la selección o lo quita si ya estaba (Ctrl+clic).</summary>
    /// <param name="nodeId">Id del nodo.</param>
    public void ToggleSelection(Guid nodeId)
    {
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
    public void SetSelection(IEnumerable<Guid> nodeIds, bool additive)
    {
        ArgumentNullException.ThrowIfNull(nodeIds);
        if (!additive)
        {
            _selection.Clear();
            _primaryId = null;
        }

        foreach (var id in nodeIds)
        {
            if (Map.ContainsNode(id) && _selection.Add(id))
            {
                _primaryId = id;
            }
        }

        OnSelectionChanged();
    }

    /// <summary>Vacía la selección.</summary>
    public void ClearSelection()
    {
        if (_selection.Count == 0)
        {
            return;
        }

        _selection.Clear();
        _primaryId = null;
        OnSelectionChanged();
    }

    // ───────────────────────────── Cambios del mapa ─────────────────────────────

    /// <summary>
    /// Mueve los nodos indicados y sus descendientes como un único paso de deshacer.
    /// </summary>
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

        History.Execute(MoveNodesCommand.WithDescendantsAndConnectors(Map, ids, dx, dy));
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
            History.Execute(new ReparentNodeCommand(Map, id, newParentId));
            var (dx, dy) = (target.X - node.Position.X, target.Y - node.Position.Y);
            if (dx != 0 || dy != 0)
            {
                History.Execute(MoveNodesCommand.WithDescendantsAndConnectors(Map, [id], dx, dy));
            }
        }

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
        History.Execute(new AddFreeConnectorCommand(Map, sourceId, targetId));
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
    /// se aplica: el nodo conserva el que tenía.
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
        if (normalized.Length > 0 && Map.TryGetNode(id, out var node) && node.Text != normalized)
        {
            History.Execute(new SetNodeTextCommand(Map, id, normalized));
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
        TmmFile.Save(new TmmDocument(Map, _assets.Select(a => KeyValuePair.Create(a.Key, a.Value.ToArray()))), path);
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
        History.Execute(new SetCollapsedCommand(Map, [nodeId], collapse));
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
        History.Execute(new SetCollapsedCommand(Map, [.. _selection], collapse));
    }

    private void ExpandIfCollapsed(Guid nodeId)
    {
        if (SetCollapsedCommand.WouldChange(Map, [nodeId], collapsed: false))
        {
            History.Execute(new SetCollapsedCommand(Map, [nodeId], collapsed: false));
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
        History.Execute(command);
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
        History.Execute(new DeleteNodesCommand(Map, topLevel));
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
            History.Execute(command);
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
            History.Execute(new SetGeneralSettingsCommand(Map, settings));
        }
    }

    private void ApplyNodeType(string nodeTypeId)
    {
        if (Map.Palette.FindNodeType(nodeTypeId) is not null && SetNodeTypeCommand.WouldChange(Map, _selection, nodeTypeId))
        {
            CancelEdit();
            History.Execute(new SetNodeTypeCommand(Map, [.. _selection], nodeTypeId));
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
    }

    private void SetKind(NodeKind kind)
    {
        if (SetNodeKindCommand.WouldChange(Map, _selection, kind))
        {
            CancelEdit();
            History.Execute(new SetNodeKindCommand(Map, [.. _selection], kind));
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

        CreateNode(parentId, index + 1);
    }

    private Size2D SizeOf(Node node) => _measurer.SizeOf(Map, node);

    private void CreateNode(Guid parentId, int? index)
    {
        CancelEdit();
        var size = _measurer.SizeOfNewNode(Map, NewNodeText, Map.GetDefaultNodeTypeId(parentId, NodeKind.Standard));
        var position = NewNodePlacement.ForChild(Map, parentId, size, SizeOf);
        var command = new AddChildNodeCommand(Map, parentId, NewNodeText, position, index);
        if (Map.GetNode(parentId).IsCollapsed)
        {
            // Un hijo de una rama plegada no se vería: se despliega en el mismo paso de deshacer.
            using var transaction = History.BeginTransaction(command.Description);
            ExpandIfCollapsed(parentId);
            History.Execute(command);
            transaction.Commit();
        }
        else
        {
            History.Execute(command);
        }

        BeginEdit(command.CreatedNode!.Id);
        BringIntoViewRequested?.Invoke(this, command.CreatedNode.Id);
    }

    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        // Lo que se deshizo puede haber quitado nodos seleccionados, y al plegar una rama sus nodos dejan de verse.
        var removed = _selection.RemoveWhere(id => !Map.ContainsNode(id) || Map.IsHidden(id));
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
        OnPropertyChanged(nameof(PrimarySelectionId));
        OnSelectionTypeChanged();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        RelayCommand.RaiseCanExecuteChanged();
    }
}
