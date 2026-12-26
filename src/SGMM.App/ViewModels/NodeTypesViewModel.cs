using System.Collections.ObjectModel;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Editor de tipos de nodo (Formato &gt; Tipos de nodo): lista de tipos, sus propiedades y una vista
/// previa. Trabaja sobre copias: al aceptar, <see cref="BuildCommand"/> devuelve todos los cambios como
/// un único paso de deshacer.
/// </summary>
public sealed class NodeTypesViewModel : ObservableObject
{
    /// <summary>Tipo al que pasan los nodos de un tipo borrado.</summary>
    public const string ReplacementTypeId = BuiltInStyleIds.SecondaryNode;

    private readonly MindMap _map;
    private readonly IDialogService _dialogs;
    private readonly List<NodeTypeEditorItem> _removed = [];
    private NodeTypeEditorItem? _selectedType;
    private string _previewText = "Texto de ejemplo";

    /// <summary>Crea el editor con los tipos del mapa.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="options">Formas y fuentes disponibles.</param>
    /// <param name="dialogs">Diálogos.</param>
    /// <param name="selectedTypeId">Tipo que aparece seleccionado al abrir; si no se indica, el primero.</param>
    public NodeTypesViewModel(MindMap map, StyleOptions options, IDialogService dialogs, string? selectedTypeId = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dialogs);
        _map = map;
        _dialogs = dialogs;
        Options = options;
        foreach (var nodeType in map.Palette.NodeTypes)
        {
            Types.Add(new NodeTypeEditorItem(nodeType, nodeType, map.CountNodesOfType(nodeType.Id), dialogs));
        }

        Shapes = WithUnknownShapes(options, map.Palette.NodeTypes);
        FontFamilies = [.. options.FontFamilies.Union(map.Palette.NodeTypes.Select(t => t.FontFamily), StringComparer.OrdinalIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase)];
        _selectedType = Types.FirstOrDefault(t => t.Id == selectedTypeId) ?? Types.FirstOrDefault();

