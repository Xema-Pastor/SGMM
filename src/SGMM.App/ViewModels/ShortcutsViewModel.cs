using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.App.Shortcuts;

namespace SGMM.App.ViewModels;

/// <summary>
/// Ventana Ayuda &gt; Atajos de teclado: lista de comandos con buscador y cambio de atajos con
/// detección de conflictos.
/// </summary>
/// <remarks>
/// Se trabaja sobre una copia del mapa de atajos. Al aceptar, la copia pasa al mapa de la aplicación
/// y se guarda en <c>keymap.xml</c>; al cancelar, no cambia nada.
/// </remarks>
public sealed class ShortcutsViewModel : ObservableObject
{
    private readonly KeyMap _live;
    private readonly KeyMap _working;
    private readonly KeyMapStore _store;
    private readonly IDialogService _dialogs;
    private readonly List<ShortcutRowViewModel> _allRows;
    private string _searchText = string.Empty;
    private ShortcutRowViewModel? _selectedRow;
    private KeyChord _captured;
    private string _lastChange = string.Empty;

    /// <summary>Crea el ViewModel.</summary>
    /// <param name="keyMap">Mapa de atajos de la aplicación.</param>
    /// <param name="store">Archivo donde se guarda.</param>
    /// <param name="dialogs">Diálogos, para avisar si no se puede guardar.</param>
    public ShortcutsViewModel(KeyMap keyMap, KeyMapStore store, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(keyMap);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(dialogs);
        _live = keyMap;
        _working = keyMap.Clone();
        _store = store;
        _dialogs = dialogs;
        _allRows = [.. keyMap.Registry.All.Select(d => new ShortcutRowViewModel(d))];
        RefreshRows();
        ApplyFilter();

        AssignCommand = new RelayCommand(() => Assign(replace: true), () => CanAssign);
        AddAlternativeCommand = new RelayCommand(() => Assign(replace: false), () => CanAssign && SelectedRow is { } row && _working.GetChords(row.Id).Count > 0);
        RemoveCommand = new RelayCommand(RemoveShortcuts, () => SelectedRow is { } row && _working.GetChords(row.Id).Count > 0);
        ResetCommand = new RelayCommand(ResetSelected, () => SelectedRow is { } row && _working.IsCustomized(row.Id));
        ResetAllCommand = new RelayCommand(ResetAll, () => _allRows.Exists(r => _working.IsCustomized(r.Id)));
        AcceptCommand = new RelayCommand(Accept);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    /// <summary>Pide a la vista que se cierre: <see langword="true"/> si se han aceptado los cambios.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Comandos que cumplen la búsqueda, en el orden del registro.</summary>
    public ObservableCollection<ShortcutRowViewModel> Rows { get; } = [];

    /// <summary>Texto de búsqueda: nombre, categoría o atajo, sin distinguir mayúsculas ni tildes.</summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                ApplyFilter();
            }
        }
    }

    /// <summary>Comando seleccionado en la lista.</summary>
    public ShortcutRowViewModel? SelectedRow
    {
        get => _selectedRow;
        set
        {
            if (SetProperty(ref _selectedRow, value))
            {
                LastChange = string.Empty;
                OnPropertyChanged(nameof(HasSelection));
                OnPropertyChanged(nameof(SelectionTitle));
                OnPropertyChanged(nameof(SelectionShortcuts));
                OnCaptureChanged();
            }
        }
    }

    /// <summary>Indica si hay un comando seleccionado.</summary>
    public bool HasSelection => SelectedRow is not null;

    /// <summary>Nombre del comando seleccionado, con su categoría.</summary>
    public string SelectionTitle => SelectedRow is { } row ? $"{row.Category} > {row.Name}" : "Seleccione un comando de la lista.";

    /// <summary>Atajos actuales del comando seleccionado.</summary>
    public string SelectionShortcuts => SelectedRow is { } row
        ? (_working.GetChords(row.Id) is { Count: > 0 } chords ? string.Join(", ", chords.Select(c => c.ToDisplayString())) : "(sin atajo)")
        : string.Empty;

    /// <summary>Combinación pulsada en el cuadro «Nuevo atajo».</summary>
    public KeyChord CapturedChord
    {
        get => _captured;
        set
        {
            if (_captured != value)
            {
                _captured = value;
                LastChange = string.Empty;
                OnCaptureChanged();
            }
        }
    }

    /// <summary>Texto del cuadro «Nuevo atajo».</summary>
    public string CapturedText => _captured.Key == System.Windows.Input.Key.None
        ? string.Empty
        : _captured.IsIncomplete ? $"{_captured.ToDisplayString()}+…" : _captured.ToDisplayString();

    /// <summary>
    /// Aviso sobre la combinación pulsada: si no se puede usar, o qué comando la tiene ahora y se quedará sin ella.
    /// </summary>
    public string CaptureMessage
    {
        get
        {
            if (_captured.Key == System.Windows.Input.Key.None || SelectedRow is not { } row)
            {
                return string.Empty;
            }

            if (_captured.ReservedReason is { } reason)
            {
                return reason;
            }

            if (_working.FindCommand(_captured) is { } owner)
            {
                if (owner == row.Id)
                {
                    return "Ya es un atajo de este comando.";
                }

                var other = _working.Registry.Get(owner);
                return $"Conflicto: {_captured} ya lo usa «{other.Name}» ({other.Category}). Si lo asigna, «{other.Name}» se quedará sin él.";
            }

            return "Este atajo está libre.";
        }
    }

    /// <summary>Indica si el aviso es un conflicto o un error (para resaltarlo).</summary>
    public bool CaptureIsWarning =>
        _captured.Key != System.Windows.Input.Key.None
        && SelectedRow is { } row
        && (_captured.ReservedReason is not null || (_working.FindCommand(_captured) is { } owner && owner != row.Id));

    /// <summary>Resultado del último cambio (por ejemplo, a qué comando se le ha quitado el atajo).</summary>
    public string LastChange
    {
        get => _lastChange;
        private set => SetProperty(ref _lastChange, value);
    }

    /// <summary>Indica si la combinación pulsada se puede asignar al comando seleccionado.</summary>
    public bool CanAssign => SelectedRow is not null && _captured.Key != System.Windows.Input.Key.None && _captured.ReservedReason is null;

    /// <summary>Asigna la combinación como único atajo del comando.</summary>
    public RelayCommand AssignCommand { get; }

    /// <summary>Añade la combinación como atajo alternativo del comando.</summary>
    public RelayCommand AddAlternativeCommand { get; }

    /// <summary>Deja el comando sin atajos.</summary>
    public RelayCommand RemoveCommand { get; }

    /// <summary>Vuelve a los atajos por defecto del comando.</summary>
    public RelayCommand ResetCommand { get; }

    /// <summary>Vuelve a los atajos por defecto de todos los comandos.</summary>
    public RelayCommand ResetAllCommand { get; }

    /// <summary>Aplica y guarda los cambios.</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Descarta los cambios.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Mapa de atajos que se está editando (copia del de la aplicación).</summary>
    internal KeyMap WorkingMap => _working;

    private void Assign(bool replace)
    {
        if (SelectedRow is not { } row || !CanAssign)
        {
            return;
        }

        var chord = _captured;
        var loser = _working.Assign(row.Id, chord, replace);
        LastChange = loser is null
            ? $"{chord} asignado a «{row.Name}»."
            : $"{chord} asignado a «{row.Name}». Se ha quitado de «{_working.Registry.Get(loser).Name}».";
        AfterChange();
    }

    private void RemoveShortcuts()
    {
        if (SelectedRow is not { } row)
        {
            return;
        }

        _working.Clear(row.Id);
        LastChange = $"«{row.Name}» se ha quedado sin atajo.";
        AfterChange();
    }

    private void ResetSelected()
    {
        if (SelectedRow is not { } row)
        {
            return;
        }

        var losers = _working.Reset(row.Id);
        LastChange = losers.Count == 0
            ? $"«{row.Name}» vuelve a tener su atajo por defecto."
            : $"«{row.Name}» vuelve a tener su atajo por defecto. Se ha quitado de {string.Join(", ", losers.Select(id => $"«{_working.Registry.Get(id).Name}»"))}.";
        AfterChange();
    }

    private void ResetAll()
    {
        if (!_dialogs.Confirm("¿Quiere volver a los atajos por defecto en todos los comandos?"))
        {
            return;
        }

        _working.ResetAll();
        LastChange = "Todos los comandos vuelven a tener sus atajos por defecto.";
        AfterChange();
    }

    private void Accept()
    {
        _live.CopyFrom(_working);
        try
        {
            _store.Save(_live);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"Los atajos se usarán mientras SGMM esté abierto, pero no se han podido guardar en «{_store.Path}».\n\n{e.Message}");
        }

        CloseRequested?.Invoke(this, true);
    }

    private void AfterChange()
    {
        RefreshRows();
        OnPropertyChanged(nameof(SelectionShortcuts));
        OnCaptureChanged();
        RelayCommand.RaiseCanExecuteChanged();
    }

    private void RefreshRows()
    {
        foreach (var row in _allRows)
        {
            row.Update(_working.GetChords(row.Id), _working.IsCustomized(row.Id));
        }
    }

    private void OnCaptureChanged()
    {
        OnPropertyChanged(nameof(CapturedChord));
        OnPropertyChanged(nameof(CapturedText));
        OnPropertyChanged(nameof(CaptureMessage));
        OnPropertyChanged(nameof(CaptureIsWarning));
        OnPropertyChanged(nameof(CanAssign));
        RelayCommand.RaiseCanExecuteChanged();
    }

    private void ApplyFilter()
    {
        var selected = SelectedRow;
        Rows.Clear();
        foreach (var row in _allRows.Where(r => r.Matches(_searchText)))
        {
            Rows.Add(row);
        }

        SelectedRow = selected is not null && Rows.Contains(selected) ? selected : null;
    }
}

