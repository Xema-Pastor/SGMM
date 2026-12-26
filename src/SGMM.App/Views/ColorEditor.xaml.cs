using System.Windows;
using System.Windows.Controls;

namespace SGMM.App.Views;

/// <summary>
/// Editor de un color (<see cref="ViewModels.ColorPropertyViewModel"/>). El code-behind solo cierra
/// la paleta al elegir un color.
/// </summary>
public partial class ColorEditor : UserControl
{
    /// <summary>Crea el editor.</summary>
    public ColorEditor()
    {
        InitializeComponent();
    }

    private void OnSwatchClick(object sender, RoutedEventArgs e) => SwatchButton.IsChecked = false;

    private void OnPopupClosed(object? sender, EventArgs e) => SwatchButton.IsChecked = false;
}
