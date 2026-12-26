using System.IO;
using SGMM.App.Services;
using SGMM.Core.Model;
using SGMM.Core.Styles;
using SGMM.Persistence;

namespace SGMM.App.Tests.Services;

/// <summary>Carpetas temporales para las bibliotecas del usuario, la corporativa y las preferencias.</summary>
internal sealed class CarpetasDeEstilos : IDisposable
{
    private readonly DirectoryInfo _raiz = Directory.CreateTempSubdirectory("sgmm-estilos-");

    public string Usuario => Path.Combine(_raiz.FullName, "usuario");

    public string Corporativa => Path.Combine(_raiz.FullName, "corporativa");

    public string Preferencias => Path.Combine(_raiz.FullName, "estilos.json");

    public string Raiz => _raiz.FullName;

    public static IReadOnlyList<ExampleStyleLibrary> Ejemplos { get; } =
    [
        new("rojo", new StyleLibrary { Name = "Rojo", Settings = new GeneralSettings { Background = new ColorRgba(255, 0, 0) } }),
        new("azul", new StyleLibrary { Name = "Azul", Settings = new GeneralSettings { Background = new ColorRgba(0, 0, 255) } }),
    ];

    public StyleLibraryStore Almacen(string? variableDeEntorno = null) =>
        new(Ejemplos, Usuario, Preferencias, variableDeEntorno ?? string.Empty);

    public void Dispose() => _raiz.Delete(recursive: true);
}

public sealed class StyleLibraryStoreTests : IDisposable
{
    private readonly CarpetasDeEstilos _carpetas = new();

    public void Dispose() => _carpetas.Dispose();

    private static StyleLibrary Biblioteca(string nombre) =>
        StyleLibrary.FromMap(MindMap.Create("Mapa", "Pruebas"), nombre);

    [Fact]
    public void LoadAll_SinCarpetas_SoloLosEjemplosPorNombre()
    {
        var listado = _carpetas.Almacen().LoadAll();

        Assert.Equal(["Azul", "Rojo"], listado.Entries.Select(e => e.Library.Name));
        Assert.All(listado.Entries, e => Assert.Equal(StyleLibrarySource.Example, e.Source));
        Assert.All(listado.Entries, e => Assert.False(e.CanDelete));
        Assert.Empty(listado.Problems);
    }

    [Fact]
    public void SaveToUserFolder_CreaLaCarpetaYApareceEnLaLista()
    {
        var almacen = _carpetas.Almacen();

        var entrada = almacen.SaveToUserFolder(Biblioteca("Mi estilo"));

        Assert.Equal(Path.Combine(_carpetas.Usuario, "Mi estilo.tmmstyle"), entrada.FilePath);
        var usuario = Assert.Single(almacen.LoadAll().Entries, e => e.Source == StyleLibrarySource.User);
        Assert.Equal("Mi estilo", usuario.Library.Name);
        Assert.Equal(entrada.Key, usuario.Key);
        Assert.True(usuario.CanDelete);
    }

    [Fact]
    public void SaveToUserFolder_MismoNombre_SustituyeElArchivo()
    {
        var almacen = _carpetas.Almacen();
        almacen.SaveToUserFolder(Biblioteca("Mi estilo"));

        almacen.SaveToUserFolder(Biblioteca("Mi estilo") with { Description = "Nueva" });

        var usuario = Assert.Single(almacen.LoadAll().Entries, e => e.Source == StyleLibrarySource.User);
        Assert.Equal("Nueva", usuario.Library.Description);
    }

    [Theory]
    [InlineData("Obra: fase 1/2?", "Obra_ fase 1_2_")]
    [InlineData("   ", "Estilo")]
    [InlineData("Fin con punto.", "Fin con punto")]
    public void SafeFileName_QuitaLosCaracteresNoValidos(string nombre, string esperado)
    {
        Assert.Equal(esperado, StyleLibraryStore.SafeFileName(nombre));
    }

    [Fact]
    public void Import_CopiaALaCarpetaDelUsuarioSinSustituir()
    {
        var almacen = _carpetas.Almacen();
        almacen.SaveToUserFolder(Biblioteca("Compartido"));
        var origen = Path.Combine(_carpetas.Raiz, "de un compañero.tmmstyle");
        TmmStyleFile.Save(Biblioteca("Compartido") with { Description = "Importada" }, origen);

        var (entrada, avisos) = almacen.Import(origen);

        Assert.Empty(avisos);
        Assert.Equal(Path.Combine(_carpetas.Usuario, "Compartido (2).tmmstyle"), entrada.FilePath);
        Assert.Equal(2, almacen.LoadAll().Entries.Count(e => e.Source == StyleLibrarySource.User));
        Assert.True(File.Exists(origen));
    }

    [Fact]
    public void Import_ArchivoNoValido_Lanza()
    {
        var origen = Path.Combine(_carpetas.Raiz, "roto.tmmstyle");
        File.WriteAllText(origen, "no es XML");

        Assert.Throws<TmmFormatException>(() => _carpetas.Almacen().Import(origen));
    }

