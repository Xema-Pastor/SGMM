using System.Globalization;
using System.Windows;
using SGMM.App.Export;
using SGMM.App.Mvvm;
using SGMM.App.Services;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel de la vista previa de Archivo &gt; Imprimir: papel, orientación, márgenes, escala (ajustar
/// a una página o manual, repartida en varias páginas), encabezado y pie. Cada cambio vuelve a calcular
/// las páginas (<see cref="Pages"/>), que la vista dibuja.
/// </summary>
public sealed class PrintPreviewViewModel : ObservableObject
{
    private readonly MapScene _scene;
    private readonly IMapPrinter _printer;
    private readonly string _date;
    private PaperSize _selectedPaper;
    private Option<PaperOrientation> _selectedOrientation;
    private double _marginLeft;
    private double _marginTop;
    private double _marginRight;
    private double _marginBottom;
    private bool _fitToPage;
    private double _scalePercent;
    private bool _showHeader;
    private string _headerTitle;
    private bool _showDate;
    private bool _showFooter;
    private PrintPlan _plan = null!;
    private IReadOnlyList<PrintPageContent> _pages = [];

    /// <summary>Crea el ViewModel.</summary>
    /// <param name="scene">Mapa que se imprime.</param>
    /// <param name="printer">Impresión.</param>
    /// <param name="previous">Configuración de la última impresión; <see langword="null"/> para la de por defecto.</param>
    /// <param name="now">Fecha que se imprime en el encabezado.</param>
    public PrintPreviewViewModel(MapScene scene, IMapPrinter printer, PageSetup? previous, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(printer);
        _scene = scene;
        _printer = printer;
        _date = now.ToString("d", CultureInfo.CurrentCulture);
        var setup = previous ?? PageSetup.Default;
        _selectedPaper = Papers.FirstOrDefault(p => p == setup.Paper) ?? PaperSize.A4;
        _selectedOrientation = ExportDialogViewModel.Orientations.FirstOrDefault(o => o.Value == setup.Orientation) ?? ExportDialogViewModel.Orientations[0];
        _marginLeft = setup.MarginsMm.Left;
        _marginTop = setup.MarginsMm.Top;
        _marginRight = setup.MarginsMm.Right;
        _marginBottom = setup.MarginsMm.Bottom;
        _fitToPage = setup.FitToPage;
        _scalePercent = setup.ScalePercent;
        _showHeader = setup.ShowHeader;
        _showDate = true;
        _showFooter = setup.ShowFooter;
        _headerTitle = scene.Title;
        PrintCommand = new RelayCommand(Print, () => _pages.Count > 0);
        CloseCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
        Recompute();
    }

    /// <summary>Pide a la vista que se cierre; el argumento indica si se ha impreso.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Tamaños de papel.</summary>
    public static IReadOnlyList<PaperSize> Papers => PaperSize.Common;

    /// <summary>Orientaciones.</summary>
    public static IReadOnlyList<Option<PaperOrientation>> Orientations => ExportDialogViewModel.Orientations;

    /// <summary>Papel.</summary>
    public PaperSize SelectedPaper
    {
        get => _selectedPaper;
        set => SetAndRecompute(ref _selectedPaper, value);
    }

    /// <summary>Orientación.</summary>
    public Option<PaperOrientation> SelectedOrientation
    {
        get => _selectedOrientation;
        set => SetAndRecompute(ref _selectedOrientation, value);
    }

    /// <summary>Margen izquierdo, en milímetros.</summary>
    public double MarginLeft
    {
        get => _marginLeft;
        set => SetAndRecompute(ref _marginLeft, value);
    }

    /// <summary>Margen superior, en milímetros.</summary>
    public double MarginTop
    {
        get => _marginTop;
        set => SetAndRecompute(ref _marginTop, value);
    }

    /// <summary>Margen derecho, en milímetros.</summary>
    public double MarginRight
    {
        get => _marginRight;
        set => SetAndRecompute(ref _marginRight, value);
    }

    /// <summary>Margen inferior, en milímetros.</summary>
    public double MarginBottom
    {
        get => _marginBottom;
        set => SetAndRecompute(ref _marginBottom, value);
    }

    /// <summary>Si el mapa se ajusta a una página.</summary>
    public bool FitToPage
    {
        get => _fitToPage;
        set
        {
            if (SetAndRecompute(ref _fitToPage, value))
            {
                OnPropertyChanged(nameof(ManualScale));
            }
        }
    }

    /// <summary>Si se usa la escala manual (el contrario de <see cref="FitToPage"/>, para los botones de opción).</summary>
    public bool ManualScale
    {
        get => !_fitToPage;
        set => FitToPage = !value;
    }

    /// <summary>Escala manual, en tanto por ciento del tamaño real.</summary>
    public double ScalePercent
    {
        get => _scalePercent;
        set => SetAndRecompute(ref _scalePercent, value);
    }

    /// <summary>Si se imprime el encabezado.</summary>
    public bool ShowHeader
    {
        get => _showHeader;
        set => SetAndRecompute(ref _showHeader, value);
    }

    /// <summary>Título del encabezado (por defecto, el del mapa).</summary>
    public string HeaderTitle
    {
        get => _headerTitle;
        set => SetAndRecompute(ref _headerTitle, value ?? string.Empty);
    }

    /// <summary>Si el encabezado lleva la fecha.</summary>
    public bool ShowDate
    {
        get => _showDate;
        set => SetAndRecompute(ref _showDate, value);
    }

    /// <summary>Si se imprime el pie con el número de página.</summary>
    public bool ShowFooter
    {
        get => _showFooter;
        set => SetAndRecompute(ref _showFooter, value);
    }

    /// <summary>Reparto en páginas.</summary>
    public PrintPlan Plan => _plan;

    /// <summary>Páginas, en el orden en el que se imprimen.</summary>
    public IReadOnlyList<PrintPageContent> Pages
    {
        get => _pages;
        private set => SetProperty(ref _pages, value);
    }

    /// <summary>Resumen: número de páginas y escala.</summary>
    public string Summary => _pages.Count == 1
        ? string.Format(CultureInfo.CurrentCulture, "1 página, al {0:N0} % del tamaño real.", _plan.Scale * 100)
        : string.Format(CultureInfo.CurrentCulture, "{0} páginas ({1} de ancho × {2} de alto), al {3:N0} % del tamaño real.", _pages.Count, _plan.Columns, _plan.Rows, _plan.Scale * 100);

    /// <summary>Abre el diálogo de impresión de Windows.</summary>
    public RelayCommand PrintCommand { get; }

    /// <summary>Cierra sin imprimir.</summary>
    public RelayCommand CloseCommand { get; }

    /// <summary>Configuración elegida (para proponerla en la próxima impresión).</summary>
    public PageSetup ToSetup() => new(
        _selectedPaper,
        _selectedOrientation.Value,
        new Thickness(_marginLeft, _marginTop, _marginRight, _marginBottom),
        _fitToPage,
        _scalePercent,
        _showHeader,
        _showFooter);

    private void Print()
    {
        var title = string.IsNullOrWhiteSpace(_headerTitle) ? _scene.Title : _headerTitle;
        if (_printer.Print(_pages, _selectedPaper, title))
        {
            CloseRequested?.Invoke(this, true);
        }
    }

    private bool SetAndRecompute<T>(ref T field, T value)
    {
        if (value is null || !SetProperty(ref field, value))
        {
            return false;
        }

        Recompute();
        return true;
    }

    private void Recompute()
    {
        _plan = PrintLayout.Compute(_scene.Bounds.Size, ToSetup());
        var total = _plan.Pages.Count;
        var headerTitle = _showHeader ? _headerTitle.Trim() : string.Empty;
        var headerDate = _showHeader && _showDate ? _date : string.Empty;
        Pages = [.. _plan.Pages.Select(page => new PrintPageContent(
            _scene,
            _plan,
            page,
            headerTitle,
            headerDate,
            _showFooter ? string.Format(CultureInfo.CurrentCulture, "Página {0} de {1}", page.Number, total) : string.Empty))];
        OnPropertyChanged(nameof(Plan));
        OnPropertyChanged(nameof(Summary));
        RelayCommand.RaiseCanExecuteChanged();
    }
}
