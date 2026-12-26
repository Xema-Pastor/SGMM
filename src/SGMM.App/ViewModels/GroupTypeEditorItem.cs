using System.Runtime.CompilerServices;
using SGMM.App.Mvvm;
using SGMM.App.Services;
using SGMM.Core.Styles;

namespace SGMM.App.ViewModels;

/// <summary>
/// Copia editable de un tipo de grupo en el editor de tipos. Los cambios no llegan al mapa hasta que
/// se acepta el editor.
/// </summary>
public sealed class GroupTypeEditorItem : ObservableObject
{
    /// <summary>Grosor máximo del borde.</summary>
    public const double MaxBorderThickness = 20;

    /// <summary>Margen máximo entre los miembros y el contorno.</summary>
    public const double MaxPadding = 200;

    /// <summary>Tamaño de letra máximo del título.</summary>
    public const double MaxTitleFontSize = 100;

    private string _name;
    private string _shape;
    private double _cornerRadius;
    private double _borderThickness;
    private LineStyle _borderStyle;
    private double _padding;
    private string _titleFontFamily;
    private double _titleFontSize;
    private bool _titleIsBold;
    private int _usageCount;
    private bool _touched;

    /// <summary>Crea la copia editable de un tipo.</summary>
    /// <param name="groupType">Tipo.</param>
    /// <param name="original">Tipo tal como está en el mapa; <see langword="null"/> si es nuevo.</param>
    /// <param name="usageCount">Grupos del mapa que lo usan.</param>
    /// <param name="dialogs">Diálogos (para elegir colores).</param>
    public GroupTypeEditorItem(GroupType groupType, GroupType? original, int usageCount, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(groupType);
        ArgumentNullException.ThrowIfNull(dialogs);
        Id = groupType.Id;
        Original = original;
        _usageCount = usageCount;
        _name = groupType.Name;
        _shape = groupType.Shape;
        _cornerRadius = groupType.CornerRadius;
        _borderThickness = groupType.BorderThickness;
        _borderStyle = groupType.BorderStyle;
        _padding = groupType.Padding;
        _titleFontFamily = groupType.TitleFontFamily;
        _titleFontSize = groupType.TitleFontSize;
        _titleIsBold = groupType.TitleIsBold;
        Fill = CreateColor("Fondo del grupo", groupType.Fill, dialogs);
        BorderColor = CreateColor("Borde del grupo", groupType.BorderColor, dialogs);
        TitleColor = CreateColor("Título del grupo", groupType.TitleColor, dialogs);
    }

    /// <summary>Id del tipo (no cambia).</summary>
    public string Id { get; }

    /// <summary>Tipo tal como está en el mapa; <see langword="null"/> si se ha creado en el editor.</summary>
    public GroupType? Original { get; }

    /// <summary>Indica si es el tipo predeterminado (no se puede borrar).</summary>
    public bool IsBuiltIn => Id == BuiltInStyleIds.DefaultGroup;

    /// <summary>Indica si es nuevo (creado en el editor).</summary>
    public bool IsNew => Original is null;

    /// <summary>
    /// Indica si se aplicará algún cambio a este tipo al aceptar. Un tipo que no se ha tocado no
    /// cambia, aunque tenga valores fuera de rango (un archivo editado a mano).
    /// </summary>
    public bool IsModified => Original is null || (_touched && ToGroupType() != Original);

