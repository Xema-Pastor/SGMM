using System.Collections.ObjectModel;
using System.IO;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Persistence;

namespace SGMM.App.ViewModels;

/// <summary>Una biblioteca de la lista de Formato &gt; Estilos.</summary>
public sealed class StyleLibraryItem : ObservableObject
{
    private bool _isDefault;

    /// <summary>Crea el elemento.</summary>
    /// <param name="entry">Biblioteca y procedencia.</param>
    /// <param name="isDefault">Si es la predeterminada para los mapas nuevos.</param>
    public StyleLibraryItem(StyleLibraryEntry entry, bool isDefault)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Entry = entry;
        _isDefault = isDefault;
    }

    /// <summary>Biblioteca y procedencia.</summary>
    public StyleLibraryEntry Entry { get; }

    /// <summary>Biblioteca.</summary>
    public StyleLibrary Library => Entry.Library;

    /// <summary>Nombre visible.</summary>
    public string Name => Library.Name;

    /// <summary>Descripción, o un texto que indica que no tiene.</summary>
    public string DescriptionText => Library.Description ?? "Sin descripción.";

    /// <summary>Procedencia para la lista.</summary>
    public string SourceText => Entry.Source switch
    {
        StyleLibrarySource.Example => "Ejemplo",
        StyleLibrarySource.Corporate => "Corporativo",
        _ => "Mis estilos",
    };

    /// <summary>Dónde está guardada.</summary>
    public string LocationText => Entry.FilePath ?? "Incluido en SGMM (solo lectura).";

    /// <summary>Número de tipos, para la lista.</summary>
    public string ContentText =>
        $"{Library.NodeTypes.Count} tipos de nodo, {Library.ConnectorTypes.Count} de conector y {Library.GroupTypes.Count} de grupo";

    /// <summary>Si es la predeterminada para los mapas nuevos.</summary>
    public bool IsDefault
    {
        get => _isDefault;
        set => SetProperty(ref _isDefault, value);
    }

    /// <summary>Color del lienzo de la biblioteca, para la vista previa.</summary>
    public ColorRgba Background => Library.Settings.Background;

    /// <summary>Tipo de nodo con el que se dibujan los extremos en la vista previa de los conectores.</summary>
    public NodeType? PreviewNodeStyle =>
        Library.NodeTypes.FirstOrDefault(t => t.Id == BuiltInStyleIds.SecondaryNode) ?? Library.NodeTypes.FirstOrDefault();
}

/// <summary>
/// ViewModel de la ventana Formato &gt; Estilos: lista de bibliotecas (ejemplos, corporativas y del
/// usuario), guardar el estilo del mapa como biblioteca, importar, exportar, borrar, marcar la
/// predeterminada para los mapas nuevos y elegir la que se aplica al mapa.
/// </summary>
/// <remarks>
/// La ventana no cambia el mapa: si el usuario elige aplicar una biblioteca, queda en
/// <see cref="LibraryToApply"/> y quien abrió la ventana la aplica con un comando que se puede deshacer.
/// </remarks>
public sealed class StyleLibrariesViewModel : ObservableObject
{
    private readonly StyleLibraryStore _store;
    private readonly MindMap _map;
    private readonly IDialogService _dialogs;
    private StyleLibraryItem? _selected;
    private string _newName = "Mi estilo";
    private string _newDescription = string.Empty;
    private string _problemsText = string.Empty;

