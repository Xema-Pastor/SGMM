using System.Windows;
using System.Windows.Controls;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Diálogo Insertar vínculo (Ctrl+L). El code-behind solo cierra la ventana cuando el ViewModel lo
/// pide y pone el foco en el campo de la clase de vínculo elegida.
/// </summary>
public partial class LinkWindow : Window
{
    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public LinkWindow(LinkDialogViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => FocusField(viewModel.Kind switch
        {
            LinkTargetKind.Web => UrlBox,
            LinkTargetKind.Node => FilterBox,
            _ => PathBox,
        });
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private static void FocusField(TextBox box)
    {
        box.Focus();
        box.SelectAll();
    }

    private void OnCloseRequested(object? sender, bool accepted) => DialogResult = accepted;
}
