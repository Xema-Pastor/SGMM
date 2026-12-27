using SGMM.App.ViewModels;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Tests.ViewModels;

public sealed class LinkDialogViewModelTests
{
    private const string RutaDelMapa = @"C:\Mapas\Obra\mapa.tmm";

    private readonly DialogosDePrueba _dialogos = new();
    private readonly MindMap _mapa = MindMap.Create("Central", "Pruebas");
    private readonly Node _a;
    private readonly Node _b;

    public LinkDialogViewModelTests()
    {
        _a = Hijo(_mapa.Root.Id, "A");
        _b = Hijo(_mapa.Root.Id, "Segunda\nlínea");
    }

    private Node Hijo(Guid padre, string texto)
    {
        var comando = new AddChildNodeCommand(_mapa, padre, texto, new Point2D(0, 0));
        comando.Execute();
        return comando.CreatedNode!;
    }

    private LinkDialogViewModel Crear(LinkRef? actual = null, string? mapa = RutaDelMapa) =>
        new(_mapa, _a.Id, mapa, actual, _dialogos);

    [Fact]
    public void Constructor_Nuevo_EmpiezaEnWebYNoSePuedeAceptar()
    {
        var dialogo = Crear();

        Assert.Equal(LinkTargetKind.Web, dialogo.Kind);
        Assert.Equal("Insertar vínculo", dialogo.Title);
        Assert.False(dialogo.AcceptCommand.CanExecute(null));
        Assert.True(dialogo.UseRelativePath);
    }

    [Fact]
    public void ToLink_Archivo_RelativoOAbsolutoSegunLaOpcion()
    {
        var dialogo = Crear();
        dialogo.Kind = LinkTargetKind.File;
        dialogo.Path = @"C:\Mapas\Obra\Anexos\tabla.xlsx";

        Assert.Equal(LinkRef.ToExternal(LinkKind.File, @"Anexos\tabla.xlsx"), dialogo.ToLink());
        dialogo.UseRelativePath = false;
        Assert.Equal(LinkRef.ToExternal(LinkKind.File, @"C:\Mapas\Obra\Anexos\tabla.xlsx"), dialogo.ToLink());
    }

    [Fact]
    public void ToLink_ArchivoEnOtraUnidad_SeGuardaAbsoluto()
    {
        var dialogo = Crear();
        dialogo.Kind = LinkTargetKind.File;
        dialogo.Path = @"D:\Otros\plano.pdf";

        Assert.Equal(LinkRef.ToExternal(LinkKind.File, @"D:\Otros\plano.pdf"), dialogo.ToLink());
    }

    [Fact]
    public void ToLink_OtroMapa_SeGuardaComoEnlaceAMapa()
    {
        var dialogo = Crear();
        dialogo.Kind = LinkTargetKind.File;
        dialogo.UseRelativePath = false;
        dialogo.Path = @"C:\Mapas\otro.tmm";

        Assert.Equal(LinkRef.ToExternal(LinkKind.Map, @"C:\Mapas\otro.tmm"), dialogo.ToLink());
    }

    [Fact]
    public void ToLink_Carpeta_TerminaEnSeparador()
    {
        var dialogo = Crear(mapa: null);
        dialogo.Kind = LinkTargetKind.Folder;
        dialogo.Path = @"\\servidor\obras";

        Assert.False(dialogo.CanUseRelativePath);
        Assert.False(dialogo.UseRelativePath);
        Assert.Equal(LinkRef.ToExternal(LinkKind.File, @"\\servidor\obras\"), dialogo.ToLink());
    }

    [Fact]
    public void IsValid_RutaRelativaEnMapaSinGuardar_NoEsValida()
    {
        var dialogo = Crear(mapa: null);
        dialogo.Kind = LinkTargetKind.File;
        dialogo.Path = @"Anexos\tabla.xlsx";

        Assert.False(dialogo.IsValid);
        Assert.Contains("no es válida", dialogo.Preview, StringComparison.Ordinal);
    }

    [Fact]
    public void BrowseCommand_Archivo_PoneLaRutaElegida()
    {
        _dialogos.ArchivoDeVinculo = @"C:\Mapas\Obra\informe.docx";
        var dialogo = Crear();
        dialogo.Kind = LinkTargetKind.File;

        dialogo.BrowseCommand.Execute(null);

        Assert.Equal(@"C:\Mapas\Obra\informe.docx", dialogo.Path);
        Assert.Equal("Se guardará: informe.docx", dialogo.Preview);
    }

    [Fact]
    public void BrowseCommand_Carpeta_LaMarcaComoCarpeta()
    {
        _dialogos.CarpetaElegida = @"C:\Proyectos";
        var dialogo = Crear();
        dialogo.Kind = LinkTargetKind.Folder;

        dialogo.BrowseCommand.Execute(null);

        Assert.Equal(@"C:\Proyectos\", dialogo.Path);
    }

    [Fact]
    public void NodeChoices_NoIncluyeElPropioNodoYSeFiltra()
    {
        var dialogo = Crear();

        Assert.Equal(["Central", "Segunda línea"], dialogo.NodeChoices.Select(n => n.Name));
        dialogo.NodeFilter = "SEGUNDA";
        Assert.Equal([_b.Id], dialogo.NodeChoices.Select(n => n.Value));
    }

    [Fact]
    public void ToLink_Nodo_EnlazaAlNodoElegido()
    {
        var dialogo = Crear();
        dialogo.Kind = LinkTargetKind.Node;
        Assert.False(dialogo.IsValid);

        dialogo.SelectedNode = dialogo.NodeChoices.Single(n => n.Value == _b.Id);

        Assert.Equal(LinkRef.ToNode(_b.Id), dialogo.ToLink());
    }

    [Fact]
    public void Constructor_VinculoExistente_CargaSusDatos()
    {
        var carpeta = Crear(LinkRef.ToExternal(LinkKind.File, @"..\Informes\"));
        Assert.Equal("Editar vínculo", carpeta.Title);
        Assert.Equal(LinkTargetKind.Folder, carpeta.Kind);
        Assert.Equal(@"C:\Mapas\Informes\", carpeta.Path);
        Assert.True(carpeta.UseRelativePath);

        var absoluto = Crear(LinkRef.ToExternal(LinkKind.File, @"C:\a\b.pdf"));
        Assert.Equal(LinkTargetKind.File, absoluto.Kind);
        Assert.False(absoluto.UseRelativePath);

        var nodo = Crear(LinkRef.ToNode(_b.Id));
        Assert.Equal(LinkTargetKind.Node, nodo.Kind);
        Assert.Equal(_b.Id, nodo.SelectedNode?.Value);
    }

    [Fact]
    public void ToLink_DatosNoValidos_Lanza()
    {
        Assert.Throws<InvalidOperationException>(() => Crear().ToLink());
    }
}