/// <summary>Fila de la lista de atajos.</summary>
public sealed class ShortcutRowViewModel : ObservableObject
{
    private static readonly CompareInfo Compare = CultureInfo.GetCultureInfo("es-ES").CompareInfo;
    private const CompareOptions SearchOptions = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    private string _shortcutsText = string.Empty;
    private string _status = string.Empty;

    /// <summary>Crea la fila.</summary>
    /// <param name="definition">Comando del registro.</param>
    public ShortcutRowViewModel(ShortcutDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        Definition = definition;
    }

    /// <summary>Comando del registro.</summary>
    public ShortcutDefinition Definition { get; }

    /// <summary>Identificador del comando.</summary>
    public string Id => Definition.Id;

    /// <summary>Categoría (para agrupar la lista).</summary>
    public string Category => Definition.Category;

    /// <summary>Nombre del comando.</summary>
    public string Name => Definition.Name;

    /// <summary>Atajos actuales, separados por comas.</summary>
    public string ShortcutsText
    {
        get => _shortcutsText;
        private set => SetProperty(ref _shortcutsText, value);
    }

    /// <summary>Estado: personalizado o disponible en una versión posterior.</summary>
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    /// <summary>Indica si cumple la búsqueda (nombre, categoría o atajo).</summary>
    /// <param name="search">Texto buscado; vacío para todas.</param>
    public bool Matches(string search)
    {
        var text = search.Trim();
        return text.Length == 0
            || Compare.IndexOf(Name, text, SearchOptions) >= 0
            || Compare.IndexOf(Category, text, SearchOptions) >= 0
            || Compare.IndexOf(ShortcutsText, text, SearchOptions) >= 0;
    }

    internal void Update(IReadOnlyList<KeyChord> chords, bool customized)
    {
        ShortcutsText = string.Join(", ", chords.Select(c => c.ToDisplayString()));
        var parts = new List<string>(2);
        if (customized)
        {
            parts.Add("Personalizado");
        }

        if (!Definition.IsAvailable)
        {
            parts.Add("Disponible en una versión posterior");
        }

        Status = string.Join(" · ", parts);
    }
}
