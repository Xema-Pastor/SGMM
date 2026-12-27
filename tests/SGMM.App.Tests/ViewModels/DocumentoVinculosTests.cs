using SGMM.App.Services;
using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Lanzador de prueba: no abre nada, anota lo que se pide abrir.</summary>
internal sealed class LanzadorDePrueba : ILinkLauncher
{
    public HashSet<string> Archivos { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<string> Carpetas { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> Abiertos { get; } = [];

    public bool Falla { get; set; }

    public bool FileExists(string path) => Archivos.Contains(path);

    public bool DirectoryExists(string path) => Carpetas.Contains(path.TrimEnd('\\')) || Carpetas.Contains(path);

    public void Open(string target)
    {
        if (Falla)
        {
            throw new InvalidOperationException("Sin aplicación asociada.");
        }

        Abiertos.Add(target);
    }
}

public sealed class DocumentoVinculosTests
{
    private const string RutaDelMapa = @"C:\Mapas\Obra\mapa.tmm";

    private readonly DialogosDePrueba _dialogos = new();
    private readonly LanzadorDePrueba _lanzador = new();
    private readonly MindMap _mapa = MindMap.Create("Central", "Pruebas");
    private readonly Node _a;
    private readonly Node _b;
    private readonly DocumentViewModel _documento;

    public DocumentoVinculosTests()
    {
        _a = Hijo(_mapa.Root.Id, "A");
        _b = Hijo(_mapa.Root.Id, "B");
        _documento = new DocumentViewModel(_mapa, RutaDelMapa, null, new MedidorFijo(), _dialogos, links: _lanzador);
    }

    private Node Hijo(Guid padre, string texto)
    {
        var comando = new AddChildNodeCommand(_mapa, padre, texto, new Point2D(0, 0));
        comando.Execute();
        return comando.CreatedNode!;
    }

    private void PonerVinculo(Node nodo, LinkRef vinculo) =>
        _documento.History.Execute(new SetNodeLinksCommand(_mapa, nodo.Id, [vinculo], "Vínculo"));

    // ───────────────────────────── Insertar y quitar ─────────────────────────────

    [Fact]
    public void InsertLink_AceptaUnaWeb_PoneElVinculoComoUnPasoDeDeshacer()
    {
        _documento.SelectOnly(_a.Id);
        _dialogos.EnVinculo = d =>
        {
            d.Url = "www.typsa.com";
            return true;
        };

        _documento.InsertLinkCommand.Execute(null);

        Assert.Equal([LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com")], _a.Links);
        Assert.Equal("Insertar vínculo", _documento.History.UndoDescription);
        _documento.UndoCommand.Execute(null);
        Assert.Empty(_a.Links);
    }

    [Fact]
    public void InsertLink_NodoConVinculo_LoEditaYConservaLosDemas()
    {
        var otro = LinkRef.ToNode(_b.Id);
        _documento.History.Execute(new SetNodeLinksCommand(_mapa, _a.Id, [LinkRef.ToExternal(LinkKind.Url, "https://a.es"), otro], "Vínculos"));
        _documento.SelectOnly(_a.Id);
        _dialogos.EnVinculo = d =>
        {
            Assert.True(d.IsEditing);
            Assert.Equal("https://a.es", d.Url);
            d.Kind = LinkTargetKind.Folder;
            d.Path = @"C:\Mapas\Informes";
            return true;
        };

        _documento.InsertLinkCommand.Execute(null);

        Assert.Equal([LinkRef.ToExternal(LinkKind.File, @"..\Informes\"), otro], _a.Links);
        Assert.Equal("Cambiar vínculo", _documento.History.UndoDescription);
    }

    [Fact]
    public void InsertLink_Cancelar_NoCambiaNada()
    {
        _documento.SelectOnly(_a.Id);
        _dialogos.EnVinculo = d =>
        {
            d.Url = "https://a.es";
            return false;
        };

        _documento.InsertLinkCommand.Execute(null);

        Assert.Empty(_a.Links);
        Assert.False(_documento.History.CanUndo);
    }

    [Fact]
    public void InsertLink_SinSeleccion_NoSePuedeEjecutar()
    {
        Assert.False(_documento.InsertLinkCommand.CanExecute(null));
    }

    [Fact]
    public void RemoveLink_VariosNodos_LosQuitaEnUnSoloPaso()
    {
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.Url, "https://a.es"));
        PonerVinculo(_b, LinkRef.ToNode(_a.Id));
        _documento.SetSelection([_a.Id, _b.Id], additive: false);

        Assert.True(_documento.RemoveLinkCommand.CanExecute(null));
        _documento.RemoveLinkCommand.Execute(null);

        Assert.Empty(_a.Links);
        Assert.Empty(_b.Links);
        Assert.Equal("Quitar vínculos", _documento.History.UndoDescription);
        _documento.UndoCommand.Execute(null);
        Assert.Single(_a.Links);
        Assert.Single(_b.Links);
    }

    [Fact]
    public void RemoveLink_SoloUrlEscritaEnElTexto_NoSePuedeEjecutar()
    {
        _documento.History.Execute(new SetNodeTextCommand(_mapa, _a.Id, "Ver https://a.es"));
        _documento.SelectOnly(_a.Id);

        Assert.True(_documento.OpenLinkCommand.CanExecute(null));
        Assert.False(_documento.RemoveLinkCommand.CanExecute(null));
    }

    // ───────────────────────────── Abrir ─────────────────────────────

    [Fact]
    public void OpenLink_NodoSinVinculo_DevuelveFalse()
    {
        Assert.False(_documento.OpenLink(_a.Id));
        Assert.Empty(_lanzador.Abiertos);
    }

    [Fact]
    public void OpenLink_Web_LaAbreSinPreguntar()
    {
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.Url, "https://www.typsa.com"));

        Assert.True(_documento.OpenLink(_a.Id));

        Assert.Equal(["https://www.typsa.com"], _lanzador.Abiertos);
        Assert.Empty(_dialogos.Confirmaciones);
    }

    [Fact]
    public void OpenLink_UrlEscritaEnElTexto_LaAbre()
    {
        _documento.History.Execute(new SetNodeTextCommand(_mapa, _a.Id, "Consultar www.typsa.com."));

        Assert.True(_documento.HasLink(_a.Id));
        Assert.True(_documento.OpenLink(_a.Id));

        Assert.Equal(["https://www.typsa.com"], _lanzador.Abiertos);
    }

    [Fact]
    public void OpenLink_UrlConEsquemaRaro_PideConfirmacion()
    {
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.Url, "ms-settings:privacy"));
        _dialogos.Respuesta = false;

        _documento.OpenLink(_a.Id);

        Assert.Single(_dialogos.Confirmaciones);
        Assert.Empty(_lanzador.Abiertos);
    }

    [Fact]
    public void OpenLink_ArchivoRelativoQueExiste_LoAbreConLaRutaAbsoluta()
    {
        _lanzador.Archivos.Add(@"C:\Mapas\Informes\final.pdf");
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.File, @"..\Informes\final.pdf"));

