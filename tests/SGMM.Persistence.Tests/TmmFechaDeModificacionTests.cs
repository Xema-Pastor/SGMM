using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

public class TmmFechaDeModificacionTests
{
    private static readonly DateTimeOffset AlGuardar = new(2027, 1, 15, 9, 45, 30, TimeSpan.Zero);

    [Fact]
    public void Save_ConReloj_EscribeLaHoraDelRelojComoFechaDeModificacion()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("mapa.tmm");

        TmmFile.Save(new TmmDocument(Completo()), ruta, new RelojFijo(AlGuardar));

        Assert.Equal(AlGuardar, TmmFile.Load(ruta).Document.Map.Metadata.ModifiedAt);
    }

    [Fact]
    public void Save_ConReloj_ConservaAutorYFechaDeCreacion()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("mapa.tmm");
        var original = Completo();

        TmmFile.Save(new TmmDocument(original), ruta, new RelojFijo(AlGuardar));

        var leido = TmmFile.Load(ruta).Document.Map.Metadata;
        Assert.Equal(original.Metadata.Author, leido.Author);
        Assert.Equal(original.Metadata.CreatedAt, leido.CreatedAt);
    }

    [Fact]
    public void Save_ConReloj_NoCambiaElMapaEnMemoria()
    {
        using var carpeta = new CarpetaTemporal();
        var mapa = Completo();
        var antes = Describir(mapa);

        TmmFile.Save(new TmmDocument(mapa), carpeta.Archivo("mapa.tmm"), new RelojFijo(AlGuardar));

        Assert.Equal(antes, Describir(mapa));
    }

    [Fact]
    public void Save_ConReloj_ElRestoDelMapaSeRecuperaIgual()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("mapa.tmm");
        var original = Completo();

        TmmFile.Save(new TmmDocument(original), ruta, new RelojFijo(AlGuardar));

        var esperado = Describir(original).Replace($"{original.Metadata.ModifiedAt:O}", $"{AlGuardar:O}", StringComparison.Ordinal);
        Assert.Equal(esperado, Describir(TmmFile.Load(ruta).Document.Map));
    }

    [Fact]
    public void Save_SinReloj_EscribeLaHoraActual()
    {
        using var carpeta = new CarpetaTemporal();
        var ruta = carpeta.Archivo("mapa.tmm");
        var antes = DateTimeOffset.UtcNow;

        TmmFile.Save(new TmmDocument(Minimo()), ruta);

        var fecha = TmmFile.Load(ruta).Document.Map.Metadata.ModifiedAt;
        Assert.InRange(fecha, antes.AddSeconds(-1), DateTimeOffset.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void Write_Flujo_ConservaLaFechaDeModificacionDelMapa()
    {
        var original = Completo();

        var leido = Abrir(Guardar(original)).Document.Map.Metadata;

        Assert.Equal(original.Metadata.ModifiedAt, leido.ModifiedAt);
    }

    [Fact]
    public void Save_RelojNulo_LanzaArgumentNullException()
    {
        using var carpeta = new CarpetaTemporal();

        Assert.Throws<ArgumentNullException>(() => TmmFile.Save(new TmmDocument(Minimo()), carpeta.Archivo("mapa.tmm"), null!));
    }
}
