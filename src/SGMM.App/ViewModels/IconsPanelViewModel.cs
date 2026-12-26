using System.Collections.ObjectModel;
using System.IO;
using System.Net.Http;
using SGMM.App.Icons;
using SGMM.App.Mvvm;
using SGMM.App.Services;

namespace SGMM.App.ViewModels;

/// <summary>
/// Panel de iconos: buscador, categorías y botones para asociar un icono a los nodos seleccionados,
/// insertarlo como nodo hijo o como icono libre, y para descargar la biblioteca completa.
/// </summary>
public sealed class IconsPanelViewModel : ObservableObject
{
    /// <summary>Número máximo de iconos que se muestran a la vez (el resto se encuentra buscando).</summary>
    public const int MaxResults = 240;

    /// <summary>Texto de la categoría que muestra todas.</summary>
    public const string AllCategories = "Todas las categorías";

    private readonly IconCatalog _catalog;
    private readonly IIconDownloadService? _downloads;
    private readonly IDialogService _dialogs;
    private readonly Func<DocumentViewModel> _document;
    private string _searchText = string.Empty;
    private string _selectedCategory = AllCategories;
    private IconDefinition? _selectedIcon;
    private string _resultSummary = string.Empty;
    private bool _isDownloading;
    private double _downloadProgress;
    private string _downloadStatus = string.Empty;
    private double _insertSize = 48;
    private IReadOnlyList<string> _categories = [];

    /// <summary>Crea el panel.</summary>
    /// <param name="media">Servicios de iconos.</param>
    /// <param name="dialogs">Diálogos.</param>
    /// <param name="document">Documento abierto en cada momento.</param>
    public IconsPanelViewModel(MediaServices media, IDialogService dialogs, Func<DocumentViewModel> document)
    {
        ArgumentNullException.ThrowIfNull(media);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(document);
        _catalog = media.Icons;
        _downloads = media.Downloads;
        _dialogs = dialogs;
        _document = document;
        _catalog.IconsChanged += (_, _) => Refresh();

        AssociateCommand = new RelayCommand(
            () => _document().AssociateIcon(SelectedIcon!.Key),
            () => SelectedIcon is not null && _document().SelectionCount > 0);
        InsertChildCommand = new RelayCommand(
            () => _document().InsertIconAsChild(SelectedIcon!.Key, InsertSize),
            () => SelectedIcon is not null && _document().PrimarySelectionId is not null);
        InsertFreeCommand = new RelayCommand(() => _document().InsertFreeIcon(SelectedIcon!.Key, InsertSize), () => SelectedIcon is not null);
        DownloadCommand = new RelayCommand(async () => await DownloadAsync().ConfigureAwait(true), () => CanDownload);
        Refresh();
    }

