using System.Windows;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Diálogo Archivo &gt; Exportar. El code-behind solo cierra la ventana cuando el ViewModel lo pide y
/// pone el foco en el formato.
/// </summary>
public partial class ExportWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public ExportWindow(ExportDialogViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => FormatBox.Focus();
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;
}
