using System.Windows;
using System.Windows.Input;
using SGMM.App.Shortcuts;
using SGMM.App.ViewModels;

namespace SGMM.App.Views;

/// <summary>
/// Ventana Ayuda &gt; Atajos de teclado. El code-behind solo traduce las teclas pulsadas en el cuadro
/// «Nuevo atajo» a una combinación para el ViewModel y cierra la ventana cuando este lo pide.
/// </summary>
public partial class ShortcutsWindow : Window
{
    private readonly ShortcutsViewModel _viewModel;

    /// <summary>Crea la ventana.</summary>
    /// <param name="viewModel">ViewModel.</param>
    public ShortcutsWindow(ShortcutsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        viewModel.CloseRequested += OnCloseRequested;
        Loaded += (_, _) => SearchBox.Focus();
        Closed += (_, _) => viewModel.CloseRequested -= OnCloseRequested;
    }

    private void OnCloseRequested(object? sender, bool accepted)
    {
        DialogResult = accepted;
    }

    private void OnCapturePreviewKeyDown(object sender, KeyEventArgs e)
    {
        var chord = KeyChord.FromEvent(e);
        if (chord.Key == Key.Escape && chord.Modifiers == ModifierKeys.None)
        {
            // Esc sigue cerrando la ventana (Cancelar).
            return;
        }

        // Cualquier otra tecla, incluidas Tab y Enter, se toma como el atajo pulsado.
        _viewModel.CapturedChord = chord;
        e.Handled = true;
    }
}
