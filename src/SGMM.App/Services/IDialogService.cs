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

/// <summary>Respuesta a la pregunta de recuperar un mapa tras un cierre inesperado.</summary>
public enum RecoveryAnswer
{
    /// <summary>Abrir la copia de recuperación.</summary>
    Recover,

    /// <summary>Borrar la copia.</summary>
    Discard,

    /// <summary>Conservar la copia y volver a preguntar la próxima vez.</summary>
    Later,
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

    /// <summary>Pregunta si se recupera la copia de un mapa que quedó sin guardar al cerrarse SGMM de forma inesperada.</summary>
    /// <param name="map">Copia de recuperación.</param>
    RecoveryAnswer AskRecover(RecoverableMap map);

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

    /// <summary>Muestra la ventana Acerca de y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel de la ventana.</param>
    void ShowAbout(ViewModels.AboutViewModel viewModel);

    /// <summary>Muestra la ventana Atajos de teclado y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel de la ventana.</param>
    void ShowKeyboardShortcuts(ViewModels.ShortcutsViewModel viewModel);

    /// <summary>Muestra el editor de tipos de nodo y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel del editor.</param>
    /// <returns><see langword="true"/> si el usuario acepta los cambios.</returns>
    bool ShowNodeTypes(ViewModels.NodeTypesViewModel viewModel);

    /// <summary>Muestra el editor de tipos de conector y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel del editor.</param>
    /// <returns><see langword="true"/> si el usuario acepta los cambios.</returns>
    bool ShowConnectorTypes(ViewModels.ConnectorTypesViewModel viewModel);

    /// <summary>Muestra el editor de tipos de grupo y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel del editor.</param>
    /// <returns><see langword="true"/> si el usuario acepta los cambios.</returns>
    bool ShowGroupTypes(ViewModels.GroupTypesViewModel viewModel);

    /// <summary>Muestra la ventana Configuración general y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel de la ventana.</param>
    /// <returns><see langword="true"/> si el usuario acepta los cambios.</returns>
    bool ShowGeneralSettings(ViewModels.GeneralSettingsViewModel viewModel);

    /// <summary>Muestra la ventana Formato &gt; Estilos y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel de la ventana.</param>
    /// <returns><see langword="true"/> si el usuario ha elegido aplicar una biblioteca al mapa.</returns>
    bool ShowStyleLibraries(ViewModels.StyleLibrariesViewModel viewModel);

    /// <summary>Muestra el diálogo Propiedades de una biblioteca de estilos y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel del diálogo.</param>
    /// <returns><see langword="true"/> si el usuario acepta los cambios.</returns>
    bool ShowStyleLibraryProperties(ViewModels.StyleLibraryPropertiesViewModel viewModel);

    /// <summary>Muestra el diálogo de la separación entre nodos (Disposición &gt; Separación) y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel del diálogo.</param>
    /// <returns><see langword="true"/> si el usuario acepta los cambios.</returns>
    bool ShowLayoutSpacing(ViewModels.LayoutSpacingViewModel viewModel);

    /// <summary>Pide al usuario una biblioteca de estilos (<c>.tmmstyle</c>) para importar.</summary>
    /// <returns>La ruta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskOpenStyleLibraryPath();

    /// <summary>Pide al usuario dónde exportar una biblioteca de estilos.</summary>
    /// <param name="suggestedFileName">Nombre propuesto, sin carpeta.</param>
    /// <returns>La ruta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskSaveStyleLibraryPath(string suggestedFileName);

    /// <summary>Pide al usuario una carpeta.</summary>
    /// <param name="title">Título del diálogo.</param>
    /// <param name="initialFolder">Carpeta inicial, si se conoce.</param>
    /// <returns>La carpeta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskFolder(string title, string? initialFolder);

    /// <summary>Muestra el selector de colores de Windows.</summary>
    /// <param name="initial">Color inicial.</param>
    /// <returns>El color elegido (opaco), o <see langword="null"/> si el usuario cancela.</returns>
    SGMM.Core.Styles.ColorRgba? PickColor(SGMM.Core.Styles.ColorRgba initial);

    /// <summary>Pide al usuario un archivo de imagen (PNG, JPG, BMP, GIF o SVG).</summary>
    /// <returns>La ruta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskImagePath();

    /// <summary>Muestra la ventana Herramientas &gt; Opciones y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel de la ventana.</param>
    /// <returns><see langword="true"/> si el usuario acepta los cambios.</returns>
    bool ShowOptions(ViewModels.OptionsViewModel viewModel);

    /// <summary>Muestra el diálogo Insertar vínculo y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel del diálogo.</param>
    /// <returns><see langword="true"/> si el usuario acepta.</returns>
    bool ShowLink(ViewModels.LinkDialogViewModel viewModel);

    /// <summary>Pide al usuario el archivo de un vínculo (de cualquier tipo).</summary>
    /// <param name="initialDirectory">Carpeta inicial, si se conoce.</param>
    /// <returns>La ruta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskLinkFilePath(string? initialDirectory);

    /// <summary>Muestra el diálogo Exportar y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel del diálogo.</param>
    /// <returns><see langword="true"/> si el usuario acepta.</returns>
    bool ShowExport(ViewModels.ExportDialogViewModel viewModel);

    /// <summary>Pide al usuario dónde guardar el archivo exportado.</summary>
    /// <param name="format">Formato (decide el filtro y la extensión).</param>
    /// <param name="suggestedFileName">Nombre propuesto, sin extensión.</param>
    /// <param name="initialDirectory">Carpeta inicial, si se conoce.</param>
    /// <returns>La ruta elegida, o <see langword="null"/> si cancela.</returns>
    string? AskExportPath(Export.ExportFormat format, string suggestedFileName, string? initialDirectory);

    /// <summary>Muestra la vista previa de impresión y espera a que se cierre.</summary>
    /// <param name="viewModel">ViewModel de la vista previa.</param>
    /// <returns><see langword="true"/> si se ha impreso.</returns>
    bool ShowPrintPreview(ViewModels.PrintPreviewViewModel viewModel);
}
