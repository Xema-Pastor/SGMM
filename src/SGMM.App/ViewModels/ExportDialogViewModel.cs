using System.Globalization;
using System.Windows;
using SGMM.App.Export;
using SGMM.App.Mvvm;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel del diálogo Archivo &gt; Exportar: formato, qué se exporta (todo el mapa o la selección) y
/// las opciones de cada formato. No exporta nada: quien lo abre lee <see cref="ToOptions"/> si el
/// usuario acepta.
/// </summary>
public sealed class ExportDialogViewModel : ObservableObject
{
    private readonly Size _mapSize;
    private readonly Size? _selectionSize;
    private Option<ExportFormat> _selectedFormat;
    private bool _selectionOnly;
    private string _dpiText;
    private bool _transparent;
    private bool _textAsPaths;
    private PaperSize _selectedPaper;
    private Option<PaperOrientation> _selectedOrientation;
    private double _marginMm;

    /// <summary>Crea el ViewModel.</summary>
    /// <param name="mapSize">Tamaño de todo el mapa, en unidades del lienzo.</param>
    /// <param name="selectionSize">Tamaño de la selección; <see langword="null"/> si no hay nada seleccionado.</param>
    /// <param name="previous">Opciones de la última exportación; <see langword="null"/> para las de por defecto.</param>
    public ExportDialogViewModel(Size mapSize, Size? selectionSize, ExportOptions? previous = null)
    {
        _mapSize = mapSize;
        _selectionSize = selectionSize;
        var options = previous ?? ExportOptions.Default;
        _selectedFormat = Formats.FirstOrDefault(f => f.Value == options.Format) ?? Formats[0];
        _selectionOnly = options.SelectionOnly && selectionSize is not null;
        _dpiText = options.Dpi.ToString(CultureInfo.CurrentCulture);
        _transparent = options.Transparent;
        _textAsPaths = options.TextAsPaths;
        _selectedPaper = Papers.FirstOrDefault(p => p == options.Paper) ?? PaperSize.A4;
        _selectedOrientation = Orientations.FirstOrDefault(o => o.Value == options.Orientation) ?? Orientations[0];
        _marginMm = options.MarginMm;
        AcceptCommand = new RelayCommand(() => CloseRequested?.Invoke(this, true), () => Error is null);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(this, false));
    }

    /// <summary>Pide a la vista que se cierre; el argumento indica si el usuario acepta.</summary>
    public event EventHandler<bool>? CloseRequested;

    /// <summary>Formatos.</summary>
    public static IReadOnlyList<Option<ExportFormat>> Formats { get; } =
    [
        new(ExportFormat.Png, "PNG: imagen (admite fondo transparente)"),
        new(ExportFormat.Jpeg, "JPG: imagen comprimida"),
        new(ExportFormat.Bmp, "BMP: imagen sin comprimir"),
        new(ExportFormat.Tiff, "TIFF: imagen para imprenta"),
        new(ExportFormat.Svg, "SVG: dibujo vectorial"),
        new(ExportFormat.Pdf, "PDF: documento vectorial"),
    ];

    /// <summary>Resoluciones habituales.</summary>
    public static IReadOnlyList<int> DpiChoices { get; } = [72, 96, 150, 200, 300, 600];

    /// <summary>Tamaños de página del PDF.</summary>
    public static IReadOnlyList<PaperSize> Papers => PaperSize.Pdf;

    /// <summary>Orientaciones.</summary>
    public static IReadOnlyList<Option<PaperOrientation>> Orientations { get; } =
    [
        new(PaperOrientation.Automatic, "Automática"),
        new(PaperOrientation.Portrait, "Vertical"),
        new(PaperOrientation.Landscape, "Horizontal"),
    ];

    /// <summary>Formato elegido.</summary>
    public Option<ExportFormat> SelectedFormat
    {
        get => _selectedFormat;
        set
        {
            if (value is not null && SetProperty(ref _selectedFormat, value))
            {
                OnPropertyChanged(nameof(IsRaster));
                OnPropertyChanged(nameof(IsSvg));
                OnPropertyChanged(nameof(IsPdf));
                OnPropertyChanged(nameof(CanBeTransparent));
                Refresh();
            }
        }
    }

    /// <summary>Si el formato es una imagen de mapa de bits (se eligen los PPP).</summary>
    public bool IsRaster => MapExporter.RasterOf(_selectedFormat.Value) is not null;

    /// <summary>Si el formato es SVG.</summary>
    public bool IsSvg => _selectedFormat.Value == ExportFormat.Svg;

    /// <summary>Si el formato es PDF (se eligen la página y el margen).</summary>
    public bool IsPdf => _selectedFormat.Value == ExportFormat.Pdf;

    /// <summary>Si hay selección que exportar.</summary>
    public bool HasSelection => _selectionSize is not null;

    /// <summary>Si se exporta solo la selección.</summary>
    public bool SelectionOnly
    {
        get => _selectionOnly;
        set
        {
            if (SetProperty(ref _selectionOnly, value && HasSelection))
            {
                OnPropertyChanged(nameof(WholeMap));
                Refresh();
            }
        }
    }

    /// <summary>Si se exporta todo el mapa (el contrario de <see cref="SelectionOnly"/>, para los botones de opción).</summary>
    public bool WholeMap
    {
        get => !_selectionOnly;
        set => SelectionOnly = !value;
    }

    /// <summary>Puntos por pulgada, tal como se escriben.</summary>
    public string DpiText
    {
        get => _dpiText;
        set
        {
            if (SetProperty(ref _dpiText, value ?? string.Empty))
            {
                Refresh();
            }
        }
    }

    /// <summary>Puntos por pulgada; <see langword="null"/> si el texto no es un número válido.</summary>
    public int? Dpi => int.TryParse(_dpiText.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var dpi) && dpi is >= RasterExporter.MinDpi and <= RasterExporter.MaxDpi ? dpi : null;

    /// <summary>Si el formato admite el fondo transparente (PNG y SVG).</summary>
    public bool CanBeTransparent => _selectedFormat.Value is ExportFormat.Png or ExportFormat.Svg;

    /// <summary>Fondo transparente.</summary>
    public bool Transparent
    {
        get => _transparent;
        set => SetProperty(ref _transparent, value);
    }

    /// <summary>Texto convertido en trazados (SVG): se ve igual en cualquier equipo, pero no se puede buscar.</summary>
    public bool TextAsPaths
    {
        get => _textAsPaths;
        set => SetProperty(ref _textAsPaths, value);
    }

    /// <summary>Tamaño de página del PDF.</summary>
    public PaperSize SelectedPaper
    {
        get => _selectedPaper;
        set
        {
            if (value is not null && SetProperty(ref _selectedPaper, value))
            {
                Refresh();
            }
        }
    }

    /// <summary>Orientación de la página del PDF.</summary>
    public Option<PaperOrientation> SelectedOrientation
    {
        get => _selectedOrientation;
        set
        {
            if (value is not null && SetProperty(ref _selectedOrientation, value))
            {
                Refresh();
            }
        }
    }

    /// <summary>Margen de la página del PDF, en milímetros.</summary>
    public double MarginMm
    {
        get => _marginMm;
        set
        {
            if (SetProperty(ref _marginMm, value))
            {
                Refresh();
            }
        }
    }

    /// <summary>Resumen de lo que se va a crear: tamaño en píxeles, en unidades o página y escala.</summary>
    public string Summary
    {
        get
        {
            var size = CurrentSize;
            if (IsRaster)
            {
                if (Dpi is not { } dpi)
                {
                    return string.Empty;
                }

                var (width, height) = RasterExporter.PixelSize(size, dpi);
                return string.Format(CultureInfo.CurrentCulture, "Imagen de {0:N0} × {1:N0} píxeles.", width, height);
            }

            if (IsPdf)
            {
                var placement = PdfExporter.Place(size, PdfOptions);
                var landscape = placement.PageWidth > placement.PageHeight;
                return string.Format(
                    CultureInfo.CurrentCulture,
                    "Una página {0} en {1}, al {2:N0} % del tamaño real.",
                    _selectedPaper.Name.Split(' ')[0],
                    landscape ? "horizontal" : "vertical",
                    placement.Scale / PdfExporter.MaxScale * 100);
            }

            return string.Format(CultureInfo.CurrentCulture, "Dibujo de {0:N0} × {1:N0} unidades.", Math.Ceiling(size.Width), Math.Ceiling(size.Height));
        }
    }

    /// <summary>Por qué no se puede exportar con estas opciones; <see langword="null"/> si se puede.</summary>
    public string? Error
    {
        get
        {
            if (IsRaster)
            {
                if (Dpi is not { } dpi)
                {
                    return $"Los PPP deben ser un número entero entre {RasterExporter.MinDpi} y {RasterExporter.MaxDpi}.";
                }

                var (width, height) = RasterExporter.PixelSize(CurrentSize, dpi);
                if (!RasterExporter.IsWithinLimits(width, height))
                {
                    return string.Format(
                        CultureInfo.CurrentCulture,
                        "La imagen sería demasiado grande ({0:N0} × {1:N0} píxeles). Baje los PPP o exporte solo la selección; para imprimir en grande, use PDF o SVG.",
                        width,
                        height);
                }
            }

            if (IsPdf && !(double.IsFinite(_marginMm) && _marginMm >= 0 && _marginMm <= PdfExportOptions.MaxMarginMm))
            {
                return $"El margen debe estar entre 0 y {PdfExportOptions.MaxMarginMm:0} mm.";
            }

            return null;
        }
    }

    /// <summary>Exporta con las opciones elegidas.</summary>
    public RelayCommand AcceptCommand { get; }

    /// <summary>Cierra sin exportar.</summary>
    public RelayCommand CancelCommand { get; }

    private Size CurrentSize => _selectionOnly && _selectionSize is { } selection ? selection : _mapSize;

    private PdfExportOptions PdfOptions => new(_selectedPaper, _selectedOrientation.Value, double.IsFinite(_marginMm) ? _marginMm : 10);

    /// <summary>Opciones elegidas.</summary>
    public ExportOptions ToOptions() => new(
        _selectedFormat.Value,
        _selectionOnly,
        Dpi ?? ExportOptions.Default.Dpi,
        _transparent && CanBeTransparent,
        _textAsPaths,
        _selectedPaper,
        _selectedOrientation.Value,
        _marginMm);

    private void Refresh()
    {
        OnPropertyChanged(nameof(Dpi));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(Error));
        RelayCommand.RaiseCanExecuteChanged();
    }
}
