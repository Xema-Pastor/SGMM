using System.IO;
using SGMM.App.Icons;
using SGMM.App.Services;
using SGMM.App.ViewModels;
using SGMM.Core.Geometry;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Persistence;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Lector de imágenes de prueba: todas miden lo que diga <see cref="Tamano"/>.</summary>
internal sealed class LectorDeImagenes : IImageInspector
{
    public Size2D Tamano { get; set; } = new(400, 200);

    public Size2D GetNaturalSize(byte[] content, string extension) =>
        content.Length == 0 ? throw new FormatException("Vacía.") : Tamano;
}

public sealed class DocumentoImagenesEIconosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "sgmm-imagenes-" + Guid.NewGuid().ToString("N"));
    private readonly DialogosDePrueba _dialogos = new();
    private readonly MediaServices _media;
    private readonly DocumentViewModel _documento;
    private readonly IconCatalog _iconos;

    public DocumentoImagenesEIconosTests()
    {
        Directory.CreateDirectory(_carpeta);
        _iconos = new IconCatalog([new TablerIconProvider(Path.Combine(_carpeta, "iconos"))]);
        _media = new MediaServices(_iconos, new LectorDeImagenes(), AppPreferencesStore.InMemory(new AppPreferences { MaxImageSizeMb = 1, ImageInsertSide = 200 }));
        _documento = new DocumentViewModel(MindMap.Create("Central", "Pruebas"), null, null, new MedidorFijo(), _dialogos, _media);
    }

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    private string Archivo(string nombre, int bytes)
    {
        var ruta = Path.Combine(_carpeta, nombre);
        File.WriteAllBytes(ruta, Enumerable.Range(0, bytes).Select(i => (byte)(i * 7)).ToArray());
        return ruta;
    }

    private Node Raiz => _documento.Map.Root;

    [Fact]
    public void LoadImageFile_ImagenGrande_SeReduceAlLadoDeInsercionYSeGuardaEnLosRecursos()
    {
        var imagen = _documento.LoadImageFile(Archivo("foto.JPEG", 100));

        Assert.NotNull(imagen);
        Assert.Equal(new Size2D(200, 100), imagen.Size);
        Assert.Equal(new Size2D(400, 200), imagen.NaturalSize);
        Assert.StartsWith("images/", imagen.AssetName, StringComparison.Ordinal);
        Assert.EndsWith(".jpg", imagen.AssetName, StringComparison.Ordinal);
        Assert.True(_documento.TryGetAsset(imagen.AssetName, out _));
    }

    [Fact]
    public void LoadImageFile_MismaImagenDosVeces_SeGuardaUnaSolaVez()
    {
        var a = _documento.LoadImageFile(Archivo("a.png", 50));
        var b = _documento.LoadImageFile(Archivo("b.png", 50));

        Assert.Equal(a!.AssetName, b!.AssetName);
    }

    [Fact]
    public void LoadImageFile_PasaDelLimite_AvisaYNoLaInserta()
    {
        var ruta = Archivo("grande.png", (1024 * 1024) + 1);

        var error = Assert.Throws<InvalidOperationException>(() => _documento.LoadImageFile(ruta));

        Assert.Contains("límite", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LoadImageFile_FormatoNoAdmitido_Avisa()
    {
        Assert.Throws<InvalidOperationException>(() => _documento.LoadImageFile(Archivo("dibujo.tiff", 10)));
    }

    [Fact]
    public void InsertImageInNodeCommand_PoneLaImagenYSeDeshaceEnUnPaso()
    {
        _documento.SelectOnly(Raiz.Id);
        _dialogos.RutaDeImagen = Archivo("logo.png", 10);

        _documento.InsertImageInNodeCommand.Execute(null);

        Assert.NotNull(Raiz.Image);
        _documento.UndoCommand.Execute(null);
        Assert.Null(Raiz.Image);
        _documento.RedoCommand.Execute(null);
        Assert.NotNull(Raiz.Image);
    }

    [Fact]
    public void InsertImageAsChildCommand_CreaUnHijoDeTextoSimpleSinTextoConLaImagen()
    {
        _documento.SelectOnly(Raiz.Id);
        _dialogos.RutaDeImagen = Archivo("logo.png", 10);

        _documento.InsertImageAsChildCommand.Execute(null);

        var hijo = Assert.Single(_documento.Map.GetChildren(Raiz.Id));
        Assert.Equal(string.Empty, hijo.Text);
        Assert.Equal(NodeKind.PlainText, hijo.Kind);
        Assert.NotNull(hijo.Image);
        Assert.Equal(hijo.Id, _documento.PrimarySelectionId);
        Assert.Equal("Insertar imagen", _documento.History.UndoDescription);
    }

    [Fact]
    public void InsertFreeImage_CreaUnNodoLibreCentradoEnElPunto()
    {
        var imagen = _documento.LoadImageFile(Archivo("logo.png", 10))!;

        _documento.InsertFreeImage(new Point2D(500, 300), imagen);

        var libre = _documento.Map.Nodes.Single(n => n.Image is not null);
        Assert.Null(libre.ParentId);
        Assert.Equal(new Point2D(450, 285), libre.Position);
    }

    [Fact]
    public void ResizeImage_MantieneLaProporcion()
    {
        _documento.SelectOnly(Raiz.Id);
        _documento.SetImageOnSelection(_documento.LoadImageFile(Archivo("logo.png", 10))!);

        Assert.True(_documento.ResizeImage(Raiz.Id, 300));

        Assert.Equal(new Size2D(300, 150), Raiz.Image!.Size);
        Assert.False(_documento.ResizeImage(Raiz.Id, 300));
    }

    [Fact]
    public void CommitEdit_TextoVacioEnNodoConImagen_SeAplica()
    {
        _documento.SelectOnly(Raiz.Id);
        _documento.SetImageOnSelection(_documento.LoadImageFile(Archivo("logo.png", 10))!);
        _documento.BeginEdit(Raiz.Id);

        _documento.CommitEdit("   ");

        Assert.Equal(string.Empty, Raiz.Text);
    }

    [Fact]
    public void CommitEdit_TextoVacioEnNodoSinImagen_NoSeAplica()
    {
        _documento.BeginEdit(Raiz.Id);

        _documento.CommitEdit(string.Empty);

        Assert.Equal("Central", Raiz.Text);
    }

    [Fact]
    public void RemoveImageCommand_NodoSinTexto_RecibeTextoEnElMismoPaso()
    {
        _documento.SelectOnly(Raiz.Id);
        _dialogos.RutaDeImagen = Archivo("logo.png", 10);
        _documento.InsertImageAsChildCommand.Execute(null);
        var hijo = _documento.Map.GetChildren(Raiz.Id).Single();

        _documento.RemoveImageCommand.Execute(null);

        Assert.Null(hijo.Image);
        Assert.NotEqual(string.Empty, hijo.Text);
        _documento.UndoCommand.Execute(null);
        Assert.NotNull(hijo.Image);
        Assert.Equal(string.Empty, hijo.Text);
    }

    [Fact]
    public void AssociateIcon_ConservaColorTamanoYPosicionDelAnterior()
    {
        _documento.SelectOnly(Raiz.Id);
        _documento.AssociateIcon("tabler:home");
        _documento.ApplyNodeIcon(i => i! with { Size = 30, Placement = IconPlacement.Right, Color = ColorRgba.White }, "x");

        _documento.AssociateIcon("tabler:star");

        Assert.Equal(new IconRef("tabler:star") { Size = 30, Placement = IconPlacement.Right, Color = ColorRgba.White }, Raiz.Icon);
    }

    [Fact]
    public void InsertIconAsChild_CreaUnHijoConElIcono()
    {
        _documento.SelectOnly(Raiz.Id);

        Assert.True(_documento.InsertIconAsChild("tabler:flag", 40));

        var hijo = _documento.Map.GetChildren(Raiz.Id).Single();
        Assert.Equal(new IconRef("tabler:flag") { Size = 40 }, hijo.Icon);
        Assert.Equal("Insertar icono", _documento.History.UndoDescription);
    }

    [Fact]
    public void AssetsToSave_DescartaImagenesSinUsarYCopiaLosIconosUsados()
    {
        _documento.SelectOnly(Raiz.Id);
        var usada = _documento.LoadImageFile(Archivo("usada.png", 10))!;
        var sinUsar = _documento.LoadImageFile(Archivo("sin-usar.png", 20))!;
        _documento.SetImageOnSelection(usada);
        _documento.AssociateIcon("tabler:home");

        var recursos = _documento.AssetsToSave().ToDictionary(a => a.Key, a => a.Value);

        Assert.Contains(usada.AssetName, recursos.Keys);
        Assert.DoesNotContain(sinUsar.AssetName, recursos.Keys);
        Assert.Contains("icons/tabler/home.svg", recursos.Keys);
    }

    [Fact]
    public void Abrir_IconoQueNoEstaEnElCatalogo_SeDibujaConLaCopiaDelArchivo()
    {
        var icono = new IconDefinition { Library = "otra", Name = "logo", Shapes = [new IconShape("M0 0L24 24")] };
        var recursos = new Dictionary<string, ReadOnlyMemory<byte>>
        {
            ["icons/otra/logo.svg"] = IconSvgFormat.Write(icono),
            ["notas.txt"] = new byte[] { 1, 2, 3 },
        };
        var mapa = MindMap.Create("Central", "Pruebas");
        var documento = new DocumentViewModel(mapa, null, recursos, new MedidorFijo(), _dialogos, _media);

        Assert.NotNull(documento.ResolveIcon("otra:logo"));
        // Sin nodos que lo usen, la copia del icono no se guarda; los demás recursos sí.
        Assert.Equal(["notas.txt"], documento.AssetsToSave().Select(a => a.Key));
    }

    [Fact]
    public void SaveTo_GuardaYVuelveACargarImagenEIcono()
    {
        _documento.SelectOnly(Raiz.Id);
        var imagen = _documento.LoadImageFile(Archivo("logo.png", 10))!;
        _documento.SetImageOnSelection(imagen);
        _documento.AssociateIcon("tabler:home");
        var ruta = Path.Combine(_carpeta, "mapa.tmm");

        _documento.SaveTo(ruta);

        var leido = TmmFile.Load(ruta).Document;
        Assert.Equal(imagen, leido.Map.Root.Image);
        Assert.Equal("tabler:home", leido.Map.Root.Icon!.Key);
        Assert.True(leido.Assets.ContainsKey(imagen.AssetName));
        Assert.True(leido.Assets.ContainsKey("icons/tabler/home.svg"));
    }
}

public sealed class OptionsViewModelTests
{
    [Fact]
    public void ToPreferences_ValoresElegidos()
    {
        var opciones = new OptionsViewModel(new AppPreferences()) { MaxImageSizeMb = 12, ImageInsertSide = 500 };

        Assert.Equal(new AppPreferences { MaxImageSizeMb = 12, ImageInsertSide = 500 }, opciones.ToPreferences());
    }

    [Fact]
    public void ExperimentalFlowchartShapes_AlCambiarla_AvisaDeQueHayQueReiniciarYSeGuarda()
    {
        var opciones = new OptionsViewModel(new AppPreferences());
        var cambios = new List<string?>();
        opciones.PropertyChanged += (_, e) => cambios.Add(e.PropertyName);
        Assert.False(opciones.RestartRequired);

        opciones.ExperimentalFlowchartShapes = true;

        Assert.True(opciones.RestartRequired);
        Assert.Contains(nameof(OptionsViewModel.RestartRequired), cambios);
        Assert.True(opciones.ToPreferences().ExperimentalFlowchartShapes);
        opciones.ResetCommand.Execute(null);
        Assert.False(opciones.ExperimentalFlowchartShapes);
        Assert.False(opciones.RestartRequired);
    }

    [Fact]
    public void AppPreferencesStore_GuardaLaOpcionExperimental()
    {
        var ruta = Path.Combine(Path.GetTempPath(), "sgmm-pref-" + Guid.NewGuid().ToString("N"), "preferencias.json");
        try
        {
            Assert.False(new AppPreferencesStore(ruta).Current.ExperimentalFlowchartShapes);

            new AppPreferencesStore(ruta).Save(new AppPreferences { ExperimentalFlowchartShapes = true });

            Assert.True(new AppPreferencesStore(ruta).Current.ExperimentalFlowchartShapes);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(ruta)!, recursive: true);
        }
    }

    [Fact]
    public void AcceptCommand_ValorFueraDeLimites_NoSePuede()
    {
        var opciones = new OptionsViewModel(new AppPreferences()) { MaxImageSizeMb = 0 };

        Assert.False(opciones.AcceptCommand.CanExecute(null));
        opciones.ResetCommand.Execute(null);
        Assert.True(opciones.AcceptCommand.CanExecute(null));
        Assert.Equal(AppPreferences.DefaultMaxImageSizeMb, opciones.MaxImageSizeMb);
    }

    [Fact]
    public void AppPreferencesStore_GuardaYLee()
    {
        var ruta = Path.Combine(Path.GetTempPath(), "sgmm-pref-" + Guid.NewGuid().ToString("N"), "preferencias.json");
        try
        {
            new AppPreferencesStore(ruta).Save(new AppPreferences { MaxImageSizeMb = 2.5 });

            Assert.Equal(2.5, new AppPreferencesStore(ruta).Current.MaxImageSizeMb);
            Assert.Equal(2.5 * 1024 * 1024, new AppPreferencesStore(ruta).Current.MaxImageBytes);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(ruta)!, recursive: true);
        }
    }

    [Fact]
    public void AppPreferencesStore_ArchivoDanado_UsaLosValoresPorDefecto()
    {
        var ruta = Path.Combine(Path.GetTempPath(), "sgmm-pref-" + Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(ruta, "{ esto no es json");
        try
        {
            Assert.Equal(new AppPreferences(), new AppPreferencesStore(ruta).Current);
        }
        finally
        {
            File.Delete(ruta);
        }
    }
}

