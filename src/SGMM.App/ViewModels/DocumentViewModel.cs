using System.IO;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Commands;
using SGMM.Core.Model;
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

    private readonly INodeMeasurer _measurer;
    private readonly HashSet<Guid> _selection = [];
    private readonly IReadOnlyDictionary<string, ReadOnlyMemory<byte>> _assets;
    private string? _filePath;
    private Guid? _primaryId;
    private Guid? _editingNodeId;

    /// <summary>Crea el documento.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="filePath">Archivo del que se leyó; <see langword="null"/> si es nuevo.</param>
    /// <param name="assets">Adjuntos del archivo, que se conservan al guardar.</param>
    /// <param name="measurer">Medidas de los nodos, para colocar los nuevos.</param>
    public DocumentViewModel(
        MindMap map,
        string? filePath,
        IReadOnlyDictionary<string, ReadOnlyMemory<byte>>? assets,
        INodeMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(measurer);
        Map = map;
        _filePath = filePath;
        _assets = assets ?? new Dictionary<string, ReadOnlyMemory<byte>>();
        _measurer = measurer;
        History.Changed += OnHistoryChanged;

        UndoCommand = new RelayCommand(Undo, () => History.CanUndo);
        RedoCommand = new RelayCommand(Redo, () => History.CanRedo);
        AddChildCommand = new RelayCommand(AddChild, () => PrimarySelectionId is not null);
        AddSiblingCommand = new RelayCommand(AddSibling, () => PrimarySelectionId is not null);
        EditTextCommand = new RelayCommand(() => BeginEdit(PrimarySelectionId!.Value), () => PrimarySelectionId is not null);
        SelectAllCommand = new RelayCommand(() => SetSelection(Map.Nodes.Select(n => n.Id), additive: false));
    }

    /// <summary>Se lanza cuando cambia el contenido del mapa (también al deshacer y rehacer).</summary>
    public event EventHandler? MapChanged;

    /// <summary>Se lanza cuando cambia la selección.</summary>
    public event EventHandler? SelectionChanged;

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

        History.Execute(MoveNodesCommand.WithDescendants(Map, ids, dx, dy));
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

    private void Undo()
    {
        CancelEdit();
        if (History.CanUndo)
        {
            History.Undo();
        }
    }

    private void Redo()
    {
        CancelEdit();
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

    private void CreateNode(Guid parentId, int? index)
    {
        CancelEdit();
        var size = _measurer.SizeOfStandardNode(NewNodeText);
        var position = NewNodePlacement.ForChild(Map, parentId, size, _measurer.SizeOf);
        var command = new AddChildNodeCommand(Map, parentId, NewNodeText, position, index);
        History.Execute(command);
        BeginEdit(command.CreatedNode!.Id);
    }

    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        // Lo que se deshizo puede haber quitado nodos seleccionados.
        var removed = _selection.RemoveWhere(id => !Map.ContainsNode(id));
        if (_primaryId is Guid p && !Map.ContainsNode(p))
        {
            _primaryId = _selection.Count > 0 ? _selection.Last() : null;
        }

        if (EditingNodeId is Guid editing && !Map.ContainsNode(editing))
        {
            EditingNodeId = null;
        }

        OnPropertyChanged(nameof(IsModified));
        OnPropertyChanged(nameof(NodeCount));
        OnPropertyChanged(nameof(UndoHeader));
        OnPropertyChanged(nameof(RedoHeader));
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
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        RelayCommand.RaiseCanExecuteChanged();
    }
}
