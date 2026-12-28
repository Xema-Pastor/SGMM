using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using SGMM.App.Icons;
using SGMM.App.Shapes;
using System.Windows.Threading;
using SGMM.App.Services;
using SGMM.App.Services.Access;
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

        // Validación de acceso TYPSA (docs/adr/0007-validacion-acceso.md): hoy desactivada en la
        // configuración del despliegue, así que se arranca directamente sin llamar al validador.
        if (AccessValidation.IsEnabled)
        {
            _ = StartAfterAccessCheckAsync(e.Args);
        }
        else
        {
            Start(e.Args);
        }
    }

    /// <summary>Validador de acceso que se usa cuando la validación está activada.</summary>
    private static IAccessValidator CreateAccessValidator() => new NoOpAccessValidator();

    private async Task StartAfterAccessCheckAsync(string[] args)
    {
        var request = AccessRequest.ForCurrentUser(SGMM.Persistence.TmmFormat.ApplicationVersion);
        var result = await AccessValidation.CheckAsync(enabled: true, CreateAccessValidator(), request);
        if (!result.IsAllowed)
        {
            MessageBox.Show(
                result.Message ?? "No tiene permiso para usar SGMM.",
                "SGMM",
                MessageBoxButton.OK,
                MessageBoxImage.Stop);
            Shutdown(1);
            return;
        }

        Start(args);
    }

    /// <summary>Cada cuánto se comprueba si toca guardar una copia de recuperación.</summary>
    private static readonly TimeSpan AutoSaveCheckInterval = TimeSpan.FromSeconds(30);

    private void Start(string[] args)
    {
        var preferences = new AppPreferencesStore();

        // Las bibliotecas de formas se registran antes de leer la lista de formas (CreateStyleOptions).
        ExperimentalShapes.Register(ShapeRegistry.Default, preferences.Current);

        var dialogs = new WpfDialogService(() => MainWindow);
        var viewModel = new MainViewModel(
            dialogs,
            new RecentFilesStore(),
            new NodeMeasurer(),
            new KeyMapStore(),
            CreateStyleOptions(),
            new StyleLibraryStore(ExampleStyleLibraries.Load()),
            CreateMediaServices(preferences),
            new ShellLinkLauncher(),
            new WpfMapPrinter(),
            new RecoveryStore());
        var window = new MainWindow(viewModel);
        MainWindow = window;
        window.Show();

        // Recuperación automática: copia periódica de los cambios sin guardar, que se borra al cerrar con normalidad.
        var autoSave = new DispatcherTimer { Interval = AutoSaveCheckInterval };
        autoSave.Tick += (_, _) => viewModel.AutoSaveTick();
        autoSave.Start();
        window.Closed += (_, _) =>
        {
            autoSave.Stop();
            viewModel.EndRecoverySession();
        };

        // Si la última vez SGMM no se cerró bien, primero se ofrece recuperar el mapa; si se recupera,
        // no se abre el archivo pasado al arrancar (por ejemplo, al abrir un .tmm desde el Explorador).
        if (!viewModel.OfferRecovery() && args.Length > 0 && File.Exists(args[0]))
        {
            viewModel.OpenFile(args[0]);
        }
    }

    /// <summary>Biblioteca de iconos (Tabler: subconjunto incluido y descarga opcional), lector de imágenes y preferencias.</summary>
    private static MediaServices CreateMediaServices(AppPreferencesStore preferences)
    {
        var tabler = new TablerIconProvider();
        return new MediaServices(new IconCatalog([tabler]), new ImageDecoder(), preferences)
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
