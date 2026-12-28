using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows.Input;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.App.Shortcuts;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Persistence;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel de la ventana principal: archivos, documento abierto, zoom y barra de estado.
/// </summary>
public sealed partial class MainViewModel : ObservableObject
{
    /// <summary>Zoom mínimo (10 %).</summary>
    public const double MinZoom = 0.1;

    /// <summary>Zoom máximo (400 %).</summary>
    public const double MaxZoom = 4.0;

    /// <summary>Factor de cada paso de Acercar y Alejar.</summary>
    public const double ZoomStep = 1.2;

    private const string NewMapTitle = "Idea central";

    private readonly IDialogService _dialogs;
    private readonly RecentFilesStore _recentFiles;
    private readonly INodeMeasurer _measurer;
    private readonly KeyMapStore _keyMapStore;
    private readonly StyleOptions _styleOptions;
    private readonly StyleLibraryStore _styleLibraries;
    private readonly MediaServices _media;
    private readonly ILinkLauncher _links;
    private readonly IMapPrinter _printer;
    private readonly RecoveryStore? _recovery;
    private readonly TimeProvider _clock;
    private RecoverySession? _recoverySession;
    private bool _recoveryPending;
    private DateTimeOffset _lastRecoveryCopy;
    private DocumentViewModel _document;
    private SelectionFormatViewModel _selectionFormat;
    private SelectionMediaViewModel _selectionMedia;
    private double _zoom = 1.0;
    private int _selectedPanelIndex;

    /// <summary>Crea el ViewModel con un mapa nuevo.</summary>
    /// <param name="dialogs">Diálogos.</param>
    /// <param name="recentFiles">Lista de archivos recientes.</param>
    /// <param name="measurer">Medidas de los nodos.</param>
    /// <param name="keyMapStore">Archivo del mapa de atajos.</param>
    /// <param name="styleOptions">Formas y fuentes para el editor de tipos de nodo.</param>
    /// <param name="styleLibraries">Bibliotecas de estilos (Formato &gt; Estilos) y la predeterminada para los mapas nuevos.</param>
    /// <param name="media">Imágenes e iconos; por defecto, ninguno.</param>
    /// <param name="links">Apertura de los vínculos; por defecto, ninguna.</param>
    /// <param name="printer">Impresión; por defecto, con el diálogo de impresión de Windows.</param>
    /// <param name="recovery">Copias de recuperación; por defecto, ninguna.</param>
    /// <param name="clock">Reloj de la recuperación automática; por defecto, el del sistema.</param>
    public MainViewModel(
        IDialogService dialogs,
        RecentFilesStore recentFiles,
        INodeMeasurer measurer,
        KeyMapStore keyMapStore,
        StyleOptions styleOptions,
        StyleLibraryStore styleLibraries,
        MediaServices? media = null,
        ILinkLauncher? links = null,
        IMapPrinter? printer = null,
        RecoveryStore? recovery = null,
        TimeProvider? clock = null)
    {
        _recovery = recovery;
        _clock = clock ?? TimeProvider.System;
        _lastRecoveryCopy = _clock.GetUtcNow();
        _media = media ?? MediaServices.None;
        _links = links ?? NoLinkLauncher.Instance;
        _printer = printer ?? new WpfMapPrinter();
        ArgumentNullException.ThrowIfNull(styleOptions);
        _styleOptions = styleOptions;
        ArgumentNullException.ThrowIfNull(styleLibraries);
        _styleLibraries = styleLibraries;
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(recentFiles);
        ArgumentNullException.ThrowIfNull(measurer);
        ArgumentNullException.ThrowIfNull(keyMapStore);
        _dialogs = dialogs;
        _recentFiles = recentFiles;
        _measurer = measurer;
        _keyMapStore = keyMapStore;
        KeyMap = keyMapStore.Load(CommandRegistry.CreateDefault());
        Gestures = ShortcutTexts.Gestures(KeyMap);
        ToolTips = ShortcutTexts.ToolTips(KeyMap);
        _document = CreateNewDocument();
        _document.PropertyChanged += OnDocumentPropertyChanged;
        _document.MapChanged += OnDocumentMapChanged;
        _selectionFormat = new SelectionFormatViewModel(_document, _styleOptions, _dialogs);
        _selectionMedia = new SelectionMediaViewModel(_document, _dialogs);
        IconsPanel = new IconsPanelViewModel(_media, _dialogs, () => Document);

        NewCommand = new RelayCommand(New);
        OpenCommand = new RelayCommand(Open);
        OpenRecentCommand = new RelayCommand<RecentFileItem>(item => { if (item is not null) { OpenRecent(item); } });
        SaveCommand = new RelayCommand(() => Save());
        SaveAsCommand = new RelayCommand(() => SaveAs());
        ExitCommand = new RelayCommand(() => CloseRequested?.Invoke(this, EventArgs.Empty));
        ZoomInCommand = new RelayCommand(() => Zoom *= ZoomStep, () => Zoom < MaxZoom);
        ZoomOutCommand = new RelayCommand(() => Zoom /= ZoomStep, () => Zoom > MinZoom);
        ActualSizeCommand = new RelayCommand(() => Zoom = 1.0);
        FitToWindowCommand = new RelayCommand(() => FitToWindowRequested?.Invoke(this, EventArgs.Empty));
        AboutCommand = new RelayCommand(ShowAbout);
        KeyboardShortcutsCommand = new RelayCommand(ShowKeyboardShortcuts);
        PrintCommand = new RelayCommand(Print);
        ExportCommand = new RelayCommand(Export);
        NodeTypesCommand = new RelayCommand(() => Document.EditNodeTypes(_styleOptions));
        ConnectorTypesCommand = new RelayCommand(() => Document.EditConnectorTypes(_styleOptions));
        GroupTypesCommand = new RelayCommand(() => Document.EditGroupTypes(_styleOptions));
        GeneralSettingsCommand = new RelayCommand(() => Document.EditGeneralSettings());
        StyleLibrariesCommand = new RelayCommand(ShowStyleLibraries);
        OptionsCommand = new RelayCommand(ShowOptions);
        ShowIconsCommand = new RelayCommand(() => SelectedPanelIndex = IconsPanelIndex);
        SwitchPaneCommand = new RelayCommand(() => SwitchPaneRequested?.Invoke(this, EventArgs.Empty));

        RefreshRecentFiles();
    }

