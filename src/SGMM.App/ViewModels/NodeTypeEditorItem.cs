using System.Runtime.CompilerServices;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Copia editable de un tipo de nodo en el editor de tipos. Los cambios no llegan al mapa hasta que
/// se acepta el editor.
/// </summary>
public sealed class NodeTypeEditorItem : ObservableObject
{
    /// <summary>Límites de los valores numéricos que se aceptan.</summary>
    public const double MaxFontSize = 200;

    /// <summary>Ancho o alto máximo de un nodo.</summary>
    public const double MaxNodeSize = 2000;

    private string _name;
    private string _shape;
    private double _cornerRadius;
    private FillStyle _fillStyle;
    private double _borderThickness;
    private LineStyle _borderStyle;
    private bool _hasShadow;
    private double _padding;
    private string _fontFamily;
    private double _fontSize;
    private bool _isBold;
    private bool _isItalic;
    private TextAlign _textAlignment;
    private double _minWidth;
    private double _minHeight;
    private double _maxWidth;
    private int _usageCount;
    private bool _touched;

    /// <summary>Crea la copia editable de un tipo.</summary>
    /// <param name="nodeType">Tipo.</param>
    /// <param name="original">Tipo tal como está en el mapa; <see langword="null"/> si es nuevo.</param>
    /// <param name="usageCount">Nodos del mapa que lo usan.</param>
    /// <param name="dialogs">Diálogos (para elegir colores).</param>
    public NodeTypeEditorItem(NodeType nodeType, NodeType? original, int usageCount, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(nodeType);
        ArgumentNullException.ThrowIfNull(dialogs);
        Id = nodeType.Id;
        Original = original;
        _usageCount = usageCount;
        _name = nodeType.Name;
        _shape = nodeType.Shape;
        _cornerRadius = nodeType.CornerRadius;
        _fillStyle = nodeType.FillStyle;
        _borderThickness = nodeType.BorderThickness;
        _borderStyle = nodeType.BorderStyle;
        _hasShadow = nodeType.HasShadow;
        _padding = nodeType.Padding;
        _fontFamily = nodeType.FontFamily;
        _fontSize = nodeType.FontSize;
        _isBold = nodeType.IsBold;
        _isItalic = nodeType.IsItalic;
        _textAlignment = nodeType.TextAlignment;
        _minWidth = nodeType.MinWidth;
        _minHeight = nodeType.MinHeight;
        _maxWidth = nodeType.MaxWidth;
        Fill = Color("Fondo", nodeType.Fill, dialogs);
        FillEnd = Color("Fin del degradado", nodeType.FillEnd, dialogs);
        BorderColor = Color("Borde", nodeType.BorderColor, dialogs);
        TextColor = Color("Texto", nodeType.TextColor, dialogs);
    }

    /// <summary>Id del tipo (no cambia).</summary>
    public string Id { get; }

    /// <summary>Tipo tal como está en el mapa; <see langword="null"/> si se ha creado en el editor.</summary>
    public NodeType? Original { get; }

    /// <summary>Indica si es uno de los tipos integrados (no se puede borrar).</summary>
    public bool IsBuiltIn => BuiltInStyleIds.IsBuiltInNodeType(Id);

    /// <summary>Indica si es nuevo (creado en el editor).</summary>
    public bool IsNew => Original is null;

    /// <summary>
    /// Indica si se aplicará algún cambio a este tipo al aceptar. Un tipo que no se ha tocado no
    /// cambia, aunque tenga valores fuera de rango (un archivo editado a mano).
    /// </summary>
    public bool IsModified => Original is null || (_touched && ToNodeType() != Original);

    /// <summary>Nodos del mapa que usan el tipo.</summary>
    public int UsageCount
    {
        get => _usageCount;
        internal set
        {
            if (SetProperty(ref _usageCount, value))
            {
                OnPropertyChanged(nameof(UsageText));
            }
        }
    }

    /// <summary>Uso del tipo, para la lista.</summary>
    public string UsageText => UsageCount switch
    {
        0 => IsBuiltIn ? "Predeterminado · sin nodos" : "Sin nodos",
        1 => IsBuiltIn ? "Predeterminado · 1 nodo" : "1 nodo",
        var n => IsBuiltIn ? $"Predeterminado · {n} nodos" : $"{n} nodos",
    };

    /// <summary>Nombre.</summary>
    public string Name { get => _name; set => Set(ref _name, value ?? string.Empty); }

    /// <summary>Forma (Id del registro de formas).</summary>
    public string Shape
    {
        get => _shape;
        set
        {
            if (Set(ref _shape, value ?? ShapeIds.RoundedRectangle))
            {
                OnPropertyChanged(nameof(HasCornerRadius));
            }
        }
    }

    /// <summary>Indica si la forma usa el radio de las esquinas.</summary>
    public bool HasCornerRadius => Shape == ShapeIds.RoundedRectangle;

    /// <summary>Radio de las esquinas (rectángulo redondeado).</summary>
    public double CornerRadius { get => _cornerRadius; set => Set(ref _cornerRadius, value); }

    /// <summary>Color de fondo (o de inicio del degradado).</summary>
    public ColorPropertyViewModel Fill { get; }

    /// <summary>Relleno sólido o degradado.</summary>
    public FillStyle FillStyle
    {
        get => _fillStyle;
        set
        {
            if (Set(ref _fillStyle, value))
            {
                OnPropertyChanged(nameof(IsGradient));
            }
        }
    }

