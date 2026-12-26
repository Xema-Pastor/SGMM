using System.IO;
using SGMM.App.Services;
using SGMM.App.Shortcuts;
using SGMM.App.Tests.Services;
using SGMM.App.ViewModels;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Persistence;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Ventana Formato &gt; Estilos y su relación con el documento y con los mapas nuevos.</summary>
public sealed class StyleLibrariesViewModelTests : IDisposable
{
    private readonly CarpetasDeEstilos _carpetas = new();
    private readonly DialogosDePrueba _dialogos = new();
    private readonly StyleLibraryStore _almacen;
    private readonly MindMap _mapa = MindMap.Create("Mapa", "Pruebas");

    public StyleLibrariesViewModelTests()
    {
        _almacen = _carpetas.Almacen();
    }

    public void Dispose() => _carpetas.Dispose();

    private StyleLibrariesViewModel Ventana() => new(_almacen, _mapa, _dialogos);

    private static StyleLibraryItem Item(StyleLibrariesViewModel ventana, string nombre) => ventana.Libraries.Single(i => i.Name == nombre);

    [Fact]
    public void AlAbrir_ListaLosEjemplosYSeleccionaElPrimero()
    {
        var ventana = Ventana();

        Assert.Equal(["Azul", "Rojo"], ventana.Libraries.Select(i => i.Name));
        Assert.Same(ventana.Libraries[0], ventana.Selected);
        Assert.Equal("Ejemplo", ventana.Selected!.SourceText);
        Assert.False(ventana.DeleteCommand.CanExecute(null));
    }

    [Fact]
    public void AlAbrir_SeleccionaLaPredeterminada()
    {
        _almacen.SetDefault("ejemplo:rojo");

        var ventana = Ventana();

        Assert.Equal("Rojo", ventana.Selected!.Name);
        Assert.True(ventana.Selected.IsDefault);
    }

    [Fact]
    public void Aplicar_DejaLaBibliotecaElegidaYPideCerrarAceptando()
    {
        var ventana = Ventana();
        bool? cerrada = null;
        ventana.CloseRequested += (_, aceptada) => cerrada = aceptada;
        ventana.Selected = Item(ventana, "Rojo");

        ventana.ApplyCommand.Execute(null);

        Assert.True(cerrada);
        Assert.Equal("Rojo", ventana.LibraryToApply!.Name);
    }

    [Fact]
    public void Cerrar_NoAplicaNada()
    {
        var ventana = Ventana();
        bool? cerrada = null;
        ventana.CloseRequested += (_, aceptada) => cerrada = aceptada;

        ventana.CloseCommand.Execute(null);

        Assert.False(cerrada);
        Assert.Null(ventana.LibraryToApply);
    }

    [Fact]
    public void GuardarEstiloActual_CreaLaBibliotecaYLaSelecciona()
    {
        var ventana = Ventana();
        ventana.NewName = "  Informe trimestral ";
        ventana.NewDescription = "Para los informes";

        ventana.SaveCurrentCommand.Execute(null);

        Assert.Equal("Informe trimestral", ventana.Selected!.Name);
        Assert.Equal("Mis estilos", ventana.Selected.SourceText);
        Assert.Equal("Para los informes", ventana.Selected.Library.Description);
        Assert.True(StyleLibrary.FromMap(_mapa, "Informe trimestral", "Para los informes").HasSameContent(ventana.Selected.Library));
        Assert.Empty(_dialogos.Confirmaciones);
    }

    [Fact]
    public void GuardarEstiloActual_SinNombre_NoSePuede()
    {
        var ventana = Ventana();

        ventana.NewName = "   ";

        Assert.False(ventana.SaveCurrentCommand.CanExecute(null));
    }

