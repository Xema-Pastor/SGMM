using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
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
    private DocumentViewModel? _document;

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
        viewModel.SwitchPaneRequested += (_, _) => SwitchPane();
        Canvas.ShortcutRequested += (_, e) => viewModel.TryExecuteShortcut(e.Chord, KeyboardContext.Map);
        Loaded += (_, _) => Canvas.Focus();
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.Theme))
            {
                ApplyTheme(viewModel.Theme);
            }

            if (e.PropertyName == nameof(MainViewModel.Document))
            {
                AttachDocument(viewModel.Document);
            }
        };
        ApplyTheme(viewModel.Theme);
        AttachDocument(viewModel.Document);
    }

    /// <summary>Escucha las peticiones visuales del documento abierto (editar la etiqueta de un conector).</summary>
    private void AttachDocument(DocumentViewModel document)
    {
        if (_document is not null)
        {
            _document.ConnectorLabelEditRequested -= OnConnectorLabelEditRequested;
        }

        _document = document;
        _document.ConnectorLabelEditRequested += OnConnectorLabelEditRequested;
    }

    private void OnConnectorLabelEditRequested(object? sender, EventArgs e)
    {
        // El cuadro aparece con la selección del conector: se espera a que se muestre para darle el foco.
        Dispatcher.BeginInvoke(() =>
        {
            ConnectorLabelBox.Focus();
            ConnectorLabelBox.SelectAll();
        }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void OnIconDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // Doble clic en un icono del panel: se asocia a los nodos seleccionados o, sin selección, se inserta libre.
        var panel = _viewModel.IconsPanel;
        var command = panel.AssociateCommand.CanExecute(null) ? panel.AssociateCommand : panel.InsertFreeCommand;
        if (command.CanExecute(null))
        {
            command.Execute(null);
            Canvas.Focus();
        }

        e.Handled = true;
    }

    private void OnPanelTextBoxKeyDown(object sender, KeyEventArgs e)
    {
        // Intro aplica lo escrito (etiqueta o número del panel) y devuelve el teclado al lienzo; Escape lo descarta.
        if (e.Key == Key.Enter && sender is TextBox box)
        {
            box.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            Canvas.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && sender is TextBox cancelled)
        {
            cancelled.GetBindingExpression(TextBox.TextProperty)?.UpdateTarget();
            Canvas.Focus();
            e.Handled = true;
        }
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

    /// <summary>F6: del lienzo al primer control del panel lateral, y desde el panel (o cualquier otro sitio) al lienzo.</summary>
    private void SwitchPane()
    {
        if (Canvas.IsKeyboardFocusWithin)
        {
            SidePanel.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
        else
        {
            Canvas.Focus();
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
