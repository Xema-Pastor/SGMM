using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using SGMM.App.Icons;
using SGMM.App.Shapes;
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

        // Las vinculaciones de WPF convierten números con el idioma del elemento (en-US si no se
        // indica): así «1,5» se entiende como en el resto de Windows.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        var dialogs = new WpfDialogService(() => MainWindow);
        var viewModel = new MainViewModel(
            dialogs,
            new RecentFilesStore(),
            new NodeMeasurer(),
            new KeyMapStore(),
            CreateStyleOptions(),
            new StyleLibraryStore(ExampleStyleLibraries.Load()),
            CreateMediaServices(),
            new ShellLinkLauncher(),
            new WpfMapPrinter());
        var window = new MainWindow(viewModel);
        MainWindow = window;
        window.Show();

        // Archivo pasado al arrancar (por ejemplo, al abrir un .tmm desde el Explorador).
        if (e.Args.Length > 0 && File.Exists(e.Args[0]))
        {
            viewModel.OpenFile(e.Args[0]);
        }
    }

    /// <summary>Biblioteca de iconos (Tabler: subconjunto incluido y descarga opcional), lector de imágenes y preferencias.</summary>
    private static MediaServices CreateMediaServices()
    {
        var tabler = new TablerIconProvider();
        return new MediaServices(new IconCatalog([tabler]), new ImageDecoder(), new AppPreferencesStore())
        {
            Downloads = new TablerDownloadService(tabler),
        };
    }

    /// <summary>Formas del registro y fuentes instaladas, para el editor de tipos de nodo.</summary>
    private static StyleOptions CreateStyleOptions()
    {
        var shapes = ShapeRegistry.Default.All.Select(s => new Option<string>(s.Id, s.DisplayName)).ToList();
        var language = XmlLanguage.GetLanguage(CultureInfo.CurrentUICulture.IetfLanguageTag);
        var fonts = Fonts.SystemFontFamilies
            .Select(f => f.FamilyNames.TryGetValue(language, out var name) ? name : f.Source)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        return new StyleOptions(shapes, fonts);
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
