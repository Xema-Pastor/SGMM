using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using SGMM.App.Shortcuts;
using SGMM.App.ViewModels;

namespace SGMM.App;

/// <summary>
/// Ventana principal. El code-behind solo conecta peticiones visuales del ViewModel (ajustar el
/// zoom, cerrar) con la vista; la lógica vive en <see cref="MainViewModel"/>.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    /// <summary>Crea la ventana con su ViewModel.</summary>
    /// <param name="viewModel">ViewModel de la ventana.</param>
    public MainWindow(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        viewModel.FitToWindowRequested += (_, _) => Canvas.FitToWindow();
        viewModel.CloseRequested += (_, _) => Close();
        Canvas.ShortcutRequested += (_, e) => viewModel.TryExecuteShortcut(e.Chord, KeyboardContext.Map);
        Loaded += (_, _) => Canvas.Focus();
    }

    /// <summary>
    /// Atajos de teclado: cada tecla que no ha gestionado ningún control (el cuadro de texto de un nodo,
    /// un menú abierto…) se pasa al ViewModel con el contexto en el que se ha pulsado.
    /// </summary>
    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled)
        {
            return;
        }

        KeyboardContext context;
        if (Keyboard.FocusedElement is TextBoxBase || Canvas.IsEditingText)
        {
            context = KeyboardContext.Typing;
        }
        else if (Canvas.IsKeyboardFocused && !Canvas.IsGestureActive)
        {
            context = KeyboardContext.Map;
        }
        else
        {
            context = KeyboardContext.Other;
        }

        if (_viewModel.TryExecuteShortcut(KeyChord.FromEvent(e), context))
        {
            e.Handled = true;
        }
    }

    private void OnFileMenuOpened(object sender, RoutedEventArgs e)
    {
        // Solo al abrir el propio menú Archivo, no sus submenús (el evento sube desde ellos).
        if (ReferenceEquals(e.OriginalSource, sender))
        {
            _viewModel.RefreshRecentFiles();
        }
    }

    /// <inheritdoc />
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (!e.Cancel && !_viewModel.ConfirmDiscardChanges())
        {
            e.Cancel = true;
        }
    }
}