    /// <summary>Atajos de teclado de la aplicación.</summary>
    public KeyMap KeyMap { get; }

    /// <summary>Atajo de cada comando para los menús: <c>InputGestureText="{Binding Gestures[Delete]}"</c>.</summary>
    public ShortcutTexts Gestures { get; }

    /// <summary>Nombre y atajo de cada comando para las ayudas emergentes: <c>ToolTip="{Binding ToolTips[Delete]}"</c>.</summary>
    public ShortcutTexts ToolTips { get; }

    /// <summary>Pide a la vista que ajuste el zoom para ver todo el mapa.</summary>
    public event EventHandler? FitToWindowRequested;

    /// <summary>Pide a la vista que cierre la ventana (que preguntará por los cambios sin guardar).</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Pide a la vista que lleve el teclado del lienzo al panel lateral, o del panel al lienzo (F6).</summary>
    public event EventHandler? SwitchPaneRequested;

    /// <summary>Pasa el teclado del lienzo al panel lateral y viceversa.</summary>
    public RelayCommand SwitchPaneCommand { get; }

    /// <summary>Documento abierto.</summary>
    public DocumentViewModel Document
    {
        get => _document;
        private set
        {
            var old = _document;
            if (SetProperty(ref _document, value))
            {
                old.PropertyChanged -= OnDocumentPropertyChanged;
                value.PropertyChanged += OnDocumentPropertyChanged;
                old.MapChanged -= OnDocumentMapChanged;
                value.MapChanged += OnDocumentMapChanged;
                UpdateRecoveryState();
                _selectionFormat.Dispose();
                SelectionFormat = new SelectionFormatViewModel(value, _styleOptions, _dialogs);
                _selectionMedia.Dispose();
                SelectionMedia = new SelectionMediaViewModel(value, _dialogs);
                OnPropertyChanged(nameof(Title));
                OnPropertyChanged(nameof(NodeCountText));
                OnPropertyChanged(nameof(SelectionText));
                OnPropertyChanged(nameof(Theme));
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Sección «Formato de la selección» del panel Propiedades, para el documento abierto.</summary>
    public SelectionFormatViewModel SelectionFormat
    {
        get => _selectionFormat;
        private set => SetProperty(ref _selectionFormat, value);
    }

    /// <summary>Secciones «Imagen» e «Icono» del panel Propiedades, para el documento abierto.</summary>
    public SelectionMediaViewModel SelectionMedia
    {
        get => _selectionMedia;
        private set => SetProperty(ref _selectionMedia, value);
    }

    /// <summary>Panel de iconos.</summary>
    public IconsPanelViewModel IconsPanel { get; }

    /// <summary>Índice de la pestaña Iconos del panel lateral.</summary>
    public const int IconsPanelIndex = 1;

    /// <summary>Pestaña visible del panel lateral (0: Propiedades; 1: Iconos).</summary>
    public int SelectedPanelIndex
    {
        get => _selectedPanelIndex;
        set => SetProperty(ref _selectedPanelIndex, value);
    }

    /// <summary>Muestra el panel de iconos.</summary>
    public RelayCommand ShowIconsCommand { get; }

    /// <summary>Abre la ventana Herramientas &gt; Opciones.</summary>
    public RelayCommand OptionsCommand { get; }

    /// <summary>Título de la ventana: nombre del documento, un asterisco si tiene cambios, y la aplicación.</summary>
    public string Title => $"{Document.DisplayName}{(Document.IsModified ? " *" : string.Empty)} - SGMM";

    /// <summary>Zoom del lienzo (1 = 100 %), entre <see cref="MinZoom"/> y <see cref="MaxZoom"/>.</summary>
    public double Zoom
    {
        get => _zoom;
        set
        {
            if (SetProperty(ref _zoom, Math.Clamp(value, MinZoom, MaxZoom)))
            {
                OnPropertyChanged(nameof(ZoomText));
            }
        }
    }

    /// <summary>Zoom para la barra de estado.</summary>
    public string ZoomText => string.Create(CultureInfo.CurrentCulture, $"{Math.Round(Zoom * 100)} %");

    /// <summary>Número de nodos para la barra de estado.</summary>
    public string NodeCountText => Document.NodeCount == 1 ? "1 nodo" : $"{Document.NodeCount} nodos";

    /// <summary>Selección para la barra de estado.</summary>
    public string SelectionText => (Document.SelectionCount, Document.ConnectorSelectionCount) switch
    {
        (0, 0) => string.Empty,
        (0, 1) => "1 conector seleccionado",
        (0, var c) => $"{c} conectores seleccionados",
        (1, _) => "1 seleccionado",
        (var n, _) => $"{n} seleccionados",
    };

    /// <summary>Archivos recientes para el menú Archivo.</summary>
    public ObservableCollection<RecentFileItem> RecentFiles { get; } = [];

    /// <summary>Indica si hay archivos recientes.</summary>
    public bool HasRecentFiles => RecentFiles.Count > 0;

    /// <summary>Archivo &gt; Nuevo.</summary>
    public RelayCommand NewCommand { get; }

    /// <summary>Archivo &gt; Abrir.</summary>
    public RelayCommand OpenCommand { get; }

    /// <summary>Abre un archivo de la lista de recientes.</summary>
    public RelayCommand<RecentFileItem> OpenRecentCommand { get; }

    /// <summary>Archivo &gt; Guardar.</summary>
    public RelayCommand SaveCommand { get; }

    /// <summary>Archivo &gt; Guardar como.</summary>
    public RelayCommand SaveAsCommand { get; }

    /// <summary>Archivo &gt; Salir.</summary>
    public RelayCommand ExitCommand { get; }

    /// <summary>Ver &gt; Acercar.</summary>
    public RelayCommand ZoomInCommand { get; }

    /// <summary>Ver &gt; Alejar.</summary>
    public RelayCommand ZoomOutCommand { get; }

    /// <summary>Ver &gt; Tamaño real.</summary>
    public RelayCommand ActualSizeCommand { get; }

    /// <summary>Ver &gt; Ajustar a la ventana.</summary>
    public RelayCommand FitToWindowCommand { get; }

    /// <summary>Ayuda &gt; Acerca de.</summary>
    public RelayCommand AboutCommand { get; }

    /// <summary>Ayuda &gt; Atajos de teclado.</summary>
    public RelayCommand KeyboardShortcutsCommand { get; }

    /// <summary>Formato &gt; Tipos de nodo.</summary>
    public RelayCommand NodeTypesCommand { get; }

    /// <summary>Formato &gt; Tipos de conector.</summary>
    public RelayCommand ConnectorTypesCommand { get; }

    /// <summary>Abre el editor de tipos de grupo.</summary>
    public RelayCommand GroupTypesCommand { get; }

    /// <summary>Formato &gt; Configuración general.</summary>
    public RelayCommand GeneralSettingsCommand { get; }

    /// <summary>Formato &gt; Estilos.</summary>
    public RelayCommand StyleLibrariesCommand { get; }

    /// <summary>Tema de la interfaz del documento abierto (se guarda en su configuración general).</summary>
    public MenuTheme Theme => Document.Theme;

    /// <summary>Archivo &gt; Imprimir: vista previa con la configuración de página.</summary>
    public RelayCommand PrintCommand { get; }

    /// <summary>Archivo &gt; Exportar: imagen, SVG o PDF.</summary>
    public RelayCommand ExportCommand { get; }

    /// <summary>Comando que ejecuta cada entrada del registro de atajos, con el documento abierto ahora.</summary>
    /// <param name="commandId">Identificador del registro (<see cref="CommandIds"/>).</param>
    /// <returns>El comando, o <see langword="null"/> si el identificador no se conoce.</returns>
    public ICommand? GetCommand(string commandId) => commandId switch
    {
        CommandIds.New => NewCommand,
        CommandIds.Open => OpenCommand,
        CommandIds.Save => SaveCommand,
        CommandIds.SaveAs => SaveAsCommand,
        CommandIds.Undo => Document.UndoCommand,
        CommandIds.Redo => Document.RedoCommand,
        CommandIds.EditText => Document.EditTextCommand,
        CommandIds.Delete => Document.DeleteCommand,
        CommandIds.Duplicate => Document.DuplicateCommand,
        CommandIds.ReparentTo => Document.ReparentToCommand,
        CommandIds.SelectAll => Document.SelectAllCommand,
        CommandIds.AddChild => Document.AddChildCommand,
        CommandIds.AddSibling => Document.AddSiblingCommand,
        CommandIds.ZoomIn => ZoomInCommand,
        CommandIds.ZoomOut => ZoomOutCommand,
        CommandIds.ActualSize => ActualSizeCommand,
        CommandIds.FitToWindow => FitToWindowCommand,
        CommandIds.ToggleFold => Document.ToggleFoldCommand,
        CommandIds.NavigateUp => Document.NavigateUpCommand,
        CommandIds.NavigateDown => Document.NavigateDownCommand,
        CommandIds.NavigateLeft => Document.NavigateLeftCommand,
        CommandIds.NavigateRight => Document.NavigateRightCommand,
        CommandIds.SelectConnectors => Document.SelectConnectorsCommand,
        CommandIds.SwitchPane => SwitchPaneCommand,
        CommandIds.ToStandard => Document.ToStandardCommand,
        CommandIds.ToPlainText => Document.ToPlainTextCommand,
        CommandIds.NodeTypes => NodeTypesCommand,
        CommandIds.ConnectorTypes => ConnectorTypesCommand,
        CommandIds.GroupTypes => GroupTypesCommand,
        CommandIds.Group => Document.GroupCommand,
        CommandIds.Ungroup => Document.UngroupCommand,
        CommandIds.RemoveFromGroup => Document.RemoveFromGroupCommand,
        CommandIds.Detach => Document.DetachCommand,
        CommandIds.InsertText => Document.InsertTextCommand,
        CommandIds.InsertImage => Document.InsertImageInNodeCommand,
        CommandIds.ShowIcons => ShowIconsCommand,
        CommandIds.GeneralSettings => GeneralSettingsCommand,
        CommandIds.StyleLibraries => StyleLibrariesCommand,
        CommandIds.ArrangeNow => Document.ArrangeNowCommand,
        CommandIds.LayoutSpacing => Document.LayoutSpacingCommand,
        CommandIds.KeyboardShortcuts => KeyboardShortcutsCommand,
        CommandIds.About => AboutCommand,
        CommandIds.InsertLink => Document.InsertLinkCommand,
        CommandIds.Print => PrintCommand,
        CommandIds.Export => ExportCommand,
        _ => null,
    };

    /// <summary>
    /// Ejecuta el comando que tenga asignada la combinación, si actúa donde está el foco. La vista
    /// lo llama con cada tecla que no ha gestionado ningún control.
    /// </summary>
    /// <param name="chord">Combinación pulsada.</param>
    /// <param name="context">Dónde está el foco.</param>
    /// <returns>
    /// <see langword="true"/> si la combinación pertenece a un comando que actúa ahí (aunque ahora no
    /// se pueda ejecutar): la tecla ya no debe hacer nada más.
    /// </returns>
    public bool TryExecuteShortcut(KeyChord chord, KeyboardContext context)
    {
        if (ShortcutRouter.Resolve(KeyMap, chord, context) is not { } definition || GetCommand(definition.Id) is not { } command)
        {
            return false;
        }

        if (command.CanExecute(null))
        {
            command.Execute(null);
        }

        return true;
    }

    /// <summary>
    /// Si hay cambios sin guardar, pregunta si se guardan. Devuelve <see langword="true"/> si se puede
    /// continuar (cerrar, abrir otro archivo…).
    /// </summary>
    public bool ConfirmDiscardChanges()
    {
        if (!Document.IsModified)
        {
            return true;
        }

        return _dialogs.AskSaveChanges(Document.DisplayName) switch
        {
            SaveChangesAnswer.Save => Save(),
            SaveChangesAnswer.Discard => true,
            _ => false,
        };
    }

    /// <summary>Abre un archivo sin preguntar por los cambios (por ejemplo, el de la línea de órdenes).</summary>
    /// <param name="path">Ruta del archivo.</param>
    /// <returns><see langword="true"/> si se ha abierto.</returns>
    public bool OpenFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        TmmLoadResult result;
        try
        {
            result = TmmFile.Load(path);
        }
        catch (TmmFormatException e)
        {
            _dialogs.ShowError(OpenErrorMessage(path, e));
            return false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede abrir «{Path.GetFileName(path)}».\n\n{e.Message}");
            if (!File.Exists(path))
            {
                _recentFiles.Remove(path);
                RefreshRecentFiles();
            }

            return false;
        }

        var document = new DocumentViewModel(result.Document.Map, Path.GetFullPath(path), result.Document.Assets, _measurer, _dialogs, _media, _links);
        Document = document;
        _recentFiles.Add(path);
        RefreshRecentFiles();
        FitToWindowRequested?.Invoke(this, EventArgs.Empty);

        if (result.Warnings.Count > 0)
        {
            var lines = string.Join("\n", result.Warnings.Take(15).Select(w => $"• {w}"));
            var more = result.Warnings.Count > 15 ? $"\n… y {result.Warnings.Count - 15} avisos más." : string.Empty;
            _dialogs.ShowInfo(
                "Archivo abierto con avisos",
                $"«{document.DisplayName}» se ha abierto, pero tenía partes que no se reconocen o no eran coherentes. " +
                $"Se han ignorado o corregido; el resto del mapa está completo.\n\n{lines}{more}");
        }

        return true;
    }

    /// <summary>Guarda el documento; si es nuevo, pregunta dónde.</summary>
    /// <returns><see langword="true"/> si se ha guardado.</returns>
    public bool Save() => Document.FilePath is { } path ? SaveTo(path) : SaveAs();

    /// <summary>Guarda el documento en un archivo que elige el usuario.</summary>
    /// <returns><see langword="true"/> si se ha guardado.</returns>
    public bool SaveAs()
    {
        var suggested = Document.FilePath is { } current ? Path.GetFileName(current) : $"{SafeFileName(Document.Map.Root.Text)}.tmm";
        var path = _dialogs.AskSavePath(suggested, Document.FilePath is { } p ? Path.GetDirectoryName(p) : null);
        return path is not null && SaveTo(path);
    }

    private bool SaveTo(string path)
    {
        Document.CancelEdit();
        try
        {
            Document.SaveTo(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede guardar «{Path.GetFileName(path)}». El archivo anterior no se ha modificado.\n\n{e.Message}");
            return false;
        }

        _recentFiles.Add(path);
        RefreshRecentFiles();
        return true;
    }

    private void New()
    {
        if (!ConfirmDiscardChanges())
        {
            return;
        }

        Document = CreateNewDocument();
        Zoom = 1.0;
        FitToWindowRequested?.Invoke(this, EventArgs.Empty);
    }

    private void Open()
    {
        if (!ConfirmDiscardChanges())
        {
            return;
        }

        if (_dialogs.AskOpenPath() is { } path)
        {
            OpenFile(path);
        }
    }

    private void OpenRecent(RecentFileItem item)
    {
        if (ConfirmDiscardChanges())
        {
            OpenFile(item.Path);
        }
    }

    private DocumentViewModel CreateNewDocument()
    {
        var map = MindMap.Create(NewMapTitle, Environment.UserName);
        var document = new DocumentViewModel(map, filePath: null, assets: null, _measurer, _dialogs, _media, _links);

        // El estilo predeterminado forma parte del mapa nuevo: no es un paso que se pueda deshacer.
        if (_styleLibraries.LoadDefault() is { } library && document.ApplyStyleLibrary(library) is not null)
        {
            document.History.Clear();
        }

        document.SelectOnly(map.Root.Id);
        return document;
    }

    private void ShowOptions()
    {
        var options = new OptionsViewModel(_media.Preferences.Current);
        if (_dialogs.ShowOptions(options))
        {
            _media.Preferences.Save(options.ToPreferences());
        }
    }

    private void ShowStyleLibraries()
    {
        Document.CancelEdit();
        var viewModel = new StyleLibrariesViewModel(_styleLibraries, Document.Map, _dialogs);
        if (!_dialogs.ShowStyleLibraries(viewModel) || viewModel.LibraryToApply is not { } library)
        {
            return;
        }

        if (Document.ApplyStyleLibrary(library) is null)
        {
            _dialogs.ShowInfo("Estilos", $"El mapa ya tiene el estilo «{library.Name}»: no hay nada que cambiar.");
        }
    }

    /// <summary>
    /// Pone al día la lista de recientes y quita los archivos que ya no existen. La vista la llama
    /// al abrir el menú Archivo, para que no aparezcan archivos borrados mientras SGMM estaba abierto.
    /// </summary>
    public void RefreshRecentFiles()
    {
        _recentFiles.RemoveMissing();
        RecentFiles.Clear();
        var number = 1;
        foreach (var path in _recentFiles.Paths)
        {
            RecentFiles.Add(new RecentFileItem(path, number++));
        }

        OnPropertyChanged(nameof(HasRecentFiles));
    }

    private void ShowAbout()
    {
        Document.CancelEdit();
        _dialogs.ShowAbout(new AboutViewModel());
    }

    // ───────────────────────── Recuperación automática ─────────────────────────

    /// <summary>
    /// Guarda una copia de recuperación del mapa si tiene cambios sin guardar que aún no están en la
    /// copia y han pasado los minutos de <see cref="AppPreferences.AutoSaveMinutes"/> desde la última.
    /// La vista lo llama con un temporizador cada poco tiempo.
    /// </summary>
    /// <returns><see langword="true"/> si se ha guardado una copia.</returns>
    public bool AutoSaveTick()
    {
        var minutes = _media.Preferences.Current.AutoSaveMinutes;
        if (_recovery is null || minutes <= 0)
        {
            ClearRecoveryCopy();
            return false;
        }

        if (!Document.IsModified || !_recoveryPending || _clock.GetUtcNow() - _lastRecoveryCopy < TimeSpan.FromMinutes(minutes))
        {
            return false;
        }

        return SaveRecoveryCopy();
    }

    /// <summary>
    /// Si SGMM no se cerró bien la última vez y dejó una copia de recuperación, pregunta si se recupera
    /// (la más reciente; las demás, en las próximas ejecuciones). Se llama al arrancar.
    /// </summary>
    /// <returns><see langword="true"/> si se ha abierto una copia.</returns>
    public bool OfferRecovery()
    {
        if (_recovery is null || _recovery.FindRecoverable() is not [var copy, ..])
        {
            return false;
        }

        switch (_dialogs.AskRecover(copy))
        {
            case RecoveryAnswer.Discard:
                RecoveryStore.Discard(copy);
                return false;
            case RecoveryAnswer.Later:
                return false;
        }

        TmmLoadResult result;
        try
        {
            result = TmmFile.Load(copy.MapPath);
        }
        catch (Exception e) when (e is TmmFormatException or IOException or UnauthorizedAccessException)
        {
            _dialogs.ShowError($"No se puede abrir la copia de recuperación de «{copy.DisplayName}».\n\n{e.Message}\n\nLa copia está en {copy.FolderPath}.");
            return false;
        }

        // El mapa recuperado conserva su archivo (si su carpeta sigue existiendo) y queda con cambios sin guardar.
        var filePath = copy.OriginalPath is { } original && Directory.Exists(Path.GetDirectoryName(original)) ? original : null;
        var document = new DocumentViewModel(result.Document.Map, filePath, result.Document.Assets, _measurer, _dialogs, _media, _links);
        document.History.MarkUnsaved();
        Document = document;
        FitToWindowRequested?.Invoke(this, EventArgs.Empty);

        // Primero la copia propia y después se borra la antigua: el mapa no se queda sin copia en ningún momento.
        SaveRecoveryCopy();
        RecoveryStore.Discard(copy);
        return true;
    }

    /// <summary>Termina la recuperación automática al cerrar SGMM con normalidad: borra la copia.</summary>
    public void EndRecoverySession()
    {
        _recoverySession?.Dispose();
        _recoverySession = null;
    }

    private bool SaveRecoveryCopy()
    {
        if (_recovery is null)
        {
            return false;
        }

        _recoverySession ??= _recovery.StartSession();
        var saved = _recoverySession.Save(new TmmDocument(Document.Map, Document.AssetsToSave()), Document.FilePath, Document.DisplayName, _clock);
        _lastRecoveryCopy = _clock.GetUtcNow();
        if (saved)
        {
            _recoveryPending = false;
        }

        return saved;
    }

    private void ClearRecoveryCopy()
    {
        _recoveryPending = false;
        _recoverySession?.Clear();
    }

    /// <summary>Al cambiar de documento o guardarlo: sin cambios pendientes, la copia ya no hace falta.</summary>
    private void UpdateRecoveryState()
    {
        if (Document.IsModified)
        {
            _recoveryPending = true;
        }
        else
        {
            ClearRecoveryCopy();
        }
    }

    private void OnDocumentMapChanged(object? sender, EventArgs e) => _recoveryPending = true;

    private void ShowKeyboardShortcuts()
    {
        Document.CancelEdit();
        _dialogs.ShowKeyboardShortcuts(new ShortcutsViewModel(KeyMap, _keyMapStore, _dialogs));
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(DocumentViewModel.IsModified):
                OnPropertyChanged(nameof(Title));
                UpdateRecoveryState();
                break;
            case nameof(DocumentViewModel.DisplayName):
                OnPropertyChanged(nameof(Title));
                break;
            case nameof(DocumentViewModel.NodeCount):
                OnPropertyChanged(nameof(NodeCountText));
                break;
            case nameof(DocumentViewModel.SelectionCount):
            case nameof(DocumentViewModel.ConnectorSelectionCount):
                OnPropertyChanged(nameof(SelectionText));
                break;
            case nameof(DocumentViewModel.Theme):
                OnPropertyChanged(nameof(Theme));
                break;
        }
    }

    private static string OpenErrorMessage(string path, TmmFormatException e)
    {
        var name = Path.GetFileName(path);
        var reason = e.Kind switch
        {
            TmmErrorKind.Corrupt => "El archivo está dañado o no es un mapa de SGMM.",
            TmmErrorKind.MissingPart => "Al archivo le falta una parte obligatoria.",
            TmmErrorKind.UnsupportedVersion => "El archivo se guardó con una versión de SGMM más moderna que esta. Actualice SGMM para abrirlo.",
            _ => "El archivo no se puede leer.",
        };
        return $"No se puede abrir «{name}».\n\n{reason}\n\nDetalle: {e.Message}";
    }

    private static string SafeFileName(string text)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string([.. text.Select(c => invalid.Contains(c) || char.IsControl(c) ? ' ' : c)]).Trim();
        if (cleaned.Length > 60)
        {
            cleaned = cleaned[..60].TrimEnd();
        }

        return cleaned.Length == 0 ? "Mapa" : cleaned;
    }
}
