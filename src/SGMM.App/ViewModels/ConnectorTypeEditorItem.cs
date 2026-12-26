using System.Runtime.CompilerServices;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Copia editable de un tipo de conector en el editor de tipos. Los cambios no llegan al mapa hasta
/// que se acepta el editor.
/// </summary>
public sealed class ConnectorTypeEditorItem : ObservableObject
{
    /// <summary>Grosor máximo de la línea.</summary>
    public const double MaxThickness = 20;

    /// <summary>Tamaño de letra máximo de la etiqueta.</summary>
    public const double MaxLabelFontSize = 100;

    private string _name;
    private double _thickness;
    private LineStyle _lineStyle;
    private ConnectorRouting _routing;
    private double _cornerRadius;
    private LineCap _startCap;
    private double _startCapSize;
    private LineCap _endCap;
    private double _endCapSize;
    private string _labelFontFamily;
    private double _labelFontSize;
    private bool _labelIsBold;
    private bool _labelIsItalic;
    private int _usageCount;
    private bool _touched;

    /// <summary>Crea la copia editable de un tipo.</summary>
    /// <param name="connectorType">Tipo.</param>
    /// <param name="original">Tipo tal como está en el mapa; <see langword="null"/> si es nuevo.</param>
    /// <param name="usageCount">Conectores del mapa que lo usan.</param>
    /// <param name="dialogs">Diálogos (para elegir colores).</param>
    public ConnectorTypeEditorItem(ConnectorType connectorType, ConnectorType? original, int usageCount, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(connectorType);
        ArgumentNullException.ThrowIfNull(dialogs);
        Id = connectorType.Id;
        Original = original;
        _usageCount = usageCount;
        _name = connectorType.Name;
        _thickness = connectorType.Thickness;
        _lineStyle = connectorType.LineStyle;
        _routing = connectorType.Routing;
        _cornerRadius = connectorType.CornerRadius;
        _startCap = connectorType.StartCap;
        _startCapSize = connectorType.StartCapSize;
        _endCap = connectorType.EndCap;
        _endCapSize = connectorType.EndCapSize;
        _labelFontFamily = connectorType.LabelFontFamily;
        _labelFontSize = connectorType.LabelFontSize;
        _labelIsBold = connectorType.LabelIsBold;
        _labelIsItalic = connectorType.LabelIsItalic;
        Color = CreateColor("Línea", connectorType.Color, dialogs);
        LabelColor = CreateColor("Texto de la etiqueta", connectorType.LabelColor, dialogs);
        LabelBackground = CreateColor("Fondo de la etiqueta", connectorType.LabelBackground, dialogs);
    }

    /// <summary>Id del tipo (no cambia).</summary>
    public string Id { get; }

    /// <summary>Tipo tal como está en el mapa; <see langword="null"/> si se ha creado en el editor.</summary>
    public ConnectorType? Original { get; }

    /// <summary>Indica si es uno de los tipos integrados (no se puede borrar).</summary>
    public bool IsBuiltIn => BuiltInStyleIds.IsBuiltInConnectorType(Id);

    /// <summary>Indica si es nuevo (creado en el editor).</summary>
    public bool IsNew => Original is null;

    /// <summary>
    /// Indica si se aplicará algún cambio a este tipo al aceptar. Un tipo que no se ha tocado no
    /// cambia, aunque tenga valores fuera de rango (un archivo editado a mano).
    /// </summary>
    public bool IsModified => Original is null || (_touched && ToConnectorType() != Original);

