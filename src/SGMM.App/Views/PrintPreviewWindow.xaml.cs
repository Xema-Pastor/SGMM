using System.Windows;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Vista previa de Archivo &gt; Imprimir: opciones de página a la izquierda y las páginas a la derecha.
/// El code-behind solo cierra la ventana cuando el ViewModel lo pide y pone el foco en Imprimir.
/// </summary>
public partial class PrintPreviewWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public PrintPreviewWindow(PrintPreviewViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => PrintButton.Focus();
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool printed) => DialogResult = printed;
}
