using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Sección «Formato de la selección» del panel Propiedades: retoca el aspecto de los nodos o de los
/// conectores seleccionados con cambios locales de estilo, sin cambiar su tipo.
/// </summary>
/// <remarks>
/// <para>Los controles muestran el estilo efectivo del elemento principal de la selección (el último
/// nodo seleccionado o el primer conector). Al cambiar un valor, se aplica a todos los seleccionados
/// como un paso de deshacer a través de <see cref="DocumentViewModel"/>.</para>
/// <para>Se actualiza al cambiar la selección y al cambiar el mapa (también al deshacer y rehacer).
/// Mientras se actualiza, los cambios de los controles no se aplican.</para>
/// </remarks>
public sealed class SelectionFormatViewModel : ObservableObject, IDisposable
{
    private readonly DocumentViewModel _document;
    private bool _refreshing;
    private string? _shape;
    private double _borderThickness;
    private double _fontSize;
    private bool _isBold;
    private bool _isItalic;
    private double _lineThickness;
    private LineStyle _lineStyle;
    private LineCap _startCap;
    private LineCap _endCap;

    /// <summary>Crea la sección para un documento.</summary>
    /// <param name="document">Documento abierto.</param>
    /// <param name="options">Formas disponibles.</param>
    /// <param name="dialogs">Diálogos (selector de colores de Windows).</param>
    public SelectionFormatViewModel(DocumentViewModel document, StyleOptions options, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(dialogs);
        _document = document;
        Shapes = options.Shapes;

        Fill = Color("Relleno", dialogs, c => SetNode(o => o with { Fill = c }, "Cambiar el relleno"));
        BorderColor = Color("Color del borde", dialogs, c => SetNode(o => o with { BorderColor = c }, "Cambiar el color del borde"));
        TextColor = Color("Color del texto", dialogs, c => SetNode(o => o with { TextColor = c }, "Cambiar el color del texto"));
        LineColor = Color("Color de la línea", dialogs, c => SetConnector(o => o with { Color = c }, "Cambiar el color de la línea"));

        _document.SelectionChanged += OnDocumentChanged;
        _document.MapChanged += OnDocumentChanged;
        Refresh();
    }

    /// <summary>Formas disponibles.</summary>
    public IReadOnlyList<Option<string>> Shapes { get; }

    /// <summary>Patrones de línea.</summary>
    public static IReadOnlyList<Option<LineStyle>> LineStyles => StyleOptions.BorderStyles;

    /// <summary>Terminaciones de los conectores.</summary>
    public static IReadOnlyList<Option<LineCap>> LineCaps => StyleOptions.LineCaps;

    /// <summary>Indica si se muestran los controles de nodo (hay nodos seleccionados).</summary>
    public bool IsNodeFormat => _document.SelectionCount > 0;

    /// <summary>Indica si se muestran los controles de conector (hay conectores seleccionados).</summary>
    public bool IsConnectorFormat => _document.SelectionCount == 0 && _document.ConnectorSelectionCount > 0;

    /// <summary>Texto que explica qué se está cambiando.</summary>
    public string Hint => (IsNodeFormat, IsConnectorFormat, _document.SelectionHasStyleOverrides) switch
    {
        (false, false, _) => "Seleccione nodos o conectores para cambiar su formato sin cambiar su tipo.",
        (_, _, true) => "Hay cambios de formato respecto al tipo. Se aplican solo a los elementos seleccionados.",
        _ => "Los cambios se aplican solo a los elementos seleccionados y se pueden deshacer.",
    };

    // ───────────────────────────── Nodos ─────────────────────────────

    /// <summary>Forma del contorno de los nodos.</summary>
    public string? Shape
    {
        get => _shape;
        set
        {
            if (SetProperty(ref _shape, value) && value is not null)
            {
                SetNode(o => o with { Shape = value }, "Cambiar la forma");
            }
        }
    }

    /// <summary>Color del relleno de los nodos.</summary>
    public ColorPropertyViewModel Fill { get; }

    /// <summary>Color del borde de los nodos.</summary>
    public ColorPropertyViewModel BorderColor { get; }

    /// <summary>Grosor del borde de los nodos (0 a 20).</summary>
    public double BorderThickness
    {
        get => _borderThickness;
        set
        {
            var clamped = Clamp(value, 0, 20);
            if (SetProperty(ref _borderThickness, clamped))
            {
                SetNode(o => o with { BorderThickness = clamped }, "Cambiar el grosor del borde");
            }
        }
    }

    /// <summary>Color del texto de los nodos.</summary>
    public ColorPropertyViewModel TextColor { get; }

    /// <summary>Tamaño de letra de los nodos, en puntos (4 a <see cref="NodeTypeEditorItem.MaxFontSize"/>).</summary>
    public double FontSize
    {
        get => _fontSize;
        set
        {
            var clamped = Clamp(value, 4, NodeTypeEditorItem.MaxFontSize);
            if (SetProperty(ref _fontSize, clamped))
            {
                SetNode(o => o with { FontSize = clamped }, "Cambiar el tamaño de letra");
            }
        }
    }