    /// <summary>Crea el ViewModel y lee las bibliotecas.</summary>
    /// <param name="store">Bibliotecas disponibles y preferencias.</param>
    /// <param name="map">Mapa abierto, del que se guarda el estilo actual (no se modifica).</param>
    /// <param name="dialogs">Diálogos.</param>
    public StyleLibrariesViewModel(StyleLibraryStore store, MindMap map, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(dialogs);
        _store = store;
        _map = map;
        _dialogs = dialogs;

        ApplyCommand = new RelayCommand(Apply, () => Selected is not null);
        ToggleDefaultCommand = new RelayCommand(ToggleDefault, () => Selected is not null);
        ExportCommand = new RelayCommand(Export, () => Selected is not null);
        DeleteCommand = new RelayCommand(Delete, () => Selected?.Entry.CanDelete == true);
        PropertiesCommand = new RelayCommand(EditProperties, () => Selected?.Entry.CanDelete == true);
        SaveCurrentCommand = new RelayCommand(SaveCurrent, () => !string.IsNullOrWhiteSpace(NewName));
        ImportCommand = new RelayCommand(Import);
        BrowseCorporateFolderCommand = new RelayCommand(BrowseCorporateFolder);
        ClearCorporateFolderCommand = new RelayCommand(ClearCorporateFolder, () => _store.ConfiguredCorporateFolder is not null);
        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));

        Reload(selectKey: null);
    }

    /// <summary>Pide a la vista que se cierre; el argumento indica si hay que aplicar <see cref="LibraryToApply"/>.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Bibliotecas disponibles.</summary>
    public ObservableCollection<StyleLibraryItem> Libraries { get; } = [];

    /// <summary>Biblioteca seleccionada.</summary>
    public StyleLibraryItem? Selected
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                OnPropertyChanged(nameof(HasSelection));
                OnPropertyChanged(nameof(DefaultButtonText));
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Indica si hay una biblioteca seleccionada.</summary>
    public bool HasSelection => Selected is not null;

    /// <summary>Texto del botón de la biblioteca predeterminada.</summary>
    public string DefaultButtonText => Selected?.IsDefault == true ? "Quitar como _predeterminada" : "_Predeterminada para mapas nuevos";

    /// <summary>Nombre con el que se guarda el estilo actual del mapa.</summary>
    public string NewName
    {
        get => _newName;
        set
        {
            if (SetProperty(ref _newName, value))
            {
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Descripción con la que se guarda el estilo actual del mapa.</summary>
    public string NewDescription
    {
        get => _newDescription;
        set => SetProperty(ref _newDescription, value);
    }

    /// <summary>Carpeta de las bibliotecas del usuario.</summary>
    public string UserFolder => _store.UserFolder;

    /// <summary>Carpeta corporativa que se usa, o un texto que indica que no hay.</summary>
    public string CorporateFolderText => _store.CorporateFolder switch
    {
        null => "Sin configurar.",
        var folder when _store.ConfiguredCorporateFolder is null => $"{folder} (de la variable {StyleLibraryStore.CorporateFolderVariable})",
        var folder => folder,
    };

    /// <summary>Archivos o carpetas que no se han podido leer; vacío si no hay problemas.</summary>
    public string ProblemsText
    {
        get => _problemsText;
        private set
        {
            if (SetProperty(ref _problemsText, value))
            {
                OnPropertyChanged(nameof(HasProblems));
            }
        }
    }

    /// <summary>Indica si hay problemas que mostrar.</summary>
    public bool HasProblems => ProblemsText.Length > 0;

    /// <summary>Biblioteca que el usuario ha elegido aplicar al mapa; <see langword="null"/> si no ha elegido ninguna.</summary>
    public StyleLibrary? LibraryToApply { get; private set; }

    /// <summary>Aplica la biblioteca seleccionada al mapa y cierra la ventana.</summary>
    public RelayCommand ApplyCommand { get; }

    /// <summary>Marca (o desmarca) la biblioteca seleccionada como predeterminada para los mapas nuevos.</summary>
    public RelayCommand ToggleDefaultCommand { get; }

    /// <summary>Guarda una copia de la biblioteca seleccionada en un archivo.</summary>
    public RelayCommand ExportCommand { get; }

    /// <summary>Borra la biblioteca seleccionada (solo las del usuario).</summary>
    public RelayCommand DeleteCommand { get; }

    /// <summary>Cambia el nombre y la descripción de la biblioteca seleccionada (solo las del usuario).</summary>
    public RelayCommand PropertiesCommand { get; }

    /// <summary>Guarda el estilo actual del mapa como biblioteca del usuario.</summary>
    public RelayCommand SaveCurrentCommand { get; }

    /// <summary>Copia un archivo <c>.tmmstyle</c> a la carpeta del usuario.</summary>
    public RelayCommand ImportCommand { get; }

    /// <summary>Elige la carpeta corporativa.</summary>
    public RelayCommand BrowseCorporateFolderCommand { get; }

    /// <summary>Quita la carpeta corporativa configurada (vuelve a la de la variable de entorno, si la hay).</summary>
    public RelayCommand ClearCorporateFolderCommand { get; }

    /// <summary>Cierra la ventana sin aplicar nada.</summary>
    public RelayCommand CloseCommand { get; }

    private void Reload(string? selectKey)
    {
        var listing = _store.LoadAll();
        Libraries.Clear();
        foreach (var entry in listing.Entries)
        {
            Libraries.Add(new StyleLibraryItem(entry, _store.IsDefault(entry.Key)));
        }

        Selected = Libraries.FirstOrDefault(i => string.Equals(i.Entry.Key, selectKey, StringComparison.OrdinalIgnoreCase))
            ?? Libraries.FirstOrDefault(i => i.IsDefault)
            ?? Libraries.FirstOrDefault();
        ProblemsText = string.Join("\n", listing.Problems);
        OnPropertyChanged(nameof(CorporateFolderText));
        OnPropertyChanged(nameof(DefaultButtonText));
        RelayCommand.RaiseCanExecuteChanged();
    }

    private void Apply()
    {
        if (Selected is { } item)
        {
            LibraryToApply = item.Library;
            CloseRequested?.Invoke(this, true);
        }
    }

    private void ToggleDefault()
    {
        if (Selected is not { } item)
        {
            return;
        }

        _store.SetDefault(item.IsDefault ? null : item.Entry.Key);
        foreach (var library in Libraries)
        {
            library.IsDefault = _store.IsDefault(library.Entry.Key);
        }

        OnPropertyChanged(nameof(DefaultButtonText));
    }

    private void Export()
    {
        if (Selected is not { } item
            || _dialogs.AskSaveStyleLibraryPath(StyleLibraryStore.SafeFileName(item.Name) + TmmStyleFormat.FileExtension) is not { } path)
        {
            return;
        }

        try
        {
            StyleLibraryStore.Export(item.Library, path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede exportar «{item.Name}».\n\n{e.Message}");
        }
    }

    private void Delete()
    {
        if (Selected is not { Entry.CanDelete: true } item
            || !_dialogs.Confirm($"¿Quiere borrar la biblioteca «{item.Name}» de Mis estilos?\n\nLos mapas a los que ya se aplicó no cambian."))
        {
            return;
        }

        try
        {
            _store.Delete(item.Entry);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede borrar «{item.Name}».\n\n{e.Message}");
        }

        Reload(selectKey: null);
    }

    private void EditProperties()
    {
        if (Selected is not { Entry.CanDelete: true } item)
        {
            return;
        }

        var properties = new StyleLibraryPropertiesViewModel(item.Name, item.Library.Description);
        while (_dialogs.ShowStyleLibraryProperties(properties))
        {
            var name = properties.Name.Trim();
            if (name.Length == 0)
            {
                return;
            }

            if (_store.WouldCollide(item.Entry, name))
            {
                // Se vuelve a abrir el diálogo con lo escrito para que el usuario elija otro nombre.
                _dialogs.ShowError($"Ya hay una biblioteca «{name}» en Mis estilos. Elija otro nombre.");
                continue;
            }

            StyleLibraryEntry entry;
            try
            {
                entry = _store.UpdateProperties(item.Entry, name, properties.Description);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                _dialogs.ShowError($"No se pueden cambiar las propiedades de «{item.Name}».\n\n{e.Message}");
                return;
            }

            Reload(entry.Key);
            return;
        }
    }

    private void SaveCurrent()
    {
        var name = NewName.Trim();
        if (name.Length == 0)
        {
            return;
        }

        if (File.Exists(_store.UserPathFor(name))
            && !_dialogs.Confirm($"Ya hay una biblioteca «{name}» en Mis estilos. ¿Quiere sustituirla por el estilo actual del mapa?"))
        {
            return;
        }

        StyleLibraryEntry entry;
        try
        {
            entry = _store.SaveToUserFolder(StyleLibrary.FromMap(_map, name, NewDescription));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede guardar la biblioteca «{name}».\n\n{e.Message}");
            return;
        }

        Reload(entry.Key);
    }

    private void Import()
    {
        if (_dialogs.AskOpenStyleLibraryPath() is not { } path)
        {
            return;
        }

        StyleLibraryEntry entry;
        IReadOnlyList<TmmWarning> warnings;
        try
        {
            (entry, warnings) = _store.Import(path);
        }
        catch (TmmFormatException e)
        {
            _dialogs.ShowError($"No se puede importar «{Path.GetFileName(path)}».\n\n{e.Message}");
            return;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede importar «{Path.GetFileName(path)}».\n\n{e.Message}");
            return;
        }

        Reload(entry.Key);
        if (warnings.Count > 0)
        {
            var lines = string.Join("\n", warnings.Take(15).Select(w => $"• {w.Message}"));
            var more = warnings.Count > 15 ? $"\n… y {warnings.Count - 15} avisos más." : string.Empty;
            _dialogs.ShowInfo(
                "Biblioteca importada con avisos",
                $"«{entry.Library.Name}» se ha importado, pero tenía partes que no se reconocen o no eran coherentes. " +
                $"Se han ignorado o corregido.\n\n{lines}{more}");
        }
    }

    private void BrowseCorporateFolder()
    {
        if (_dialogs.AskFolder("Carpeta corporativa de estilos", _store.CorporateFolder) is { } folder)
        {
            _store.SetCorporateFolder(folder);
            Reload(Selected?.Entry.Key);
        }
    }

    private void ClearCorporateFolder()
    {
        _store.SetCorporateFolder(null);
        Reload(Selected?.Entry.Key);
    }
}
