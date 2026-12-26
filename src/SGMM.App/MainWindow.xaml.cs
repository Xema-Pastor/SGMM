using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using SGMM.App.Shortcuts;
using SGMM.App.ViewModels;
using SGMM.Core.Styles;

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
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Theme))
            {
                ApplyTheme(viewModel.Theme);
            }
        };
        ApplyTheme(viewModel.Theme);
    }

    /// <summary>Aplica el tema claro u oscuro de la configuración general del mapa a toda la aplicación.</summary>
    private static void ApplyTheme(MenuTheme theme)
    {
        // WPF0001: Application.ThemeMode (tema Fluent claro u oscuro, incluido en .NET) sigue marcado
        // como «en evaluación». Es la única forma de tener tema oscuro sin una librería externa ni
        // reescribir los estilos de todos los controles. Si cambia en una versión de .NET, solo hay
        // que tocar este método.
#pragma warning disable WPF0001
        var mode = theme switch
        {
            MenuTheme.Light => ThemeMode.Light,
            MenuTheme.Dark => ThemeMode.Dark,
            _ => ThemeMode.System,
        };
        if (Application.Current is { } app && app.ThemeMode != mode)
        {
            app.ThemeMode = mode;
        }
#pragma warning restore WPF0001
    }

    private void OnNodeTypeDropDownClosed(object? sender, EventArgs e)
    {
        // Tras elegir un tipo en el panel, el teclado vuelve al lienzo (Tab, Intro, flechas…).
        Canvas.Focus();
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
