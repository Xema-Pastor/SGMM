using System.Windows;
using Microsoft.Win32;

namespace SGMM.App.Services;

/// <summary>Diálogos estándar de Windows.</summary>
/// <param name="owner">Ventana propietaria de los diálogos.</param>
public sealed class WpfDialogService(Func<Window?> owner) : IDialogService
{
    private const string Caption = "SGMM";
    private const string Filter = "Mapas SGMM (*.tmm)|*.tmm|Todos los archivos (*.*)|*.*";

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
    public bool Confirm(string message) =>
        Show(message, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <inheritdoc />
    public void ShowError(string message) => Show(message, MessageBoxButton.OK, MessageBoxImage.Error);

    /// <inheritdoc />
    public void ShowInfo(string title, string message)
    {
        var window = owner();
        if (window is null)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show(window, message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private MessageBoxResult Show(string message, MessageBoxButton buttons, MessageBoxImage image)
    {
        var window = owner();
        return window is null
            ? MessageBox.Show(message, Caption, buttons, image)
            : MessageBox.Show(window, message, Caption, buttons, image);
    }
}