    /// <summary>Conectores del mapa que usan el tipo.</summary>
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
        0 => IsBuiltIn ? "Predeterminado · sin conectores" : "Sin conectores",
        1 => IsBuiltIn ? "Predeterminado · 1 conector" : "1 conector",
        var n => IsBuiltIn ? $"Predeterminado · {n} conectores" : $"{n} conectores",
    };

    /// <summary>Nombre.</summary>
    public string Name { get => _name; set => Set(ref _name, value ?? string.Empty); }

    /// <summary>Color de la línea y de las terminaciones.</summary>
    public ColorPropertyViewModel Color { get; }

    /// <summary>Grosor de la línea.</summary>
    public double Thickness { get => _thickness; set => Set(ref _thickness, value); }

    /// <summary>Patrón del trazo.</summary>
    public LineStyle LineStyle { get => _lineStyle; set => Set(ref _lineStyle, value); }

    /// <summary>Recorrido.</summary>
    public ConnectorRouting Routing
    {
        get => _routing;
        set
        {
            if (Set(ref _routing, value))
            {
                OnPropertyChanged(nameof(HasCornerRadius));
            }
        }
    }

    /// <summary>Indica si el recorrido usa el radio de las esquinas.</summary>
    public bool HasCornerRadius => Routing is ConnectorRouting.Orthogonal or ConnectorRouting.OrgChart;

    /// <summary>Radio de las esquinas (en ángulo y organigrama).</summary>
    public double CornerRadius { get => _cornerRadius; set => Set(ref _cornerRadius, value); }

    /// <summary>Terminación del inicio.</summary>
    public LineCap StartCap
    {
        get => _startCap;
        set
        {
            if (Set(ref _startCap, value))
            {
                OnPropertyChanged(nameof(HasStartCap));
            }
        }
    }

    /// <summary>Indica si hay terminación en el inicio.</summary>
    public bool HasStartCap => StartCap != LineCap.None;

    /// <summary>Tamaño de la terminación del inicio.</summary>
    public double StartCapSize { get => _startCapSize; set => Set(ref _startCapSize, value); }

    /// <summary>Terminación del fin.</summary>
    public LineCap EndCap
    {
        get => _endCap;
        set
        {
            if (Set(ref _endCap, value))
            {
                OnPropertyChanged(nameof(HasEndCap));
            }
        }
    }

    /// <summary>Indica si hay terminación en el fin.</summary>
    public bool HasEndCap => EndCap != LineCap.None;

    /// <summary>Tamaño de la terminación del fin.</summary>
    public double EndCapSize { get => _endCapSize; set => Set(ref _endCapSize, value); }

    /// <summary>Fuente de la etiqueta.</summary>
    public string LabelFontFamily { get => _labelFontFamily; set => Set(ref _labelFontFamily, value ?? string.Empty); }

    /// <summary>Tamaño de letra de la etiqueta, en puntos.</summary>
    public double LabelFontSize { get => _labelFontSize; set => Set(ref _labelFontSize, value); }

    /// <summary>Etiqueta en negrita.</summary>
    public bool LabelIsBold { get => _labelIsBold; set => Set(ref _labelIsBold, value); }

    /// <summary>Etiqueta en cursiva.</summary>
    public bool LabelIsItalic { get => _labelIsItalic; set => Set(ref _labelIsItalic, value); }

    /// <summary>Color del texto de la etiqueta.</summary>
    public ColorPropertyViewModel LabelColor { get; }

    /// <summary>Fondo de la etiqueta (transparente para no dibujarlo).</summary>
    public ColorPropertyViewModel LabelBackground { get; }

    /// <summary>Tipo con los valores actuales, para la vista previa.</summary>
    public ConnectorType Preview => ToConnectorType();

    /// <summary>
    /// Tipo con los valores actuales. Los valores fuera de rango se acotan aquí (y no al escribirlos,
    /// para no cambiar lo que el usuario está tecleando).
    /// </summary>
    public ConnectorType ToConnectorType()
    {
        var name = Name.Trim();
        return new ConnectorType
        {
            Id = Id,
            Name = name.Length == 0 ? "Sin nombre" : name,
            Color = Color.Color,
            Thickness = Clamp(Thickness, 0.25, MaxThickness),
            LineStyle = LineStyle,
            Routing = Routing,
            CornerRadius = Clamp(CornerRadius, 0, 100),
            StartCap = StartCap,
            StartCapSize = Clamp(StartCapSize, 2, 60),
            EndCap = EndCap,
            EndCapSize = Clamp(EndCapSize, 2, 60),
            LabelFontFamily = string.IsNullOrWhiteSpace(LabelFontFamily) ? "Segoe UI" : LabelFontFamily.Trim(),
            LabelFontSize = Clamp(LabelFontSize, 4, MaxLabelFontSize),
            LabelIsBold = LabelIsBold,
            LabelIsItalic = LabelIsItalic,
            LabelColor = LabelColor.Color,
            LabelBackground = LabelBackground.Color,
        };
    }

    /// <summary>Copia en este tipo todos los valores de otro, salvo el Id y el nombre.</summary>
    /// <param name="source">Valores que se copian.</param>
    public void CopyStyleFrom(ConnectorType source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Color.Color = source.Color;
        Thickness = source.Thickness;
        LineStyle = source.LineStyle;
        Routing = source.Routing;
        CornerRadius = source.CornerRadius;
        StartCap = source.StartCap;
        StartCapSize = source.StartCapSize;
        EndCap = source.EndCap;
        EndCapSize = source.EndCapSize;
        LabelFontFamily = source.LabelFontFamily;
        LabelFontSize = source.LabelFontSize;
        LabelIsBold = source.LabelIsBold;
        LabelIsItalic = source.LabelIsItalic;
        LabelColor.Color = source.LabelColor;
        LabelBackground.Color = source.LabelBackground;
    }

    /// <inheritdoc />
    public override string ToString() => Name;

    private static double Clamp(double value, double min, double max) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : min;

    private ColorPropertyViewModel CreateColor(string label, ColorRgba color, IDialogService dialogs)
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
