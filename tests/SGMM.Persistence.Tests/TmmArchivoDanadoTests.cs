using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

public class TmmArchivoDanadoTests
{
    [Fact]
    public void Read_ArchivoVacio_LanzaCorrupt()
    {
        var error = Assert.Throws<TmmFormatException>(() => Abrir([]));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Read_ArchivoQueNoEsZip_LanzaCorrupt()
    {
        var error = Assert.Throws<TmmFormatException>(() => Abrir("<map>esto no es un zip</map>"u8.ToArray()));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Read_ZipTruncado_LanzaCorrupt()
    {
        var paquete = Guardar(Completo());

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete[..(paquete.Length / 2)]));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Read_DatosComprimidosAlterados_LanzaCorrupt()
    {
        // Se altera el contenido comprimido de map.xml (la primera entrada tras el manifiesto),
        // sin tocar el directorio central del ZIP.
        var paquete = Guardar(Grande(500));
        var alterado = paquete.ToArray();
        for (var i = 400; i < 600; i++)
        {
            alterado[i] ^= 0x5A;
        }

        var error = Assert.Throws<TmmFormatException>(() => Abrir(alterado));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Read_SinManifiesto_LanzaMissingPart()
    {
        var paquete = ConEntrada(Guardar(Minimo()), TmmFormat.ManifestEntry, (byte[]?)null);

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.MissingPart, error.Kind);
        Assert.Contains(TmmFormat.ManifestEntry, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_SinMapa_LanzaMissingPart()
    {
        var paquete = ConEntrada(Guardar(Minimo()), TmmFormat.MapEntry, (byte[]?)null);

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.MissingPart, error.Kind);
        Assert.Contains(TmmFormat.MapEntry, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_XmlMalFormado_LanzaCorruptConElNombreDeLaParte()
    {
        var paquete = Transformar(Guardar(Completo()), TmmFormat.MapEntry, xml => xml[..(xml.Length / 2)]);

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
        Assert.Contains(TmmFormat.MapEntry, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_EstilosMalFormados_LanzaCorrupt()
    {
        var paquete = ConEntrada(Guardar(Minimo()), TmmFormat.StylesEntry, "<styles");

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Read_MapaConOtroEspacioDeNombres_LanzaCorrupt()
    {
        var paquete = Transformar(Guardar(Minimo()), TmmFormat.MapEntry, xml => xml.Replace(TmmFormat.XmlNamespace, "urn:otro", StringComparison.Ordinal));

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Read_MapaSinNodoCentral_LanzaCorrupt()
    {
        var paquete = ConEntrada(
            Guardar(Minimo()),
            TmmFormat.MapEntry,
            $"<map xmlns=\"{TmmFormat.XmlNamespace}\" schemaVersion=\"1.0\" id=\"{Guid.NewGuid()}\"><title>t</title></map>");

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Read_XmlConDtd_LanzaCorrupt()
    {
        var paquete = Transformar(
            Guardar(Minimo()),
            TmmFormat.MapEntry,
            xml => xml.Replace("?>", "?><!DOCTYPE map [<!ENTITY x \"y\">]>", StringComparison.Ordinal));

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Load_ArchivoDanadoEnDisco_LanzaCorrupt()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("danado.tmm");
        File.WriteAllBytes(ruta, [1, 2, 3, 4, 5]);

        var error = Assert.Throws<TmmFormatException>(() => TmmFile.Load(ruta));

        Assert.Equal(TmmErrorKind.Corrupt, error.Kind);
    }

    [Fact]
    public void Load_ArchivoInexistente_LanzaIOException()
    {
        using var carpeta = new CarpetaTemporal();

        Assert.ThrowsAny<IOException>(() => TmmFile.Load(carpeta.Archivo("no-existe.tmm")));
    }
}
