using SGMM.App.Services;
using SGMM.App.ViewModels;
using SGMM.Core.Styles;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Diálogos sin ventanas: devuelven respuestas preparadas y anotan lo que se ha pedido.</summary>
internal sealed class DialogosDePrueba : IDialogService
{
    /// <summary>Respuesta a las confirmaciones.</summary>
    public bool Respuesta { get; set; } = true;

    /// <summary>Confirmaciones pedidas.</summary>
    public List<string> Confirmaciones { get; } = [];

    /// <summary>Color que devuelve el selector; <see langword="null"/> = el usuario cancela.</summary>
    public ColorRgba? ColorElegido { get; set; }

    /// <summary>Lo que hace el «usuario» en el editor de tipos; devuelve si acepta.</summary>
    public Func<NodeTypesViewModel, bool>? EnEditorDeTipos { get; set; }

    /// <summary>Lo que hace el «usuario» en el editor de tipos de conector; devuelve si acepta.</summary>
    public Func<ConnectorTypesViewModel, bool>? EnEditorDeTiposDeConector { get; set; }

    /// <summary>Lo que hace el «usuario» en el editor de tipos de grupo; devuelve si acepta.</summary>
    public Func<GroupTypesViewModel, bool>? EnEditorDeTiposDeGrupo { get; set; }

    /// <summary>Lo que hace el «usuario» en la configuración general; devuelve si acepta.</summary>
    public Func<GeneralSettingsViewModel, bool>? EnConfiguracionGeneral { get; set; }

    public string? AskOpenPath() => null;

    public string? AskSavePath(string suggestedFileName, string? initialDirectory) => null;

    public SaveChangesAnswer AskSaveChanges(string documentName) => SaveChangesAnswer.Cancel;

    /// <summary>Respuesta a la pregunta de recuperar un mapa.</summary>
    public RecoveryAnswer RespuestaRecuperacion { get; set; } = RecoveryAnswer.Later;

    /// <summary>Copias por las que se ha preguntado si se recuperan.</summary>
    public List<RecoverableMap> RecuperacionesPreguntadas { get; } = [];

    public RecoveryAnswer AskRecover(RecoverableMap map)
    {
        RecuperacionesPreguntadas.Add(map);
        return RespuestaRecuperacion;
    }

    public bool Confirm(string message)
    {
        Confirmaciones.Add(message);
        return Respuesta;
    }

    public void ShowError(string message) => throw new InvalidOperationException(message);

    public void ShowInfo(string title, string message) => Informaciones.Add(message);

    /// <summary>Ventanas Acerca de mostradas.</summary>
    public List<AboutViewModel> AcercaDe { get; } = [];

    public void ShowAbout(AboutViewModel viewModel) => AcercaDe.Add(viewModel);

    public void ShowKeyboardShortcuts(ShortcutsViewModel viewModel)
    {
    }

    public bool ShowNodeTypes(NodeTypesViewModel viewModel) => EnEditorDeTipos?.Invoke(viewModel) ?? false;

    public bool ShowConnectorTypes(ConnectorTypesViewModel viewModel) => EnEditorDeTiposDeConector?.Invoke(viewModel) ?? false;

    public bool ShowGroupTypes(GroupTypesViewModel viewModel) => EnEditorDeTiposDeGrupo?.Invoke(viewModel) ?? false;

    public bool ShowGeneralSettings(GeneralSettingsViewModel viewModel) => EnConfiguracionGeneral?.Invoke(viewModel) ?? false;

    public ColorRgba? PickColor(ColorRgba initial) => ColorElegido;

    /// <summary>Lo que hace el «usuario» en la ventana Estilos; devuelve si elige aplicar.</summary>
    public Func<StyleLibrariesViewModel, bool>? EnEstilos { get; set; }

    /// <summary>Archivo que se elige al importar una biblioteca; <see langword="null"/> = el usuario cancela.</summary>
    public string? RutaParaImportar { get; set; }

    /// <summary>Archivo que se elige al exportar una biblioteca; <see langword="null"/> = el usuario cancela.</summary>
    public string? RutaParaExportar { get; set; }

    /// <summary>Carpeta que se elige; <see langword="null"/> = el usuario cancela.</summary>
    public string? CarpetaElegida { get; set; }

    /// <summary>Mensajes informativos mostrados.</summary>
    public List<string> Informaciones { get; } = [];

    public bool ShowStyleLibraries(StyleLibrariesViewModel viewModel) => EnEstilos?.Invoke(viewModel) ?? false;

    /// <summary>Lo que hace el «usuario» en el diálogo Propiedades de una biblioteca; devuelve si acepta.</summary>
    public Func<StyleLibraryPropertiesViewModel, bool>? EnPropiedadesDeBiblioteca { get; set; }

    public bool ShowStyleLibraryProperties(StyleLibraryPropertiesViewModel viewModel) => EnPropiedadesDeBiblioteca?.Invoke(viewModel) ?? false;

    public Func<LayoutSpacingViewModel, bool>? EnSeparacion { get; set; }

    public bool ShowLayoutSpacing(LayoutSpacingViewModel viewModel) => EnSeparacion?.Invoke(viewModel) ?? false;

    public string? AskOpenStyleLibraryPath() => RutaParaImportar;

    public string? AskSaveStyleLibraryPath(string suggestedFileName) => RutaParaExportar;

    public string? AskFolder(string title, string? initialFolder) => CarpetaElegida;

    /// <summary>Ruta que devuelve el diálogo de insertar imagen.</summary>
    public string? RutaDeImagen { get; set; }

    /// <summary>Qué hace la ventana Opciones (por defecto, cancelar).</summary>
    public Func<OptionsViewModel, bool>? EnOpciones { get; set; }

    public string? AskImagePath() => RutaDeImagen;

    public bool ShowOptions(OptionsViewModel viewModel) => EnOpciones?.Invoke(viewModel) ?? false;

    /// <summary>Lo que hace el «usuario» en el diálogo Insertar vínculo; devuelve si acepta.</summary>
    public Func<LinkDialogViewModel, bool>? EnVinculo { get; set; }

    /// <summary>Archivo que se elige para un vínculo; <see langword="null"/> = el usuario cancela.</summary>
    public string? ArchivoDeVinculo { get; set; }

    public bool ShowLink(LinkDialogViewModel viewModel) => EnVinculo?.Invoke(viewModel) ?? false;

    public string? AskLinkFilePath(string? initialDirectory) => ArchivoDeVinculo;

    /// <summary>Lo que hace el «usuario» en el diálogo Exportar; devuelve si acepta.</summary>
    public Func<ExportDialogViewModel, bool>? EnExportar { get; set; }

    /// <summary>Archivo que se elige al exportar el mapa; <see langword="null"/> = el usuario cancela.</summary>
    public string? RutaDeExportacion { get; set; }

    public bool ShowExport(ExportDialogViewModel viewModel) => EnExportar?.Invoke(viewModel) ?? false;

    public string? AskExportPath(SGMM.App.Export.ExportFormat format, string suggestedFileName, string? initialDirectory) => RutaDeExportacion;

    public bool ShowPrintPreview(PrintPreviewViewModel viewModel) => false;
}