    /// <summary>Indica si el relleno es degradado.</summary>
    public bool IsGradient => FillStyle != FillStyle.Solid;

    /// <summary>Color final del degradado.</summary>
    public ColorPropertyViewModel FillEnd { get; }

    /// <summary>Color del borde.</summary>
    public ColorPropertyViewModel BorderColor { get; }

    /// <summary>Grosor del borde (0 = sin borde).</summary>
    public double BorderThickness { get => _borderThickness; set => Set(ref _borderThickness, value); }

    /// <summary>Estilo del borde.</summary>
    public LineStyle BorderStyle { get => _borderStyle; set => Set(ref _borderStyle, value); }

    /// <summary>Sombra.</summary>
    public bool HasShadow { get => _hasShadow; set => Set(ref _hasShadow, value); }

    /// <summary>Margen interior entre la forma y el texto.</summary>
    public double Padding { get => _padding; set => Set(ref _padding, value); }

    /// <summary>Fuente.</summary>
    public string FontFamily { get => _fontFamily; set => Set(ref _fontFamily, value ?? string.Empty); }

    /// <summary>Tamaño de la letra en puntos.</summary>
    public double FontSize { get => _fontSize; set => Set(ref _fontSize, value); }

    /// <summary>Negrita.</summary>
    public bool IsBold { get => _isBold; set => Set(ref _isBold, value); }

    /// <summary>Cursiva.</summary>
    public bool IsItalic { get => _isItalic; set => Set(ref _isItalic, value); }

    /// <summary>Color del texto.</summary>
    public ColorPropertyViewModel TextColor { get; }

    /// <summary>Alineación del texto.</summary>
    public TextAlign TextAlignment { get => _textAlignment; set => Set(ref _textAlignment, value); }

    /// <summary>Ancho mínimo.</summary>
    public double MinWidth { get => _minWidth; set => Set(ref _minWidth, value); }

    /// <summary>Alto mínimo.</summary>
    public double MinHeight { get => _minHeight; set => Set(ref _minHeight, value); }

    /// <summary>Ancho máximo: a partir de él, el texto pasa a la línea siguiente.</summary>
    public double MaxWidth { get => _maxWidth; set => Set(ref _maxWidth, value); }

    /// <summary>Tipo con los valores actuales, para la vista previa.</summary>
    public NodeType Preview => ToNodeType();

    /// <summary>
    /// Tipo con los valores actuales. Los valores fuera de rango se acotan aquí (y no al escribirlos,
    /// para no cambiar lo que el usuario está tecleando).
    /// </summary>
    public NodeType ToNodeType()
    {
        var name = Name.Trim();
        var minWidth = Clamp(MinWidth, 0, MaxNodeSize);
        return new NodeType
        {
            Id = Id,
            Name = name.Length == 0 ? "Sin nombre" : name,
            Shape = ShapeIds.IsValid(Shape) ? Shape : ShapeIds.RoundedRectangle,
            CornerRadius = Clamp(CornerRadius, 0, 200),
            Fill = Fill.Color,
            FillStyle = FillStyle,
            FillEnd = FillEnd.Color,
            BorderColor = BorderColor.Color,
            BorderThickness = Clamp(BorderThickness, 0, 20),
            BorderStyle = BorderStyle,
            HasShadow = HasShadow,
            Padding = Clamp(Padding, 0, 100),
            FontFamily = string.IsNullOrWhiteSpace(FontFamily) ? "Segoe UI" : FontFamily.Trim(),
            FontSize = Clamp(FontSize, 4, MaxFontSize),
            IsBold = IsBold,
            IsItalic = IsItalic,
            TextColor = TextColor.Color,
            TextAlignment = TextAlignment,
            MinWidth = minWidth,
            MinHeight = Clamp(MinHeight, 0, MaxNodeSize),
            MaxWidth = Math.Max(Clamp(MaxWidth, 20, MaxNodeSize), minWidth),
        };
    }

    /// <summary>Copia en este tipo todos los valores de otro, salvo el Id y el nombre.</summary>
    /// <param name="source">Valores que se copian.</param>
    public void CopyStyleFrom(NodeType source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Shape = source.Shape;
        CornerRadius = source.CornerRadius;
        Fill.Color = source.Fill;
        FillStyle = source.FillStyle;
        FillEnd.Color = source.FillEnd;
        BorderColor.Color = source.BorderColor;
        BorderThickness = source.BorderThickness;
        BorderStyle = source.BorderStyle;
        HasShadow = source.HasShadow;
        Padding = source.Padding;
        FontFamily = source.FontFamily;
        FontSize = source.FontSize;
        IsBold = source.IsBold;
        IsItalic = source.IsItalic;
        TextColor.Color = source.TextColor;
        TextAlignment = source.TextAlignment;
        MinWidth = source.MinWidth;
        MinHeight = source.MinHeight;
        MaxWidth = source.MaxWidth;
    }

    /// <inheritdoc />
    public override string ToString() => Name;

    private static double Clamp(double value, double min, double max) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : min;

    private ColorPropertyViewModel Color(string label, ColorRgba color, IDialogService dialogs)
    {
        var property = new ColorPropertyViewModel(label, color, dialogs);
        property.Changed += (_, _) => OnStyleChanged();
        return property;
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (!SetProperty(ref field, value, propertyName))
        {
            return false;
        }

        OnStyleChanged();
        return true;
    }

    private void OnStyleChanged()
    {
        _touched = true;
        OnPropertyChanged(nameof(Preview));
        OnPropertyChanged(nameof(IsModified));
    }
}
