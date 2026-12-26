using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Ventana Formato &gt; Configuración general. El code-behind solo cierra la ventana cuando el
/// ViewModel lo pide.
/// </summary>
public partial class GeneralSettingsWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public GeneralSettingsWindow(GeneralSettingsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted)
    {
        // Antes de cerrar, el cuadro de texto con el foco pasa su valor al ViewModel.
        if (accepted && Keyboard.FocusedElement is TextBox box)
        {
            box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }

        DialogResult = accepted;
    }
}