    [Fact]
    public void GuardarEstiloActual_NombreQueYaExiste_PreguntaAntesDeSustituir()
    {
        var ventana = Ventana();
        ventana.NewName = "Mío";
        ventana.SaveCurrentCommand.Execute(null);
        ventana.NewDescription = "Cambiada";
        _dialogos.Respuesta = false;

        ventana.SaveCurrentCommand.Execute(null);

        Assert.Single(_dialogos.Confirmaciones);
        Assert.Null(Item(ventana, "Mío").Library.Description);

        _dialogos.Respuesta = true;
        ventana.SaveCurrentCommand.Execute(null);

        Assert.Equal("Cambiada", Item(ventana, "Mío").Library.Description);
    }

    [Fact]
    public void Predeterminada_MarcaYDesmarca()
    {
        var ventana = Ventana();
        ventana.Selected = Item(ventana, "Azul");

        ventana.ToggleDefaultCommand.Execute(null);

        Assert.True(Item(ventana, "Azul").IsDefault);
        Assert.False(Item(ventana, "Rojo").IsDefault);
        Assert.Equal("ejemplo:azul", _almacen.DefaultKey);
        Assert.Contains("Quitar", ventana.DefaultButtonText, StringComparison.Ordinal);

        ventana.ToggleDefaultCommand.Execute(null);

        Assert.False(Item(ventana, "Azul").IsDefault);
        Assert.Null(_almacen.DefaultKey);
    }

    [Fact]
    public void Importar_AnadeLaBibliotecaYLaSelecciona()
    {
        var origen = Path.Combine(_carpetas.Raiz, "compartida.tmmstyle");
        TmmStyleFile.Save(new StyleLibrary { Name = "Compartida" }, origen);
        _dialogos.RutaParaImportar = origen;
        var ventana = Ventana();

        ventana.ImportCommand.Execute(null);

        Assert.Equal("Compartida", ventana.Selected!.Name);
        Assert.True(ventana.DeleteCommand.CanExecute(null));
        Assert.Empty(_dialogos.Informaciones);
    }

    [Fact]
    public void Importar_ConAvisos_LosMuestra()
    {
        var origen = Path.Combine(_carpetas.Raiz, "rara.tmmstyle");
        File.WriteAllText(origen, $"<styleLibrary xmlns=\"{TmmFormat.XmlNamespace}\" formatVersion=\"1.0\" name=\"Rara\" autor=\"x\" />");
        _dialogos.RutaParaImportar = origen;
        var ventana = Ventana();

        ventana.ImportCommand.Execute(null);

        Assert.Equal("Rara", ventana.Selected!.Name);
        Assert.Single(_dialogos.Informaciones);
    }

