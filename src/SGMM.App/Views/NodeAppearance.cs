using System.Windows;
using System.Windows.Media;

namespace SGMM.App.Views;

/// <summary>
/// Colores y trazos fijos del lienzo que no dependen del mapa: ramas, rectángulo de selección,
/// resaltes de destino e indicador de rama plegada. El aspecto de los nodos lo dan sus tipos
/// (<see cref="NodeRenderer"/>), y el fondo y el color de selección, la configuración general del mapa.
/// </summary>
internal static class NodeAppearance
{
    public static readonly Typeface UiTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    public static readonly Pen BranchPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x7F, 0x95, 0xB8))), 1.6));
    public static readonly Pen FreeConnectorPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x9A, 0x9A, 0x9A))), 1.4) { DashStyle = DashStyles.Dash });
    public static readonly Brush RubberBandFill = Frozen(new SolidColorBrush(Color.FromArgb(0x26, 0x33, 0x7A, 0xD6)));
    public static readonly Pen RubberBandPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x33, 0x7A, 0xD6))), 1));

    /// <summary>Resalte del nodo de destino válido (nuevo padre o destino de una conexión).</summary>
    public static readonly Pen TargetPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x2E, 0x9E, 0x5B))), 3));
    public static readonly Brush TargetFill = Frozen(new SolidColorBrush(Color.FromArgb(0x26, 0x2E, 0x9E, 0x5B)));

    /// <summary>Resalte de un destino no válido (por ejemplo, un descendiente: se crearía un ciclo).</summary>
    public static readonly Pen InvalidTargetPen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0xD1, 0x34, 0x38))), 2.5) { DashStyle = DashStyles.Dash });

    /// <summary>Indicador de rama plegada: círculo con el número de nodos ocultos.</summary>
    public static readonly Brush FoldBadgeFill = Brushes.White;
    public static readonly Brush FoldBadgeText = Frozen(new SolidColorBrush(Color.FromRgb(0x1F, 0x4E, 0x79)));
    public static readonly Pen FoldBadgeBorder = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x4A, 0x6F, 0xA5))), 1.25));

    /// <summary>Línea de vista previa de la rama o la conexión que se va a crear.</summary>
    public static readonly Pen PreviewLinePen = Frozen(new Pen(Frozen(new SolidColorBrush(Color.FromRgb(0x2E, 0x9E, 0x5B))), 2) { DashStyle = DashStyles.Dash });

    /// <summary>Grosor del resalte de los nodos seleccionados.</summary>
    public const double SelectionThickness = 2.5;

    /// <summary>Resalte de selección con el color de la configuración general.</summary>
    /// <param name="color">Color de selección.</param>
    public static (Pen Pen, Brush Fill) SelectionOf(Color color)
    {
        var brush = Frozen(new SolidColorBrush(color));
        var fill = Frozen(new SolidColorBrush(Color.FromArgb((byte)(0x22 * color.A / 255), color.R, color.G, color.B)));
        return (Frozen(new Pen(brush, SelectionThickness)), fill);
    }

    public static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }
}
