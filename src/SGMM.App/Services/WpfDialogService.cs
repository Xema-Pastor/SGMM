using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;
using SGMM.Core.Styles;
using SGMM.App.ViewModels;
using SGMM.App.Views;

namespace SGMM.App.Services;

/// <summary>Diálogos estándar de Windows.</summary>
/// <param name="owner">Ventana propietaria de los diálogos.</param>
public sealed class WpfDialogService(Func<Window?> owner) : IDialogService
{
    private const string Caption = "SGMM";
    private const string Filter = "Mapas SGMM (*.tmm)|*.tmm|Todos los archivos (*.*)|*.*";
    private const string StyleFilter = "Bibliotecas de estilos SGMM (*.tmmstyle)|*.tmmstyle|Todos los archivos (*.*)|*.*";

    private Window? _activeWindow;

    /// <inheritdoc />
    public string? AskOpenPath()
    {
        var dialog = new OpenFileDialog { Filter = Filter, Title = "Abrir mapa" };
        return dialog.ShowDialog(owner()) == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string? AskSavePath(string suggestedFileName, string? initialDirectory)
    {
        var dialog = new SaveFileDialog
        {
            Filter = Filter,
            Title = "Guardar mapa como",
            FileName = suggestedFileName,
            DefaultExt = ".tmm",
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (!string.IsNullOrEmpty(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog(owner()) == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public SaveChangesAnswer AskSaveChanges(string documentName)
    {
        var result = Show(
            $"¿Quiere guardar los cambios de «{documentName}»?\n\nSi no los guarda, se perderán.",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);
        return result switch
        {
            MessageBoxResult.Yes => SaveChangesAnswer.Save,
            MessageBoxResult.No => SaveChangesAnswer.Discard,
            _ => SaveChangesAnswer.Cancel,
        };
    }

    /// <inheritdoc />
    public RecoveryAnswer AskRecover(RecoverableMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var savedAt = map.SavedAt.ToLocalTime().ToString("g", System.Globalization.CultureInfo.CurrentCulture);
        var original = map.OriginalPath is { } path ? $"\n\nArchivo: {path}" : string.Empty;
        var result = Show(
            $"SGMM no se cerró correctamente la última vez. Hay una copia de recuperación de «{map.DisplayName}» del {savedAt}.{original}\n\n" +
            "¿Quiere recuperarla?\n\n" +
            "• Sí: abre la copia. Revísela y guárdela.\n" +
            "• No: borra la copia.\n" +
            "• Cancelar: la conserva y se lo volverá a preguntar la próxima vez que abra SGMM.",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);
        return result switch
        {
            MessageBoxResult.Yes => RecoveryAnswer.Recover,
            MessageBoxResult.No => RecoveryAnswer.Discard,
            _ => RecoveryAnswer.Later,
        };
    }

    /// <inheritdoc />
    public bool Confirm(string message) =>
        Show(message, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <inheritdoc />
    public void ShowError(string message) => Show(message, MessageBoxButton.OK, MessageBoxImage.Error);

    /// <inheritdoc />
    public void ShowInfo(string title, string message)
    {
        var window = _activeWindow ?? owner();
        if (window is null)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show(window, message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    /// <inheritdoc />
    public void ShowAbout(AboutViewModel viewModel)
    {
        var window = new AboutWindow(viewModel) { Owner = owner() };
        _activeWindow = window;
        try
        {
            window.ShowDialog();
        }
        finally
        {
            _activeWindow = null;
        }
    }

    /// <inheritdoc />
    public void ShowKeyboardShortcuts(ShortcutsViewModel viewModel)
    {
        var window = new ShortcutsWindow(viewModel) { Owner = owner() };
        _activeWindow = window;
        try
        {
            window.ShowDialog();
        }
        finally
        {
            _activeWindow = null;
        }
    }

    /// <inheritdoc />
    public bool ShowNodeTypes(NodeTypesViewModel viewModel) => ShowDialog(new NodeTypesWindow(viewModel));

    /// <inheritdoc />
    public bool ShowConnectorTypes(ConnectorTypesViewModel viewModel) => ShowDialog(new ConnectorTypesWindow(viewModel));

    /// <inheritdoc />
    public bool ShowGroupTypes(GroupTypesViewModel viewModel) => ShowDialog(new GroupTypesWindow(viewModel));

    /// <inheritdoc />
    public bool ShowGeneralSettings(GeneralSettingsViewModel viewModel) => ShowDialog(new GeneralSettingsWindow(viewModel));

    /// <inheritdoc />
    public bool ShowStyleLibraries(StyleLibrariesViewModel viewModel) => ShowDialog(new StyleLibrariesWindow(viewModel));

    /// <inheritdoc />
    public bool ShowStyleLibraryProperties(StyleLibraryPropertiesViewModel viewModel) => ShowDialog(new StyleLibraryPropertiesWindow(viewModel));

    /// <inheritdoc />
    public bool ShowLayoutSpacing(LayoutSpacingViewModel viewModel) => ShowDialog(new LayoutSpacingWindow(viewModel));

    /// <inheritdoc />
    public bool ShowOptions(OptionsViewModel viewModel) => ShowDialog(new OptionsWindow(viewModel));

    /// <inheritdoc />
    public bool ShowLink(LinkDialogViewModel viewModel) => ShowDialog(new LinkWindow(viewModel));

    /// <inheritdoc />
    public string? AskLinkFilePath(string? initialDirectory)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Todos los archivos (*.*)|*.*",
            Title = "Elegir el archivo del vínculo",
            DereferenceLinks = false,
        };
        if (!string.IsNullOrEmpty(initialDirectory) && System.IO.Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog(_activeWindow ?? owner()) == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string? AskImagePath()
    {
        var dialog = new OpenFileDialog { Filter = ImageFormats.OpenFilter, Title = "Insertar imagen" };
        return dialog.ShowDialog(_activeWindow ?? owner()) == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string? AskOpenStyleLibraryPath()
    {
        var dialog = new OpenFileDialog { Filter = StyleFilter, Title = "Importar biblioteca de estilos" };
        return dialog.ShowDialog(_activeWindow ?? owner()) == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string? AskSaveStyleLibraryPath(string suggestedFileName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = StyleFilter,
            Title = "Exportar biblioteca de estilos",
            FileName = suggestedFileName,
            DefaultExt = ".tmmstyle",
            AddExtension = true,
            OverwritePrompt = true,
        };
        return dialog.ShowDialog(_activeWindow ?? owner()) == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public string? AskFolder(string title, string? initialFolder)
    {
        var dialog = new OpenFolderDialog { Title = title };
        if (!string.IsNullOrEmpty(initialFolder) && System.IO.Directory.Exists(initialFolder))
        {
            dialog.InitialDirectory = initialFolder;
        }

        return dialog.ShowDialog(_activeWindow ?? owner()) == true ? dialog.FolderName : null;
    }

    /// <inheritdoc />
    public ColorRgba? PickColor(ColorRgba initial)
    {
        var window = _activeWindow ?? owner();
        var handle = window is null ? IntPtr.Zero : new WindowInteropHelper(window).Handle;
        return ColorDialog.Show(handle, initial);
    }

    /// <inheritdoc />
    public bool ShowExport(ExportDialogViewModel viewModel) => ShowDialog(new ExportWindow(viewModel));

    /// <inheritdoc />
    public string? AskExportPath(Export.ExportFormat format, string suggestedFileName, string? initialDirectory)
    {
        var extension = Export.MapExporter.ExtensionOf(format);
        var description = format switch
        {
            Export.ExportFormat.Png => "Imagen PNG",
            Export.ExportFormat.Jpeg => "Imagen JPEG",
            Export.ExportFormat.Bmp => "Imagen BMP",
            Export.ExportFormat.Tiff => "Imagen TIFF",
            Export.ExportFormat.Svg => "Dibujo SVG",
            _ => "Documento PDF",
        };
        var patterns = format switch
        {
            Export.ExportFormat.Jpeg => "*.jpg;*.jpeg",
            Export.ExportFormat.Tiff => "*.tif;*.tiff",
            _ => "*" + extension,
        };
        var dialog = new SaveFileDialog
        {
            Filter = $"{description} ({patterns})|{patterns}|Todos los archivos (*.*)|*.*",
            Title = "Exportar",
            FileName = suggestedFileName,
            DefaultExt = extension,
            AddExtension = true,
            OverwritePrompt = true,
        };
        if (!string.IsNullOrEmpty(initialDirectory) && System.IO.Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog(_activeWindow ?? owner()) == true ? dialog.FileName : null;
    }

    /// <inheritdoc />
    public bool ShowPrintPreview(PrintPreviewViewModel viewModel) => ShowDialog(new PrintPreviewWindow(viewModel));

    private bool ShowDialog(Window window)
    {
        var previous = _activeWindow;
        window.Owner = previous ?? owner();
        _activeWindow = window;
        try
        {
            return window.ShowDialog() == true;
        }
        finally
        {
            _activeWindow = previous;
        }
    }

    private MessageBoxResult Show(string message, MessageBoxButton buttons, MessageBoxImage image)
    {
        // Con la ventana de atajos abierta, los mensajes se muestran sobre ella.
        var window = _activeWindow ?? owner();
        return window is null
            ? MessageBox.Show(message, Caption, buttons, image)
            : MessageBox.Show(window, message, Caption, buttons, image);
    }
}