    [Fact]
    public void LoadAll_ArchivoDanadoEnLaCarpeta_SeOmiteYSeAvisa()
    {
        var almacen = _carpetas.Almacen();
        almacen.SaveToUserFolder(Biblioteca("Buena"));
        File.WriteAllText(Path.Combine(_carpetas.Usuario, "rota.tmmstyle"), "<x/>");

        var listado = almacen.LoadAll();

        Assert.Single(listado.Entries, e => e.Source == StyleLibrarySource.User);
        Assert.Contains(listado.Problems, p => p.Contains("rota.tmmstyle", StringComparison.Ordinal));
    }

    [Fact]
    public void Delete_BorraElArchivoYQuitaLaPredeterminada()
    {
        var almacen = _carpetas.Almacen();
        var entrada = almacen.SaveToUserFolder(Biblioteca("Borrable"));
        almacen.SetDefault(entrada.Key);

        almacen.Delete(entrada);

        Assert.False(File.Exists(entrada.FilePath));
        Assert.Null(almacen.DefaultKey);
    }

    [Fact]
    public void UpdateProperties_NombreNuevo_RenombraElArchivoYConservaElContenido()
    {
        var almacen = _carpetas.Almacen();
        var original = almacen.SaveToUserFolder(Biblioteca("Antiguo"));

        var entrada = almacen.UpdateProperties(original, "  Nuevo ", "  Descripción nueva ");

        Assert.Equal(Path.Combine(_carpetas.Usuario, "Nuevo.tmmstyle"), entrada.FilePath);
        Assert.False(File.Exists(original.FilePath));
        var usuario = Assert.Single(almacen.LoadAll().Entries, e => e.Source == StyleLibrarySource.User);
        Assert.Equal("Nuevo", usuario.Library.Name);
        Assert.Equal("Descripción nueva", usuario.Library.Description);
        Assert.Equal(entrada.Key, usuario.Key);
        Assert.True((original.Library with { Name = "Nuevo", Description = "Descripción nueva" }).HasSameContent(usuario.Library));
    }

    [Fact]
    public void UpdateProperties_MismoNombre_SoloCambiaLaDescripcion()
    {
        var almacen = _carpetas.Almacen();
        var original = almacen.SaveToUserFolder(Biblioteca("Mío") with { Description = "Antes" });

        var entrada = almacen.UpdateProperties(original, "Mío", "   ");

        Assert.Equal(original.FilePath, entrada.FilePath);
        Assert.Equal(original.Key, entrada.Key);
        Assert.Null(Assert.Single(almacen.LoadAll().Entries, e => e.Source == StyleLibrarySource.User).Library.Description);
    }

    [Fact]
    public void UpdateProperties_EraLaPredeterminada_LoSigueSiendo()
    {
        var almacen = _carpetas.Almacen();
        var original = almacen.SaveToUserFolder(Biblioteca("Antiguo"));
        almacen.SetDefault(original.Key);

        var entrada = almacen.UpdateProperties(original, "Nuevo", null);

        Assert.Equal(entrada.Key, almacen.DefaultKey);
        Assert.Equal("Nuevo", almacen.LoadDefault()!.Name);
    }

    [Fact]
    public void UpdateProperties_NombreDeOtraBiblioteca_LanzaSinCambiarNada()
    {
        var almacen = _carpetas.Almacen();
        var primera = almacen.SaveToUserFolder(Biblioteca("Primera"));
        almacen.SaveToUserFolder(Biblioteca("Segunda") with { Description = "La otra" });

        Assert.True(almacen.WouldCollide(primera, "segunda"));
        Assert.Throws<InvalidOperationException>(() => almacen.UpdateProperties(primera, "Segunda", null));

        Assert.Equal(["Primera", "Segunda"], almacen.LoadAll().Entries.Where(e => e.Source == StyleLibrarySource.User).Select(e => e.Library.Name));
        Assert.Equal("La otra", almacen.LoadAll().Entries.Single(e => e.Library.Name == "Segunda").Library.Description);
    }

    [Fact]
    public void WouldCollide_SuPropioNombre_EsFalso()
    {
        var almacen = _carpetas.Almacen();
        var entrada = almacen.SaveToUserFolder(Biblioteca("Mío"));

        Assert.False(almacen.WouldCollide(entrada, "Mío"));
        Assert.False(almacen.WouldCollide(entrada, "Libre"));
    }

    [Fact]
    public void UpdateProperties_Ejemplo_Lanza()
    {
        var almacen = _carpetas.Almacen();

        Assert.Throws<InvalidOperationException>(() => almacen.UpdateProperties(almacen.LoadAll().Entries[0], "Otro", null));
    }

    [Fact]
    public void Delete_Ejemplo_Lanza()
    {
        var almacen = _carpetas.Almacen();

        Assert.Throws<InvalidOperationException>(() => almacen.Delete(almacen.LoadAll().Entries[0]));
    }