        AddCommand = new RelayCommand(Add);
        DuplicateCommand = new RelayCommand(Duplicate, () => SelectedType is not null);
        DeleteCommand = new RelayCommand(Delete, () => SelectedType is { IsBuiltIn: false });
        ResetCommand = new RelayCommand(Reset, () => SelectedType is { IsBuiltIn: true });
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true));
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    /// <summary>Pide a la vista que se cierre: <see langword="true"/> si se acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Formas y fuentes disponibles.</summary>
    public StyleOptions Options { get; }

    /// <summary>Tipos del mapa (con los creados en el editor y sin los borrados).</summary>
    public ObservableCollection<NodeTypeEditorItem> Types { get; } = [];

    /// <summary>Formas para la lista (las registradas y las que usen los tipos aunque no estén registradas).</summary>
    public IReadOnlyList<Option<string>> Shapes { get; }

    /// <summary>Fuentes para la lista.</summary>
    public IReadOnlyList<string> FontFamilies { get; }

    /// <summary>Estilos de relleno.</summary>
    public static IReadOnlyList<Option<FillStyle>> FillStyles => StyleOptions.FillStyles;

    /// <summary>Estilos de borde.</summary>
    public static IReadOnlyList<Option<LineStyle>> BorderStyles => StyleOptions.BorderStyles;

    /// <summary>Alineaciones del texto.</summary>
    public static IReadOnlyList<Option<TextAlign>> TextAlignments => StyleOptions.TextAlignments;

    /// <summary>Tipo cuyas propiedades se editan.</summary>
    public NodeTypeEditorItem? SelectedType
    {
        get => _selectedType;
        set
        {
            if (SetProperty(ref _selectedType, value))
            {
                OnPropertyChanged(nameof(HasSelection));
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Indica si hay un tipo seleccionado.</summary>
    public bool HasSelection => SelectedType is not null;

    /// <summary>Fondo del lienzo del mapa, para la vista previa.</summary>
    public ColorRgba CanvasBackground => _map.Settings.Background;

    /// <summary>Texto de la vista previa.</summary>
    public string PreviewText
    {
        get => _previewText;
        set => SetProperty(ref _previewText, value ?? string.Empty);
    }

    /// <summary>Crea un tipo nuevo con el aspecto de «Secundario».</summary>
    public RelayCommand AddCommand { get; }

    /// <summary>Crea una copia del tipo seleccionado.</summary>
    public RelayCommand DuplicateCommand { get; }

    /// <summary>Borra el tipo seleccionado (no los integrados). Sus nodos pasan a «Secundario».</summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>Devuelve un tipo integrado a sus valores predeterminados.</summary>
    public RelayCommand ResetCommand { get; }

    /// <summary>Acepta los cambios.</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Descarta los cambios.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Indica si hay algún cambio que aplicar.</summary>
    public bool HasChanges => _removed.Count > 0 || Types.Any(t => t.IsModified);

    /// <summary>
    /// Cambios hechos en el editor como un único comando (modificar, crear y borrar tipos), o
    /// <see langword="null"/> si no hay cambios.
    /// </summary>
    public IUndoableCommand? BuildCommand()
    {
        var commands = new List<IUndoableCommand>();
        foreach (var item in Types.Where(t => !t.IsNew && t.IsModified))
        {
            commands.Add(new UpdateNodeTypeCommand(_map, item.ToNodeType()));
        }

        foreach (var item in Types.Where(t => t.IsNew))
        {
            commands.Add(new AddNodeTypeCommand(_map, item.ToNodeType()));
        }

        foreach (var item in _removed)
        {
            commands.Add(new RemoveNodeTypeCommand(_map, item.Id, ReplacementTypeId));
        }

        return commands.Count switch
        {
            0 => null,
            1 => commands[0],
            _ => new CompositeCommand("Modificar los tipos de nodo", commands),
        };
    }

    private void Add()
    {
        var template = Types.FirstOrDefault(t => t.Id == ReplacementTypeId)?.ToNodeType()
            ?? StylePalette.DefaultNodeTypes.First(t => t.Id == ReplacementTypeId);
        AddItem(template with { Id = NewId(), Name = UniqueName("Tipo nuevo") });
    }

    private void Duplicate()
    {
        if (SelectedType is not { } source)
        {
            return;
        }

        var copy = source.ToNodeType();
        AddItem(copy with { Id = NewId(), Name = UniqueName($"{copy.Name} (copia)") });
    }

    private void AddItem(NodeType nodeType)
    {
        var item = new NodeTypeEditorItem(nodeType, original: null, usageCount: 0, _dialogs);
        Types.Add(item);
        SelectedType = item;
    }

    private void Delete()
    {
        if (SelectedType is not { IsBuiltIn: false } item)
        {
            return;
        }

        var replacement = Types.First(t => t.Id == ReplacementTypeId).Name;
        if (item.UsageCount > 0)
        {
            var nodes = item.UsageCount == 1 ? "1 nodo usa" : $"{item.UsageCount} nodos usan";
            if (!_dialogs.Confirm($"{nodes} el tipo «{item.Name}». Si lo borra, pasarán a ser del tipo «{replacement}».\n\n¿Quiere borrarlo?"))
            {
                return;
            }
        }

        var index = Types.IndexOf(item);
        Types.RemoveAt(index);
        if (!item.IsNew)
        {
            _removed.Add(item);
        }

        SelectedType = Types.Count == 0 ? null : Types[Math.Min(index, Types.Count - 1)];
    }

    private void Reset()
    {
        if (SelectedType is { IsBuiltIn: true } item
            && StylePalette.DefaultNodeTypes.FirstOrDefault(t => t.Id == item.Id) is { } defaults)
        {
            item.CopyStyleFrom(defaults);
            item.Name = defaults.Name;
        }
    }

    private string NewId()
    {
        string id;
        do
        {
            id = $"nodo.{Guid.NewGuid():N}"[..17];
        }
        while (Types.Any(t => t.Id == id) || _removed.Any(t => t.Id == id) || _map.Palette.FindNodeType(id) is not null);

        return id;
    }

    private string UniqueName(string baseName)
    {
        var name = baseName;
        for (var n = 2; Types.Any(t => string.Equals(t.Name.Trim(), name, StringComparison.CurrentCultureIgnoreCase)); n++)
        {
            name = $"{baseName} {n}";
        }

        return name;
    }

    private static IReadOnlyList<Option<string>> WithUnknownShapes(StyleOptions options, IEnumerable<NodeType> types)
    {
        var shapes = options.Shapes.ToList();
        foreach (var shape in types.Select(t => t.Shape).Distinct(StringComparer.Ordinal))
        {
            if (!shapes.Any(s => s.Value == shape))
            {
                // Una forma de una biblioteca que este equipo no tiene: se conserva, y se dibuja como un rectángulo.
                shapes.Add(new Option<string>(shape, $"{shape} (no disponible)"));
            }
        }

        return shapes;
    }
}
