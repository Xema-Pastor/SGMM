using SGMM.App.Mvvm;
using SGMM.Core.Model;

namespace SGMM.App.ViewModels;

/// <summary>
/// Una disposición en el menú Disposición, con su marca de verificación: la del mapa o la de las
/// ramas seleccionadas.
/// </summary>
/// <param name="kind">Disposición; <see langword="null"/> para «Como el mapa» (la rama no tiene una propia).</param>
/// <param name="name">Nombre visible.</param>
public sealed class LayoutChoice(LayoutKind? kind, string name) : ObservableObject
{
    private bool _isChecked;

    /// <summary>Disposición; <see langword="null"/> para «Como el mapa».</summary>
    public LayoutKind? Kind { get; } = kind;

    /// <summary>Nombre visible.</summary>
    public string Name { get; } = name;

    /// <summary>Si es la disposición actual.</summary>
    public bool IsChecked
    {
        get => _isChecked;
        set => SetProperty(ref _isChecked, value);
    }

    /// <summary>Nombre visible de cada disposición, en el orden del menú.</summary>
    public static IReadOnlyList<(LayoutKind Kind, string Name)> Names { get; } =
    [
        (LayoutKind.Free, "_Libre"),
        (LayoutKind.MindMap, "_Mapa mental"),
        (LayoutKind.HorizontalTree, "Árbol _horizontal"),
        (LayoutKind.VerticalTree, "Árbol _vertical"),
        (LayoutKind.OrgChart, "_Organigrama"),
        (LayoutKind.Fishbone, "_Espina de pez"),
        (LayoutKind.Radial, "_Radial (burbujas)"),
    ];

    /// <inheritdoc />
    public override string ToString() => Name;
}