    [Fact]
    public void Importar_ArchivoNoValido_MuestraUnError()
    {
        var origen = Path.Combine(_carpetas.Raiz, "rota.tmmstyle");
        File.WriteAllText(origen, "no es XML");
        _dialogos.RutaParaImportar = origen;
        var ventana = Ventana();

        var error = Assert.Throws<InvalidOperationException>(() => ventana.ImportCommand.Execute(null));

        Assert.Contains("rota.tmmstyle", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Exportar_GuardaLaBibliotecaSeleccionada()
    {
        var destino = Path.Combine(_carpetas.Raiz, "exportada.tmmstyle");
        _dialogos.RutaParaExportar = destino;
        var ventana = Ventana();
        ventana.Selected = Item(ventana, "Rojo");

        ventana.ExportCommand.Execute(null);

        Assert.True(CarpetasDeEstilos.Ejemplos[0].Library.HasSameContent(TmmStyleFile.Load(destino).Library));
    }

    [Fact]
    public void Borrar_PideConfirmacionYQuitaLaBiblioteca()
    {
        var ventana = Ventana();
        ventana.NewName = "Temporal";
        ventana.SaveCurrentCommand.Execute(null);

        ventana.DeleteCommand.Execute(null);

        Assert.Single(_dialogos.Confirmaciones);
        Assert.DoesNotContain(ventana.Libraries, i => i.Name == "Temporal");
    }

    [Fact]
    public void Propiedades_SoloEnMisEstilos()
    {
        var ventana = Ventana();
        Assert.False(ventana.PropertiesCommand.CanExecute(null));

        ventana.NewName = "Mío";
        ventana.SaveCurrentCommand.Execute(null);

        Assert.True(ventana.PropertiesCommand.CanExecute(null));
    }

    [Fact]
    public void Propiedades_AlAceptar_RenombraYSeleccionaLaBiblioteca()
    {
        var ventana = Ventana();
        ventana.NewName = "Antiguo";
        ventana.SaveCurrentCommand.Execute(null);
        _dialogos.EnPropiedadesDeBiblioteca = propiedades =>
        {
            Assert.Equal("Antiguo", propiedades.Name);
            Assert.Equal(string.Empty, propiedades.Description);
            propiedades.Name = "Nuevo";
            propiedades.Description = "Con descripción";
            return true;
        };

        ventana.PropertiesCommand.Execute(null);

        Assert.Equal("Nuevo", ventana.Selected!.Name);
        Assert.Equal("Con descripción", ventana.Selected.Library.Description);
        Assert.DoesNotContain(ventana.Libraries, i => i.Name == "Antiguo");
    }

    [Fact]
    public void Propiedades_AlCancelar_NoCambiaNada()
    {
        var ventana = Ventana();
        ventana.NewName = "Antiguo";
        ventana.SaveCurrentCommand.Execute(null);
        _dialogos.EnPropiedadesDeBiblioteca = propiedades =>
        {
            propiedades.Name = "Nuevo";
            return false;
        };

        ventana.PropertiesCommand.Execute(null);

        Assert.Equal("Antiguo", ventana.Selected!.Name);
    }

    [Fact]
    public void Propiedades_NombreDeOtraBiblioteca_AvisaYNoCambiaNada()
    {
        var ventana = Ventana();
        ventana.NewName = "Otra";
        ventana.SaveCurrentCommand.Execute(null);
        ventana.NewName = "Antiguo";
        ventana.SaveCurrentCommand.Execute(null);
        _dialogos.EnPropiedadesDeBiblioteca = propiedades =>
        {
            propiedades.Name = "Otra";
            return true;
        };

        var error = Assert.Throws<InvalidOperationException>(() => ventana.PropertiesCommand.Execute(null));

        Assert.Contains("Otra", error.Message, StringComparison.Ordinal);
        Assert.Contains(ventana.Libraries, i => i.Name == "Antiguo");
    }

    [Fact]
    public void PropiedadesDeBiblioteca_SinNombre_NoSePuedeAceptar()
    {
        var propiedades = new StyleLibraryPropertiesViewModel("Mío", "Texto");

        propiedades.Name = "  ";

        Assert.False(propiedades.AcceptCommand.CanExecute(null));
        Assert.Equal("Texto", propiedades.Description);
    }

    [Fact]
    public void CarpetaCorporativa_CambiarYQuitar()
    {
        Directory.CreateDirectory(_carpetas.Corporativa);
        TmmStyleFile.Save(new StyleLibrary { Name = "TYPSA" }, Path.Combine(_carpetas.Corporativa, "typsa.tmmstyle"));
        _dialogos.CarpetaElegida = _carpetas.Corporativa;
        var ventana = Ventana();
        Assert.False(ventana.ClearCorporateFolderCommand.CanExecute(null));

        ventana.BrowseCorporateFolderCommand.Execute(null);

        Assert.Equal("Corporativo", Item(ventana, "TYPSA").SourceText);
        Assert.Equal(_carpetas.Corporativa, ventana.CorporateFolderText);
        Assert.False(Item(ventana, "TYPSA").Entry.CanDelete);

        ventana.ClearCorporateFolderCommand.Execute(null);

        Assert.DoesNotContain(ventana.Libraries, i => i.Name == "TYPSA");
        Assert.Equal("Sin configurar.", ventana.CorporateFolderText);
    }

    [Fact]
    public void CarpetaCorporativa_Inaccesible_SeMuestraElProblema()
    {
        _almacen.SetCorporateFolder(Path.Combine(_carpetas.Raiz, "no-existe"));

        var ventana = Ventana();

        Assert.True(ventana.HasProblems);
        Assert.Contains("no-existe", ventana.ProblemsText, StringComparison.Ordinal);
    }

    // ───────────────────────────── Documento y mapas nuevos ─────────────────────────────

    [Fact]
    public void Documento_ApplyStyleLibrary_EsUnPasoDeDeshacer()
    {
        var documento = new DocumentViewModel(_mapa, null, null, new MedidorFijo(), _dialogos);
        var rojo = CarpetasDeEstilos.Ejemplos[0].Library;

        Assert.NotNull(documento.ApplyStyleLibrary(rojo));

        Assert.Equal(new ColorRgba(255, 0, 0), _mapa.Settings.Background);
        Assert.Equal("_Deshacer: Aplicar el estilo «Rojo»", documento.UndoHeader);
        Assert.True(documento.IsModified);

        documento.UndoCommand.Execute(null);

        Assert.Equal(new GeneralSettings(), _mapa.Settings);
    }

    [Fact]
    public void Documento_ApplyStyleLibrary_SinCambios_NoHaceNada()
    {
        var documento = new DocumentViewModel(_mapa, null, null, new MedidorFijo(), _dialogos);

        Assert.Null(documento.ApplyStyleLibrary(StyleLibrary.FromMap(_mapa, "Igual")));
        Assert.False(documento.History.CanUndo);
    }

    [Fact]
    public void MapaNuevo_ConPredeterminada_TieneSuEstiloSinCambiosPendientes()
    {
        _almacen.SetDefault("ejemplo:azul");

        var principal = Principal();

        Assert.Equal(new ColorRgba(0, 0, 255), principal.Document.Map.Settings.Background);
        Assert.False(principal.Document.IsModified);
        Assert.False(principal.Document.History.CanUndo);
    }

    [Fact]
    public void MapaNuevo_SinPredeterminada_TieneElEstiloDeSiempre()
    {
        var principal = Principal();

        Assert.Equal(new GeneralSettings(), principal.Document.Map.Settings);
        Assert.Equal(StylePalette.DefaultNodeTypes, principal.Document.Map.Palette.NodeTypes);
    }

    [Fact]
    public void FormatoEstilos_AlAplicar_CambiaElMapaAbierto()
    {
        var principal = Principal();
        _dialogos.EnEstilos = ventana =>
        {
            ventana.Selected = Item(ventana, "Rojo");
            ventana.ApplyCommand.Execute(null);
            return true;
        };

        principal.GetCommand(CommandIds.StyleLibraries)!.Execute(null);

        Assert.Equal(new ColorRgba(255, 0, 0), principal.Document.Map.Settings.Background);
        Assert.True(principal.Document.History.CanUndo);
    }

    [Fact]
    public void FormatoEstilos_EstiloQueYaTiene_Informa()
    {
        _almacen.SetDefault("ejemplo:rojo");
        var principal = Principal();
        _dialogos.EnEstilos = ventana =>
        {
            ventana.Selected = Item(ventana, "Rojo");
            ventana.ApplyCommand.Execute(null);
            return true;
        };

        principal.StyleLibrariesCommand.Execute(null);

        Assert.Single(_dialogos.Informaciones);
        Assert.False(principal.Document.History.CanUndo);
    }

    private MainViewModel Principal() => new(
        _dialogos,
        new RecentFilesStore(Path.Combine(_carpetas.Raiz, "recientes.json")),
        new MedidorFijo(),
        new KeyMapStore(Path.Combine(_carpetas.Raiz, "keymap.xml")),
        new StyleOptions([], []),
        _almacen);
}