        _documento.OpenLink(_a.Id);

        Assert.Equal([@"C:\Mapas\Informes\final.pdf"], _lanzador.Abiertos);
    }

    [Fact]
    public void OpenLink_Carpeta_LaAbre()
    {
        _lanzador.Carpetas.Add(@"\\servidor\obras");
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.File, @"\\servidor\obras\"));

        _documento.OpenLink(_a.Id);

        Assert.Equal([@"\\servidor\obras\"], _lanzador.Abiertos);
    }

    [Fact]
    public void OpenLink_ArchivoQueNoExiste_AvisaYNoAbreNada()
    {
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.File, @"C:\No\existe.docx"));

        var error = Assert.Throws<InvalidOperationException>(() => _documento.OpenLink(_a.Id));

        Assert.Contains("No se encuentra el archivo", error.Message, StringComparison.Ordinal);
        Assert.Empty(_lanzador.Abiertos);
    }

    [Fact]
    public void OpenLink_CarpetaQueNoExiste_AvisaDeQueEsUnaCarpeta()
    {
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.File, @"C:\No\Existe\"));

        var error = Assert.Throws<InvalidOperationException>(() => _documento.OpenLink(_a.Id));

        Assert.Contains("No se encuentra la carpeta", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void OpenLink_Ejecutable_PideConfirmacionAntesDeAbrir(bool acepta, int abiertos)
    {
        _lanzador.Archivos.Add(@"C:\Herramientas\copia.bat");
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.File, @"C:\Herramientas\copia.bat"));
        _dialogos.Respuesta = acepta;

        _documento.OpenLink(_a.Id);

        Assert.Single(_dialogos.Confirmaciones);
        Assert.Contains(@"C:\Herramientas\copia.bat", _dialogos.Confirmaciones[0], StringComparison.Ordinal);
        Assert.Equal(abiertos, _lanzador.Abiertos.Count);
    }

    [Fact]
    public void OpenLink_RelativoEnMapaSinGuardar_AvisaDeQueHayQueGuardar()
    {
        var documento = new DocumentViewModel(_mapa, null, null, new MedidorFijo(), _dialogos, links: _lanzador);
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.File, @"Anexos\tabla.xlsx"));

        var error = Assert.Throws<InvalidOperationException>(() => documento.OpenLink(_a.Id));

        Assert.Contains("Guarde el mapa", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OpenLink_NoSePuedeAbrir_AvisaDelError()
    {
        _lanzador.Falla = true;
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.Url, "https://a.es"));

        var error = Assert.Throws<InvalidOperationException>(() => _documento.OpenLink(_a.Id));

        Assert.Contains("Sin aplicación asociada", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OpenLink_NodoInternoEnRamaPlegada_DespliegaYLoSelecciona()
    {
        var oculto = Hijo(_b.Id, "Oculto");
        _documento.History.Execute(new SetCollapsedCommand(_mapa, [_b.Id], collapsed: true));
        PonerVinculo(_a, LinkRef.ToNode(oculto.Id));
        var visto = Guid.Empty;
        _documento.BringIntoViewRequested += (_, id) => visto = id;

        _documento.OpenLink(_a.Id);

        Assert.False(_b.IsCollapsed);
        Assert.Equal([oculto.Id], _documento.SelectedIds);
        Assert.Equal(oculto.Id, visto);
        Assert.Empty(_lanzador.Abiertos);
    }

    // ───────────────────────────── Ayuda emergente ─────────────────────────────

    [Fact]
    public void DescribeLink_SegunElTipo_MuestraElDestino()
    {
        PonerVinculo(_a, LinkRef.ToExternal(LinkKind.File, @"..\Informes\"));
        PonerVinculo(_b, LinkRef.ToNode(_a.Id));

        Assert.StartsWith(@"Carpeta: C:\Mapas\Informes\", _documento.DescribeLink(_a.Id), StringComparison.Ordinal);
        Assert.StartsWith("Nodo: «A»", _documento.DescribeLink(_b.Id), StringComparison.Ordinal);
        Assert.Contains("Mayús + clic", _documento.DescribeLink(_a.Id), StringComparison.Ordinal);
        Assert.Null(_documento.DescribeLink(_mapa.Root.Id));
    }
}
