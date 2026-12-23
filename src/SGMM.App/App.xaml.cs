using System.IO;
using System.Windows;
using System.Windows.Threading;
using SGMM.App.Services;
using SGMM.App.Shortcuts;
using SGMM.App.ViewModels;
using SGMM.App.Views;

namespace SGMM.App;

/// <summary>
/// Punto de entrada de la aplicación WPF: crea los servicios, el ViewModel y la ventana principal.
/// </summary>
public partial class App : Application
{
    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var dialogs = new WpfDialogService(() => MainWindow);
        var viewModel = new MainViewModel(dialogs, new RecentFilesStore(), new NodeMeasurer(), new KeyMapStore());
        var window = new MainWindow(viewModel);
        MainWindow = window;
        window.Show();

        // Archivo pasado al arrancar (por ejemplo, al abrir un .tmm desde el Explorador).
        if (e.Args.Length > 0 && File.Exists(e.Args[0]))
        {
            viewModel.OpenFile(e.Args[0]);
        }
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        // Un error inesperado no debe cerrar la aplicación y hacer perder el trabajo sin guardar.
        MessageBox.Show(
            MainWindow,
            $"Se ha producido un error inesperado. Guarde su trabajo con otro nombre y reinicie SGMM si nota algún problema.\n\n{e.Exception.Message}",
            "SGMM",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
