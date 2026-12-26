using System.Windows;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Diálogo Propiedades de una biblioteca de estilos. El code-behind solo cierra la ventana cuando el
/// ViewModel lo pide y pone el foco en el nombre.
/// </summary>
public partial class StyleLibraryPropertiesWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public StyleLibraryPropertiesWindow(StyleLibraryPropertiesViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;
}
