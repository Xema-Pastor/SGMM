using System.ComponentModel;
using System.Windows;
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
        Loaded += (_, _) => Canvas.Focus();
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