    /// <summary>Texto de búsqueda (nombre, categoría o palabras clave, en español o en inglés).</summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value ?? string.Empty))
            {
                RefreshResults();
            }
        }
    }

    /// <summary>Categorías, con <see cref="AllCategories"/> la primera.</summary>
    public IReadOnlyList<string> Categories
    {
        get => _categories;
        private set => SetProperty(ref _categories, value);
    }

    /// <summary>Categoría elegida.</summary>
    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value ?? AllCategories))
            {
                RefreshResults();
            }
        }
    }

    /// <summary>Iconos que coinciden con la búsqueda (como mucho <see cref="MaxResults"/>).</summary>
    public ObservableCollection<IconDefinition> Results { get; } = [];

    /// <summary>Icono elegido en la lista.</summary>
    public IconDefinition? SelectedIcon
    {
        get => _selectedIcon;
        set
        {
            if (SetProperty(ref _selectedIcon, value))
            {
                OnPropertyChanged(nameof(SelectedIconText));
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Nombre y categoría del icono elegido.</summary>
    public string SelectedIconText => SelectedIcon is { } icon
        ? (icon.Category.Length > 0 ? $"{icon.DisplayName} ({icon.Category})" : icon.DisplayName)
        : "Elija un icono de la lista.";

    /// <summary>Resumen de los resultados («240 de 5.000 iconos»).</summary>
    public string ResultSummary
    {
        get => _resultSummary;
        private set => SetProperty(ref _resultSummary, value);
    }

    /// <summary>Tamaño de los iconos que se insertan como nodo o libres.</summary>
    public double InsertSize
    {
        get => _insertSize;
        set => SetProperty(ref _insertSize, double.IsFinite(value) ? Math.Clamp(value, SGMM.Core.Model.IconRef.MinSize, SGMM.Core.Model.IconRef.MaxSize) : 48);
    }

    /// <summary>Asocia el icono elegido a los nodos seleccionados.</summary>
    public RelayCommand AssociateCommand { get; }

    /// <summary>Inserta el icono elegido como nodo hijo del nodo seleccionado.</summary>
    public RelayCommand InsertChildCommand { get; }

    /// <summary>Inserta el icono elegido libre en el lienzo.</summary>
    public RelayCommand InsertFreeCommand { get; }

    /// <summary>Descarga la biblioteca completa.</summary>
    public RelayCommand DownloadCommand { get; }

    /// <summary>Si se ofrece la descarga (hay servicio y aún no se ha descargado).</summary>
    public bool CanDownload => _downloads is { IsDownloaded: false } && !IsDownloading;

    /// <summary>Si se muestra la zona de descarga.</summary>
    public bool ShowDownload => _downloads is not null;

    /// <summary>Si hay una descarga en curso.</summary>
    public bool IsDownloading
    {
        get => _isDownloading;
        private set
        {
            if (SetProperty(ref _isDownloading, value))
            {
                OnPropertyChanged(nameof(CanDownload));
                RelayCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Progreso de la descarga, de 0 a 1.</summary>
    public double DownloadProgress
    {
        get => _downloadProgress;
        private set => SetProperty(ref _downloadProgress, value);
    }

    /// <summary>Estado de la biblioteca o de la descarga.</summary>
    public string DownloadStatus
    {
        get => _downloadStatus;
        private set => SetProperty(ref _downloadStatus, value);
    }

    /// <summary>Descarga la biblioteca completa, después de pedir confirmación.</summary>
    public async Task DownloadAsync()
    {
        if (_downloads is null || !CanDownload || !_dialogs.Confirm($"{_downloads.Description}\n\n¿Quiere descargarlos ahora?"))
        {
            return;
        }

        IsDownloading = true;
        DownloadProgress = 0;
        DownloadStatus = "Descargando…";
        try
        {
            await _downloads.DownloadAsync(new Progress<double>(p => DownloadProgress = p), CancellationToken.None).ConfigureAwait(true);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
        {
            _dialogs.ShowError($"No se han podido descargar los iconos.\n\n{e.Message}");
        }
        finally
        {
            IsDownloading = false;
            Refresh();
        }
    }

    private void Refresh()
    {
        Categories = [AllCategories, .. _catalog.Categories];
        if (!Categories.Contains(SelectedCategory))
        {
            _selectedCategory = AllCategories;
            OnPropertyChanged(nameof(SelectedCategory));
        }

        var total = _catalog.All.Count();
        DownloadStatus = _downloads switch
        {
            null => $"{total} iconos.",
            { IsDownloaded: true } => $"Biblioteca completa: {total} iconos.",
            _ => $"{total} iconos incluidos. Puede descargar la biblioteca completa.",
        };
        OnPropertyChanged(nameof(CanDownload));
        RefreshResults();
        RelayCommand.RaiseCanExecuteChanged();
    }

    private void RefreshResults()
    {
        var category = SelectedCategory == AllCategories ? null : SelectedCategory;
        var matches = _catalog.Search(SearchText, category).ToList();
        var selected = SelectedIcon;
        Results.Clear();
        foreach (var icon in matches.Take(MaxResults))
        {
            Results.Add(icon);
        }

        SelectedIcon = selected is not null && Results.Contains(selected) ? selected : null;
        ResultSummary = matches.Count switch
        {
            0 => "Ningún icono coincide con la búsqueda.",
            > MaxResults => $"Se muestran {MaxResults} de {matches.Count} iconos: escriba más para afinar la búsqueda.",
            1 => "1 icono.",
            _ => $"{matches.Count} iconos.",
        };
    }
}
