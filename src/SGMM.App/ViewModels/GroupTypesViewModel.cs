using System.Collections.ObjectModel;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Commands;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Editor de tipos de grupo (Formato &gt; Tipos de grupo): lista de tipos, sus propiedades y una vista
/// previa. Trabaja sobre copias: al aceptar, <see cref="BuildCommand"/> devuelve todos los cambios como
/// un único paso de deshacer.
/// </summary>
public sealed class GroupTypesViewModel : ObservableObject
{
    /// <summary>Valores del tipo predeterminado, para «Nuevo» y «Restablecer».</summary>
    private static readonly GroupType Defaults = new() { Id = BuiltInStyleIds.DefaultGroup, Name = "Grupo" };

    private readonly MindMap _map;
    private readonly IDialogService _dialogs;
    private readonly List<GroupTypeEditorItem> _removed = [];
    private GroupTypeEditorItem? _selectedType;
    private string _previewTitle = "Título del grupo";

    /// <summary>Crea el editor con los tipos del mapa.</summary>
    /// <param name="map">Mapa.</param>
    /// <param name="options">Fuentes disponibles.</param>
    /// <param name="dialogs">Diálogos.</param>
    /// <param name="selectedTypeId">Tipo que aparece seleccionado al abrir; si no se indica, el primero.</param>
    public GroupTypesViewModel(MindMap map, StyleOptions options, IDialogService dialogs, string? selectedTypeId = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dialogs);
        _map = map;
        _dialogs = dialogs;
        foreach (var groupType in map.Palette.GroupTypes)
        {
            Types.Add(new GroupTypeEditorItem(groupType, groupType, map.Groups.Count(g => g.GroupTypeId == groupType.Id), dialogs));
        }

        FontFamilies =
        [
            .. options.FontFamilies
                .Union(map.Palette.GroupTypes.Select(t => t.TitleFontFamily), StringComparer.OrdinalIgnoreCase)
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
    public ObservableCollection<GroupTypeEditorItem> Types { get; } = [];

    /// <summary>Fuentes para el título.</summary>
    public IReadOnlyList<string> FontFamilies { get; }

    /// <summary>Formas del contorno.</summary>
    public static IReadOnlyList<Option<string>> Shapes { get; } =
    [
        new(ShapeIds.Rectangle, "Rectángulo"),
        new(ShapeIds.RoundedRectangle, "Rectángulo redondeado"),
        new(ShapeIds.Ellipse, "Elipse"),
        new(ShapeIds.Hull, "Envolvente ajustada"),
    ];

    /// <summary>Patrones del borde.</summary>
    public static IReadOnlyList<Option<LineStyle>> LineStyles => StyleOptions.BorderStyles;

    /// <summary>Tipo cuyas propiedades se editan.</summary>
    public GroupTypeEditorItem? SelectedType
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

    /// <summary>Aspecto de los nodos de la vista previa (el tipo «Secundario» del mapa).</summary>
    public NodeType PreviewNodeStyle { get; }

    /// <summary>Título de la vista previa.</summary>
    public string PreviewTitle
    {
        get => _previewTitle;
        set => SetProperty(ref _previewTitle, value ?? string.Empty);
    }

    /// <summary>Crea un tipo nuevo con el aspecto predeterminado.</summary>
    public RelayCommand AddCommand { get; }

    /// <summary>Crea una copia del tipo seleccionado.</summary>
    public RelayCommand DuplicateCommand { get; }

    /// <summary>Borra el tipo seleccionado (no el predeterminado). Sus grupos pasan al predeterminado.</summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>Devuelve el tipo predeterminado a sus valores originales.</summary>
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
            commands.Add(new UpdateGroupTypeCommand(_map, item.ToGroupType()));
        }

        foreach (var item in Types.Where(t => t.IsNew))
        {
            commands.Add(new AddGroupTypeCommand(_map, item.ToGroupType()));
        }

        foreach (var item in _removed)
        {
            commands.Add(new RemoveGroupTypeCommand(_map, item.Id));
        }

        return commands.Count switch
        {
            0 => null,
            1 => commands[0],
            _ => new CompositeCommand("Modificar los tipos de grupo", commands),
        };
    }

    private void Add() => AddItem(Defaults with { Id = NewId(), Name = UniqueName("Tipo nuevo") });

    private void Duplicate()
    {
        if (SelectedType is not { } source)
        {
            return;
        }

        var copy = source.ToGroupType();
        AddItem(copy with { Id = NewId(), Name = UniqueName($"{copy.Name} (copia)") });
    }

    private void AddItem(GroupType groupType)
    {
        var item = new GroupTypeEditorItem(groupType, original: null, usageCount: 0, _dialogs);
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
            var fallback = Types.FirstOrDefault(t => t.IsBuiltIn)?.Name ?? Defaults.Name;
            var groups = item.UsageCount == 1 ? "1 grupo usa" : $"{item.UsageCount} grupos usan";
            if (!_dialogs.Confirm($"{groups} el tipo «{item.Name}». Si lo borra, pasarán a ser del tipo «{fallback}».\n\n¿Quiere borrarlo?"))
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
        if (SelectedType is { IsBuiltIn: true } item)
        {
            item.CopyStyleFrom(Defaults);
            item.Name = Defaults.Name;
        }
    }

    private string NewId()
    {
        string id;
        do
        {
            id = $"grupo.{Guid.NewGuid():N}"[..18];
        }
        while (Types.Any(t => t.Id == id) || _removed.Any(t => t.Id == id) || _map.Palette.FindGroupType(id) is not null);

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
