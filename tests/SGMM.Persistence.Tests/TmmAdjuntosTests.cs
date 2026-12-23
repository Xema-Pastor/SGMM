using System.IO.Compression;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

public class TmmAdjuntosTests
{
    [Fact]
    public void WriteRead_ImagenIncrustada_SeRecuperaByteAByte()
    {
        var documento = new TmmDocument(Completo(), [new("logo.png", Png1x1)]);

        var resultado = Abrir(Guardar(documento));

        Assert.Empty(resultado.Warnings);
        var (nombre, contenido) = Assert.Single(resultado.Document.Assets);
        Assert.Equal("logo.png", nombre);
        Assert.Equal(Png1x1, contenido.ToArray());
    }

    [Fact]
    public void WriteRead_VariosAdjuntosEnSubcarpetas_SeRecuperanTodos()
    {
        var grande = new byte[300_000];
        new Random(7).NextBytes(grande);
        var documento = new TmmDocument(Minimo(), [new("fotos/obra-01.jpg", grande), new("logo.png", Png1x1), new("iconos/a_b.svg", "<svg/>"u8.ToArray())]);

        var resultado = Abrir(Guardar(documento));

        Assert.Equal(["fotos/obra-01.jpg", "iconos/a_b.svg", "logo.png"], resultado.Document.Assets.Keys);
        Assert.Equal(grande, resultado.Document.Assets["fotos/obra-01.jpg"].ToArray());
        Assert.Equal("<svg/>"u8.ToArray(), resultado.Document.Assets["ICONOS/A_B.SVG"].ToArray());
    }

    [Fact]
    public void Write_Adjuntos_SeGuardanEnLaCarpetaAssets()
    {
        var paquete = Guardar(new TmmDocument(Minimo(), [new("logo.png", Png1x1), new("datos.svg", new byte[1000])]));

        using var zip = new ZipArchive(new MemoryStream(paquete), ZipArchiveMode.Read);
        var png = zip.GetEntry("assets/logo.png")!;
        var svg = zip.GetEntry("assets/datos.svg")!;
        Assert.Equal(png.Length, png.CompressedLength); // ya comprimido: se guarda sin recomprimir
        Assert.True(svg.CompressedLength < svg.Length);
    }

    [Fact]
    public void SaveLoad_ImagenIncrustadaEnDisco_SeRecupera()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("con-imagen.tmm");

        TmmFile.Save(new TmmDocument(Minimo(), [new("logo.png", Png1x1)]), ruta);
        var resultado = TmmFile.Load(ruta);

        Assert.Equal(Png1x1, resultado.Document.Assets["logo.png"].ToArray());
    }

    [Fact]
    public void TmmDocument_CopiaLosAdjuntos()
    {
        var bytes = Png1x1.ToArray();
        var documento = new TmmDocument(Minimo(), [new("logo.png", bytes)]);

        bytes[0] = 0;

        Assert.Equal(Png1x1, documento.Assets["logo.png"].ToArray());
    }

    [Theory]
    [InlineData("")]
    [InlineData("/logo.png")]
    [InlineData("fotos//logo.png")]
    [InlineData("fotos/")]
    [InlineData("../logo.png")]
    [InlineData("fotos/./logo.png")]
    [InlineData("fotos\\logo.png")]
    [InlineData("C:logo.png")]
    [InlineData("logo final.png")]
    [InlineData("año.png")]
    public void TmmDocument_NombreDeAdjuntoNoValido_LanzaArgumentException(string nombre)
    {
        Assert.False(TmmDocument.IsValidAssetName(nombre));
        Assert.Throws<ArgumentException>(() => new TmmDocument(Minimo(), [new(nombre, Png1x1)]));
    }

    [Fact]
    public void TmmDocument_NombreDemasiadoLargo_NoEsValido()
    {
        Assert.True(TmmDocument.IsValidAssetName(new string('a', TmmDocument.MaxAssetNameLength)));
        Assert.False(TmmDocument.IsValidAssetName(new string('a', TmmDocument.MaxAssetNameLength + 1)));
    }

    [Fact]
    public void TmmDocument_AdjuntoRepetidoSinDistinguirMayusculas_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new TmmDocument(Minimo(), [new("Logo.png", Png1x1), new("logo.PNG", Png1x1)]));
    }

    [Fact]
    public void Read_AdjuntoConNombreNoValido_AvisaYLoIgnora()
    {
        var paquete = ConEntrada(Guardar(new TmmDocument(Minimo(), [new("logo.png", Png1x1)])), "assets/../fuera.png", Png1x1);

        var resultado = Abrir(paquete);

        var aviso = Assert.Single(resultado.Warnings);
        Assert.Equal("assets/../fuera.png", aviso.Part);
        Assert.Equal(["logo.png"], resultado.Document.Assets.Keys);
    }
}
