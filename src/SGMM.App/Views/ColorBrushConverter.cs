using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using SGMM.Core.Styles;

namespace SGMM.App.Views;

/// <summary>Convierte un <see cref="ColorRgba"/> del modelo en un pincel para mostrarlo en la interfaz.</summary>
public sealed class ColorBrushConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is ColorRgba color ? NodeRenderer.BrushOf(color) ?? Brushes.Transparent : Brushes.Transparent;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