public sealed class IconsPanelViewModelTests
{
    private readonly DialogosDePrueba _dialogos = new();
    private readonly DocumentViewModel _documento;
    private readonly IconsPanelViewModel _panel;

    public IconsPanelViewModelTests()
    {
        var media = new MediaServices(new IconCatalog([new TablerIconProvider(Path.Combine(Path.GetTempPath(), "sgmm-no-existe-" + Guid.NewGuid().ToString("N")))]), new LectorDeImagenes(), AppPreferencesStore.InMemory());
        _documento = new DocumentViewModel(MindMap.Create("Central", "Pruebas"), null, null, new MedidorFijo(), _dialogos, media);
        _panel = new IconsPanelViewModel(media, _dialogos, () => _documento);
    }

    [Fact]
    public void Constructor_MuestraLosIconosIncluidosYLasCategorias()
    {
        Assert.Equal(IconsPanelViewModel.MaxResults, _panel.Results.Count);
        Assert.Equal(IconsPanelViewModel.AllCategories, _panel.Categories[0]);
        Assert.Contains("Edificios", _panel.Categories);
        Assert.False(_panel.ShowDownload);
    }

    [Fact]
    public void SearchText_EnEspanol_FiltraLosResultados()
    {
        _panel.SearchText = "casa";

        Assert.Contains(_panel.Results, i => i.Name == "home");
        Assert.True(_panel.Results.Count < 20);
    }

    [Fact]
    public void AssociateCommand_ConNodoSeleccionado_PoneElIcono()
    {
        _panel.SearchText = "casa";
        _panel.SelectedIcon = _panel.Results.First(i => i.Name == "home");
        Assert.False(_panel.AssociateCommand.CanExecute(null));

        _documento.SelectOnly(_documento.Map.Root.Id);
        _panel.AssociateCommand.Execute(null);

        Assert.Equal("tabler:home", _documento.Map.Root.Icon!.Key);
    }
}
