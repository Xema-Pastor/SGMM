using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

public class TmmGuardadoSeguroTests
{
    [Fact]
    public void Save_ArchivoNuevo_LoCreaSinDejarTemporales()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("nuevo.tmm");

        TmmFile.Save(new TmmDocument(Completo()), ruta);

        Assert.Equal([ruta], Directory.GetFiles(carpeta.Ruta));
    }

    [Fact]
    public void Save_ArchivoExistente_LoSustituye()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("mapa.tmm");
        TmmFile.Save(new TmmDocument(Minimo()), ruta);
        var nuevo = Completo();

        TmmFile.Save(new TmmDocument(nuevo), ruta, new RelojFijo(nuevo.Metadata.ModifiedAt));

        Assert.Equal(Describir(nuevo), Describir(TmmFile.Load(ruta).Document.Map));
        Assert.Single(Directory.GetFiles(carpeta.Ruta));
    }

    [Fact]
    public void Save_FalloAntesDeSustituir_ConservaElOriginalYBorraElTemporal()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("mapa.tmm");
        TmmFile.Save(new TmmDocument(Minimo()), ruta);
        var bytesOriginales = File.ReadAllBytes(ruta);
        string? temporal = null;

        var error = Assert.Throws<IOException>(() => TmmFile.Save(new TmmDocument(Completo()), ruta, TimeProvider.System, rutaTemporal =>
        {
            temporal = rutaTemporal;
            Assert.True(File.Exists(rutaTemporal));
            throw new IOException("Fallo simulado: disco lleno.");
        }));

        Assert.Equal("Fallo simulado: disco lleno.", error.Message);
        Assert.Equal(bytesOriginales, File.ReadAllBytes(ruta));
        Assert.NotNull(temporal);
        Assert.Equal(carpeta.Ruta, Path.GetDirectoryName(temporal));
        Assert.Equal([ruta], Directory.GetFiles(carpeta.Ruta));
    }

    [Fact]
    public void Save_FalloAntesDeSustituirSinOriginal_NoDejaNingunArchivo()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("nuevo.tmm");

        Assert.Throws<IOException>(() => TmmFile.Save(new TmmDocument(Completo()), ruta, TimeProvider.System, _ => throw new IOException("Fallo simulado.")));

        Assert.Empty(Directory.GetFiles(carpeta.Ruta));
    }

    [Fact]
    public void Save_ArchivoDeSoloLectura_FallaYConservaElOriginal()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("protegido.tmm");
        TmmFile.Save(new TmmDocument(Minimo()), ruta);
        var bytesOriginales = File.ReadAllBytes(ruta);
        File.SetAttributes(ruta, FileAttributes.ReadOnly);

        Assert.ThrowsAny<Exception>(() => TmmFile.Save(new TmmDocument(Completo()), ruta));

        Assert.Equal(bytesOriginales, File.ReadAllBytes(ruta));
        Assert.Equal([ruta], Directory.GetFiles(carpeta.Ruta));
    }

    [Fact]
    public void Save_CarpetaInexistente_LanzaDirectoryNotFoundException()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = Path.Combine(carpeta.Ruta, "no-existe", "mapa.tmm");

        Assert.Throws<DirectoryNotFoundException>(() => TmmFile.Save(new TmmDocument(Minimo()), ruta));
    }
}