    /// <summary>Grupos del mapa que usan el tipo.</summary>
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
        0 => IsBuiltIn ? "Predeterminado · sin grupos" : "Sin grupos",
        1 => IsBuiltIn ? "Predeterminado · 1 grupo" : "1 grupo",
        var n => IsBuiltIn ? $"Predeterminado · {n} grupos" : $"{n} grupos",
    };

    /// <summary>Nombre.</summary>
    public string Name { get => _name; set => Set(ref _name, value ?? string.Empty); }

    /// <summary>Forma del contorno (uno de <see cref="ShapeIds.GroupShapes"/>).</summary>
    public string Shape
    {
        get => _shape;
        set
        {
            if (Set(ref _shape, value ?? ShapeIds.Rectangle))
            {
                OnPropertyChanged(nameof(HasCornerRadius));
            }
        }
    }

    /// <summary>Indica si la forma usa el radio de las esquinas.</summary>
    public bool HasCornerRadius => Shape == ShapeIds.RoundedRectangle;

    /// <summary>Radio de las esquinas del rectángulo redondeado.</summary>
    public double CornerRadius { get => _cornerRadius; set => Set(ref _cornerRadius, value); }

    /// <summary>Color de fondo, con transparencia.</summary>
    public ColorPropertyViewModel Fill { get; }

    /// <summary>Color del borde.</summary>
    public ColorPropertyViewModel BorderColor { get; }

    /// <summary>Grosor del borde (0 = sin borde).</summary>
    public double BorderThickness { get => _borderThickness; set => Set(ref _borderThickness, value); }

    /// <summary>Patrón del borde.</summary>
    public LineStyle BorderStyle { get => _borderStyle; set => Set(ref _borderStyle, value); }

    /// <summary>Margen entre los miembros y el contorno.</summary>
    public double Padding { get => _padding; set => Set(ref _padding, value); }

    /// <summary>Fuente del título.</summary>
    public string TitleFontFamily { get => _titleFontFamily; set => Set(ref _titleFontFamily, value ?? string.Empty); }

    /// <summary>Tamaño de letra del título, en puntos.</summary>
    public double TitleFontSize { get => _titleFontSize; set => Set(ref _titleFontSize, value); }

    /// <summary>Título en negrita.</summary>
    public bool TitleIsBold { get => _titleIsBold; set => Set(ref _titleIsBold, value); }

    /// <summary>Color del título.</summary>
    public ColorPropertyViewModel TitleColor { get; }

    /// <summary>Tipo con los valores actuales, para la vista previa.</summary>
    public GroupType Preview => ToGroupType();

    /// <summary>
    /// Tipo con los valores actuales. Los valores fuera de rango se acotan aquí (y no al escribirlos,
    /// para no cambiar lo que el usuario está tecleando).
    /// </summary>
    public GroupType ToGroupType()
    {
        var name = Name.Trim();
        return new GroupType
        {
            Id = Id,
            Name = name.Length == 0 ? "Sin nombre" : name,
            Shape = ShapeIds.GroupShapes.Contains(Shape) ? Shape : ShapeIds.Rectangle,
            CornerRadius = Clamp(CornerRadius, 0, 100),
            Fill = Fill.Color,
            BorderColor = BorderColor.Color,
            BorderThickness = Clamp(BorderThickness, 0, MaxBorderThickness),
            BorderStyle = BorderStyle,
            Padding = Clamp(Padding, 0, MaxPadding),
            TitleFontFamily = string.IsNullOrWhiteSpace(TitleFontFamily) ? "Segoe UI" : TitleFontFamily.Trim(),
            TitleFontSize = Clamp(TitleFontSize, 4, MaxTitleFontSize),
            TitleIsBold = TitleIsBold,
            TitleColor = TitleColor.Color,
        };
    }

    /// <summary>Copia en este tipo todos los valores de otro, salvo el Id y el nombre.</summary>
    /// <param name="source">Valores que se copian.</param>
    public void CopyStyleFrom(GroupType source)
    {
        ArgumentNullException.ThrowIfNull(source);
        Shape = source.Shape;
        CornerRadius = source.CornerRadius;
        Fill.Color = source.Fill;
        BorderColor.Color = source.BorderColor;
        BorderThickness = source.BorderThickness;
        BorderStyle = source.BorderStyle;
        Padding = source.Padding;
        TitleFontFamily = source.TitleFontFamily;
        TitleFontSize = source.TitleFontSize;
        TitleIsBold = source.TitleIsBold;
        TitleColor.Color = source.TitleColor;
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
