using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using SGMM.App.Icons;

namespace SGMM.App.Views;

/// <summary>
/// Convierte un <see cref="IconDefinition"/> en una imagen para el panel de iconos, con el color del
/// texto del tema activo.
/// </summary>
public sealed class IconPreviewConverter : IValueConverter
{
    private const double PreviewSize = 24;

    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not IconDefinition icon)
        {
            return null;
        }

        var color = Application.Current?.TryFindResource("TextFillColorPrimaryBrush") is SolidColorBrush brush
            ? brush.Color
            : SystemColors.ControlTextColor;
        return IconRenderer.ToImage(icon, PreviewSize, color);
    }

    /// <inheritdoc />
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Binding.DoNothing;
}