    [Fact]
    public void CarpetaCorporativa_SusBibliotecasSonDeSoloLectura()
    {
        Directory.CreateDirectory(_carpetas.Corporativa);
        TmmStyleFile.Save(Biblioteca("TYPSA común"), Path.Combine(_carpetas.Corporativa, "typsa.tmmstyle"));
        var almacen = _carpetas.Almacen();

        almacen.SetCorporateFolder(_carpetas.Corporativa);

        var corporativa = Assert.Single(almacen.LoadAll().Entries, e => e.Source == StyleLibrarySource.Corporate);
        Assert.Equal("TYPSA común", corporativa.Library.Name);
        Assert.False(corporativa.CanDelete);
    }

    [Fact]
    public void CarpetaCorporativa_SinConfigurar_UsaLaDeLaVariableDeEntorno()
    {
        var almacen = _carpetas.Almacen(variableDeEntorno: _carpetas.Corporativa);

        Assert.Null(almacen.ConfiguredCorporateFolder);
        Assert.Equal(_carpetas.Corporativa, almacen.CorporateFolder);

        almacen.SetCorporateFolder(@"\\servidor\estilos");
        Assert.Equal(@"\\servidor\estilos", almacen.CorporateFolder);

        almacen.SetCorporateFolder("  ");
        Assert.Equal(_carpetas.Corporativa, almacen.CorporateFolder);
    }

    [Fact]
    public void CarpetaCorporativa_QueNoExiste_SeAvisaSinFallar()
    {
        var almacen = _carpetas.Almacen();
        almacen.SetCorporateFolder(Path.Combine(_carpetas.Raiz, "no-existe"));

        var listado = almacen.LoadAll();

        Assert.Equal(2, listado.Entries.Count);
        Assert.Single(listado.Problems);
    }

    [Fact]
    public void Preferencias_SeConservanEntreSesiones()
    {
        var almacen = _carpetas.Almacen();
        var entrada = almacen.SaveToUserFolder(Biblioteca("Mía"));
        almacen.SetDefault(entrada.Key);
        almacen.SetCorporateFolder(_carpetas.Corporativa);

        var otraSesion = _carpetas.Almacen();

        Assert.Equal(entrada.Key, otraSesion.DefaultKey);
        Assert.Equal(_carpetas.Corporativa, otraSesion.ConfiguredCorporateFolder);
        Assert.Equal("Mía", otraSesion.LoadDefault()?.Name);
    }

    [Fact]
    public void Preferencias_ArchivoDanado_SeEmpiezaSinPreferencias()
    {
        File.WriteAllText(_carpetas.Preferencias, "{ esto no es JSON");

        var almacen = _carpetas.Almacen();

        Assert.Null(almacen.DefaultKey);
        Assert.Null(almacen.ConfiguredCorporateFolder);
    }

    [Fact]
    public void LoadDefault_Ejemplo_DevuelveElEjemplo()
    {
        var almacen = _carpetas.Almacen();
        almacen.SetDefault(almacen.LoadAll().Entries.Single(e => e.Library.Name == "Rojo").Key);

        Assert.Same(CarpetasDeEstilos.Ejemplos[0].Library, almacen.LoadDefault());
    }

    [Fact]
    public void LoadDefault_SinPredeterminada_EsNulo()
    {
        Assert.Null(_carpetas.Almacen().LoadDefault());
    }

    [Fact]
    public void LoadDefault_ArchivoBorradoPorFuera_EsNulo()
    {
        var almacen = _carpetas.Almacen();
        var entrada = almacen.SaveToUserFolder(Biblioteca("Efímera"));
        almacen.SetDefault(entrada.Key);
        File.Delete(entrada.FilePath!);

        Assert.Null(almacen.LoadDefault());
    }

    [Theory]
    [InlineData("usuario:..\\..\\fuera.tmmstyle")]
    [InlineData("usuario:")]
    [InlineData("otra:cosa")]
    public void LoadDefault_ClaveNoValida_EsNulo(string clave)
    {
        var almacen = _carpetas.Almacen();
        almacen.SetDefault(clave);

        Assert.Null(almacen.LoadDefault());
    }

    [Fact]
    public void Export_GuardaUnaCopiaLegible()
    {
        var destino = Path.Combine(_carpetas.Raiz, "exportada.tmmstyle");

        StyleLibraryStore.Export(Biblioteca("Exportada"), destino);

        Assert.Equal("Exportada", TmmStyleFile.Load(destino).Library.Name);
    }

    [Fact]
    public void ExampleStyleLibraries_IncluyeLosTresEjemplos()
    {
        var ejemplos = ExampleStyleLibraries.Load();

        Assert.Equal(["alto-contraste", "clasico", "corporativo-typsa"], ejemplos.Select(e => e.Id));
        Assert.Equal(["Alto contraste", "Clásico", "Corporativo TYPSA"], ejemplos.Select(e => e.Library.Name));
    }
}
