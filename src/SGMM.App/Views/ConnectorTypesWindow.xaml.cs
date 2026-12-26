using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Ventana Formato &gt; Tipos de conector. El code-behind solo cierra la ventana cuando el ViewModel lo pide.
/// </summary>
public partial class ConnectorTypesWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public ConnectorTypesWindow(ConnectorTypesViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => TypeList.Focus();
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted)
    {
        // Antes de cerrar, el cuadro de texto con el foco pasa su valor al ViewModel (la fuente se
        // actualiza al perder el foco, y Intro acepta sin quitárselo).
        if (accepted && Keyboard.FocusedElement is TextBox box)
        {
            box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        }

        DialogResult = accepted;
    }
}
