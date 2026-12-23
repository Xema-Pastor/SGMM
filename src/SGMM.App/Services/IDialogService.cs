namespace SGMM.App.Services;

/// <summary>Respuesta a la pregunta de guardar los cambios pendientes.</summary>
public enum SaveChangesAnswer
{
    /// <summary>Guardar y continuar.</summary>
    Save,

    /// <summary>Descartar los cambios y continuar.</summary>
    Discard,

    /// <summary>No continuar.</summary>
    Cancel,
}

/// <summary>
/// Diálogos que necesitan los ViewModels, sin que estos conozcan las ventanas de WPF.
/// </summary>
public interface IDialogService
{
    /// <summary>Pide al usuario un archivo para abrir.</summary>
    /// <returns>La ruta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskOpenPath();

    /// <summary>Pide al usuario dónde guardar.</summary>
    /// <param name="suggestedFileName">Nombre propuesto, sin carpeta.</param>
    /// <param name="initialDirectory">Carpeta inicial, si se conoce.</param>
    /// <returns>La ruta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskSavePath(string suggestedFileName, string? initialDirectory);

    /// <summary>Pregunta si se guardan los cambios del documento antes de cerrarlo.</summary>
    /// <param name="documentName">Nombre del documento.</param>
    SaveChangesAnswer AskSaveChanges(string documentName);

    /// <summary>Pide confirmación para continuar con una acción.</summary>
    /// <param name="message">Pregunta.</param>
    /// <returns><see langword="true"/> si el usuario acepta.</returns>
    bool Confirm(string message);

    /// <summary>Muestra un error.</summary>
    /// <param name="message">Mensaje.</param>
    void ShowError(string message);

    /// <summary>Muestra un mensaje informativo.</summary>
    /// <param name="title">Título.</param>
    /// <param name="message">Mensaje.</param>
    void ShowInfo(string title, string message);

    /// <summary>Muestra la ventana Atajos de teclado y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel de la ventana.</param>
    void ShowKeyboardShortcuts(ViewModels.ShortcutsViewModel viewModel);
}
