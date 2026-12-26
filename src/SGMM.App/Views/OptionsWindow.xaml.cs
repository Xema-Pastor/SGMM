using System.Windows;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Ventana Herramientas &gt; Opciones. El code-behind solo cierra la ventana cuando el ViewModel lo pide
/// y pone el foco en el primer campo.
/// </summary>
public partial class OptionsWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public OptionsWindow(OptionsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) =>
        {
            MaxSizeBox.Focus();
            MaxSizeBox.SelectAll();
        };
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;
}
