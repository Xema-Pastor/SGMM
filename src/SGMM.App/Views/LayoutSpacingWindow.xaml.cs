using System.Windows;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Diálogo de la separación entre nodos (Disposición &gt; Separación). El code-behind solo cierra la
/// ventana cuando el ViewModel lo pide y pone el foco en el primer campo.
/// </summary>
public partial class LayoutSpacingWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public LayoutSpacingWindow(LayoutSpacingViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) =>
        {
            HorizontalBox.Focus();
            HorizontalBox.SelectAll();
        };
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;
}
