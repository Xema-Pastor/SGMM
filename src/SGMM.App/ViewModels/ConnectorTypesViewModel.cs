using System.Collections.ObjectModel;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Editor de tipos de conector (Formato &gt; Tipos de conector): lista de tipos, sus propiedades y una
/// vista previa. Trabaja sobre copias: al aceptar, <see cref="BuildCommand"/> devuelve todos los cambios
/// como un único paso de deshacer.
/// </summary>
public sealed class ConnectorTypesViewModel : ObservableObject
{
    private readonly MindMap _map;
    private readonly IDialogService _dialogs;
    private readonly List<ConnectorTypeEditorItem> _removed = [];
    private ConnectorTypeEditorItem? _selectedType;
    private string _previewLabel = "Etiqueta";

    /// <summary>Crea el editor con los tipos del mapa.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="options">Fuentes disponibles.</param>
    /// <param name="dialogs">Diálogos.</param>
    /// <param name="selectedTypeId">Tipo que aparece seleccionado al abrir; si no se indica, el primero.</param>
    public ConnectorTypesViewModel(MindMap map, StyleOptions options, IDialogService dialogs, string? selectedTypeId = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dialogs);
        _map = map;
        _dialogs = dialogs;
        foreach (var connectorType in map.Palette.ConnectorTypes)
        {
            Types.Add(new ConnectorTypeEditorItem(connectorType, connectorType, map.CountConnectorsOfType(connectorType.Id), dialogs));
        }

        FontFamilies =
        [
            .. options.FontFamilies
                .Union(map.Palette.ConnectorTypes.Select(t => t.LabelFontFamily), StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.CurrentCultureIgnoreCase),
        ];
        _selectedType = Types.FirstOrDefault(t => t.Id == selectedTypeId) ?? Types.FirstOrDefault();
        PreviewNodeStyle = map.Palette.FindNodeType(BuiltInStyleIds.SecondaryNode) ?? StylePalette.DefaultNodeTypes[2];

        AddCommand = new RelayCommand(Add);
        DuplicateCommand = new RelayCommand(Duplicate, () => SelectedType is not null);
        DeleteCommand = new RelayCommand(Delete, () => SelectedType is { IsBuiltIn: false });
        ResetCommand = new RelayCommand(Reset, () => SelectedType is { IsBuiltIn: true });
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true));
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    /// <summary>Pide a la vista que se cierre: <see langword="true"/> si se acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Tipos del mapa (con los creados en el editor y sin los borrados).</summary>
    public ObservableCollection<ConnectorTypeEditorItem> Types { get; } = [];

    /// <summary>Fuentes para la etiqueta.</summary>
    public IReadOnlyList<string> FontFamilies { get; }

    /// <summary>Recorridos.</summary>
    public static IReadOnlyList<Option<ConnectorRouting>> Routings => StyleOptions.Routings;

    /// <summary>Patrones del trazo.</summary>
    public static IReadOnlyList<Option<LineStyle>> LineStyles => StyleOptions.BorderStyles;

    /// <summary>Terminaciones.</summary>
    public static IReadOnlyList<Option<LineCap>> LineCaps => StyleOptions.LineCaps;

    /// <summary>Tipo cuyas propiedades se editan.</summary>
    public ConnectorTypeEditorItem? SelectedType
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

    /// <summary>Aspecto de los dos nodos de la vista previa (el tipo «Secundario» del mapa).</summary>
    public NodeType PreviewNodeStyle { get; }

    /// <summary>Etiqueta de la vista previa.</summary>
    public string PreviewLabel
    {
        get => _previewLabel;
        set => SetProperty(ref _previewLabel, value ?? string.Empty);
    }

    /// <summary>Crea un tipo nuevo con el aspecto de «Relación».</summary>
    public RelayCommand AddCommand { get; }

    /// <summary>Crea una copia del tipo seleccionado.</summary>
    public RelayCommand DuplicateCommand { get; }

    /// <summary>Borra el tipo seleccionado (no los integrados). Sus conectores pasan a los integrados.</summary>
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
            commands.Add(new UpdateConnectorTypeCommand(_map, item.ToConnectorType()));
        }

        foreach (var item in Types.Where(t => t.IsNew))
        {
            commands.Add(new AddConnectorTypeCommand(_map, item.ToConnectorType()));
        }

        foreach (var item in _removed)
        {
            commands.Add(new RemoveConnectorTypeCommand(_map, item.Id));
        }

        return commands.Count switch
        {
            0 => null,
            1 => commands[0],
            _ => new CompositeCommand("Modificar los tipos de conector", commands),
        };
    }

    private void Add()
    {
        var template = Types.FirstOrDefault(t => t.Id == BuiltInStyleIds.FreeConnector)?.ToConnectorType()
            ?? StylePalette.DefaultConnectorTypes.First(t => t.Id == BuiltInStyleIds.FreeConnector);
        AddItem(template with { Id = NewId(), Name = UniqueName("Tipo nuevo") });
    }

    private void Duplicate()
    {
        if (SelectedType is not { } source)
        {
            return;
        }

        var copy = source.ToConnectorType();
        AddItem(copy with { Id = NewId(), Name = UniqueName($"{copy.Name} (copia)") });
    }

    private void AddItem(ConnectorType connectorType)
    {
        var item = new ConnectorTypeEditorItem(connectorType, original: null, usageCount: 0, _dialogs);
        Types.Add(item);
        SelectedType = item;
    }

    private void Delete()
    {
        if (SelectedType is not { IsBuiltIn: false } item)
        {
            return;
        }

        if (item.UsageCount > 0)
        {
            var hierarchical = Types.First(t => t.Id == BuiltInStyleIds.HierarchicalConnector).Name;
            var free = Types.First(t => t.Id == BuiltInStyleIds.FreeConnector).Name;
            var connectors = item.UsageCount == 1 ? "1 conector usa" : $"{item.UsageCount} conectores usan";
            if (!_dialogs.Confirm($"{connectors} el tipo «{item.Name}». Si lo borra, las ramas pasarán a ser del tipo «{hierarchical}» y las conexiones libres, del tipo «{free}».\n\n¿Quiere borrarlo?"))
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
            && StylePalette.DefaultConnectorTypes.FirstOrDefault(t => t.Id == item.Id) is { } defaults)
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
            id = $"conector.{Guid.NewGuid():N}"[..21];
        }
        while (Types.Any(t => t.Id == id) || _removed.Any(t => t.Id == id) || _map.Palette.FindConnectorType(id) is not null);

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
}