    /// <summary>Texto en negrita.</summary>
    public bool IsBold
    {
        get => _isBold;
        set
        {
            if (SetProperty(ref _isBold, value))
            {
                SetNode(o => o with { IsBold = value }, value ? "Poner en negrita" : "Quitar la negrita");
            }
        }
    }

    /// <summary>Texto en cursiva.</summary>
    public bool IsItalic
    {
        get => _isItalic;
        set
        {
            if (SetProperty(ref _isItalic, value))
            {
                SetNode(o => o with { IsItalic = value }, value ? "Poner en cursiva" : "Quitar la cursiva");
            }
        }
    }

    // ───────────────────────────── Conectores ─────────────────────────────

    /// <summary>Color de la línea de los conectores.</summary>
    public ColorPropertyViewModel LineColor { get; }

    /// <summary>Grosor de la línea de los conectores (0,25 a <see cref="ConnectorTypeEditorItem.MaxThickness"/>).</summary>
    public double LineThickness
    {
        get => _lineThickness;
        set
        {
            var clamped = Clamp(value, 0.25, ConnectorTypeEditorItem.MaxThickness);
            if (SetProperty(ref _lineThickness, clamped))
            {
                SetConnector(o => o with { Thickness = clamped }, "Cambiar el grosor de la línea");
            }
        }
    }

    /// <summary>Patrón de la línea de los conectores.</summary>
    public LineStyle LineStyle
    {
        get => _lineStyle;
        set
        {
            if (SetProperty(ref _lineStyle, value))
            {
                SetConnector(o => o with { LineStyle = value }, "Cambiar el patrón de la línea");
            }
        }
    }

    /// <summary>Terminación del origen de los conectores.</summary>
    public LineCap StartCap
    {
        get => _startCap;
        set
        {
            if (SetProperty(ref _startCap, value))
            {
                SetConnector(o => o with { StartCap = value }, "Cambiar la terminación del origen");
            }
        }
    }

    /// <summary>Terminación del destino de los conectores.</summary>
    public LineCap EndCap
    {
        get => _endCap;
        set
        {
            if (SetProperty(ref _endCap, value))
            {
                SetConnector(o => o with { EndCap = value }, "Cambiar la terminación del destino");
            }
        }
    }

    /// <summary>Quita los cambios locales de estilo de la selección.</summary>
    public RelayCommand ClearCommand => _document.ClearStyleOverridesCommand;

    /// <summary>Deja de seguir los cambios del documento.</summary>
    public void Dispose()
    {
        _document.SelectionChanged -= OnDocumentChanged;
        _document.MapChanged -= OnDocumentChanged;
    }

    private ColorPropertyViewModel Color(string label, IDialogService dialogs, Action<ColorRgba> apply)
    {
        var property = new ColorPropertyViewModel(label, ColorRgba.White, dialogs);
        property.Changed += (_, _) =>
        {
            if (!_refreshing)
            {
                apply(property.Color);
            }
        };
        return property;
    }

    private void SetNode(Func<NodeStyleOverride, NodeStyleOverride> change, string description)
    {
        if (!_refreshing && _document.ApplyNodeStyleOverride(o => change(o ?? new NodeStyleOverride()), description))
        {
            return;
        }

        // Sin cambios (o durante la actualización): los controles vuelven a mostrar el estado real.
        if (!_refreshing)
        {
            Refresh();
        }
    }

    private void SetConnector(Func<ConnectorStyleOverride, ConnectorStyleOverride> change, string description)
    {
        if (!_refreshing && _document.ApplyConnectorStyleOverride(o => change(o ?? new ConnectorStyleOverride()), description))
        {
            return;
        }

        if (!_refreshing)
        {
            Refresh();
        }
    }

    private void OnDocumentChanged(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        _refreshing = true;
        try
        {
            if (ReferenceNode() is { } node)
            {
                var style = _document.Map.GetEffectiveStyle(node.Id);
                Shape = style.Shape;
                Fill.Color = style.Fill;
                BorderColor.Color = style.BorderColor;
                BorderThickness = style.BorderThickness;
                TextColor.Color = style.TextColor;
                FontSize = style.FontSize;
                IsBold = style.IsBold;
                IsItalic = style.IsItalic;
            }

            if (ReferenceConnector() is { } connector)
            {
                var style = _document.Map.GetEffectiveStyle(connector);
                LineColor.Color = style.Color;
                LineThickness = style.Thickness;
                LineStyle = style.LineStyle;
                StartCap = style.StartCap;
                EndCap = style.EndCap;
            }
        }
        finally
        {
            _refreshing = false;
        }

        OnPropertyChanged(nameof(IsNodeFormat));
        OnPropertyChanged(nameof(IsConnectorFormat));
        OnPropertyChanged(nameof(Hint));
    }

    private Node? ReferenceNode()
    {
        var map = _document.Map;
        if (_document.PrimarySelectionId is Guid primary && map.TryGetNode(primary, out var node))
        {
            return node;
        }

        foreach (var id in _document.SelectedIds)
        {
            if (map.TryGetNode(id, out var selected))
            {
                return selected;
            }
        }

        return null;
    }

    private Connector? ReferenceConnector() =>
        _document.SelectedConnectorIds.Select(_document.Map.FindConnector).FirstOrDefault(c => c is not null);

    private static double Clamp(double value, double min, double max) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : min;
}
