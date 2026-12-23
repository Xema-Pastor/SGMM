using System.Xml.Linq;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

public class TmmVersionTests
{
    private static byte[] ConVersion(string version) => ConVersion(Guardar(Completo()), version);

    private static byte[] ConVersion(byte[] paquete, string version) =>
        Transformar(paquete, TmmFormat.ManifestEntry, xml => xml.Replace("<format version=\"1.0\" />", $"<format version=\"{version}\" />", StringComparison.Ordinal));

    [Theory]
    [InlineData("2.0")]
    [InlineData("17.3")]
    public void Read_VersionMayorPosterior_LanzaUnsupportedVersion(string version)
    {
        var error = Assert.Throws<TmmFormatException>(() => Abrir(ConVersion(version)));

        Assert.Equal(TmmErrorKind.UnsupportedVersion, error.Kind);
        Assert.Contains(version, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1")]
    [InlineData("1.0.0")]
    [InlineData("")]
    [InlineData("-1.0")]
    public void Read_VersionQueNoSeReconoce_LanzaUnsupportedVersion(string version)
    {
        var error = Assert.Throws<TmmFormatException>(() => Abrir(ConVersion(version)));

        Assert.Equal(TmmErrorKind.UnsupportedVersion, error.Kind);
    }

    [Fact]
    public void Read_ManifiestoSinVersion_LanzaUnsupportedVersion()
    {
        var paquete = Transformar(Guardar(Minimo()), TmmFormat.ManifestEntry, xml => xml.Replace("<format version=\"1.0\" />", string.Empty, StringComparison.Ordinal));

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.UnsupportedVersion, error.Kind);
    }

    [Fact]
    public void Read_VersionMenorPosterior_AbreConUnAviso()
    {
        var original = Completo();
        var paquete = Transformar(Guardar(original), TmmFormat.ManifestEntry, xml => xml.Replace("<format version=\"1.0\" />", "<format version=\"1.7\" />", StringComparison.Ordinal));

        var resultado = Abrir(paquete);

        Assert.Equal(new FormatVersion(1, 7), resultado.FileVersion);
        var aviso = Assert.Single(resultado.Warnings);
        Assert.Equal(TmmFormat.ManifestEntry, aviso.Part);
        Assert.Equal(Describir(original), Describir(resultado.Document.Map));
    }

    [Fact]
    public void Read_VersionAnteriorSinMigrador_LanzaUnsupportedVersion()
    {
        var error = Assert.Throws<TmmFormatException>(() => Abrir(ConVersion("0.9")));

        Assert.Equal(TmmErrorKind.UnsupportedVersion, error.Kind);
    }

    [Fact]
    public void Read_VersionAnteriorConMigradores_LosEncadenaHastaLaActual()
    {
        // Archivo «0.8» simulado: el título está en <titulo> y el autor en <autor>.
        var original = Completo();
        var paquete = Transformar(ConVersion(Guardar(original), "0.8"), TmmFormat.MapEntry, xml => xml
            .Replace("<title>", "<titulo>", StringComparison.Ordinal)
            .Replace("</title>", "</titulo>", StringComparison.Ordinal));
        var lector = new TmmReader([new Migrador09A10(), new MigradorTitulo08A09()]);

        var resultado = Abrir(paquete, lector);

        Assert.Equal(new FormatVersion(0, 8), resultado.FileVersion);
        Assert.Equal(["0.8→0.9", "0.9→1.0"], resultado.Warnings.Select(a => a.Message));
        Assert.Equal(Describir(original), Describir(resultado.Document.Map));
    }

    [Fact]
    public void TmmReader_MigradorQueNoAvanza_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new TmmReader([new MigradorQueNoAvanza()]));
    }

    [Fact]
    public void TmmReader_DosMigradoresConElMismoOrigen_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new TmmReader([new Migrador09A10(), new Migrador09A10()]));
    }

    [Fact]
    public void Read_ParteConVersionDeEsquemaMayorPosterior_LanzaUnsupportedVersion()
    {
        var paquete = Transformar(Guardar(Minimo()), TmmFormat.StylesEntry, xml => xml.Replace("schemaVersion=\"1.0\"", "schemaVersion=\"3.0\"", StringComparison.Ordinal));

        var error = Assert.Throws<TmmFormatException>(() => Abrir(paquete));

        Assert.Equal(TmmErrorKind.UnsupportedVersion, error.Kind);
    }

    [Theory]
    [InlineData("1.0", 1, 0, true)]
    [InlineData("12.34", 12, 34, true)]
    [InlineData("1", 0, 0, false)]
    [InlineData("a.b", 0, 0, false)]
    [InlineData(" 1.0", 0, 0, false)]
    [InlineData(null, 0, 0, false)]
    public void FormatVersion_TryParse_InterpretaMayorPuntoMenor(string? texto, int mayor, int menor, bool valido)
    {
        Assert.Equal(valido, FormatVersion.TryParse(texto, out var version));
        Assert.Equal(new FormatVersion(mayor, menor), version);
    }

    [Fact]
    public void FormatVersion_Comparacion_OrdenaPorMayorYDespuesPorMenor()
    {
        Assert.True(new FormatVersion(1, 10) > new FormatVersion(1, 9));
        Assert.True(new FormatVersion(2, 0) > new FormatVersion(1, 99));
        Assert.True(new FormatVersion(0, 9) < TmmFormat.CurrentVersion);
        Assert.Equal("1.0", TmmFormat.CurrentVersion.ToString());
    }

    private sealed class MigradorTitulo08A09 : IFormatMigrator
    {
        public FormatVersion SourceVersion => new(0, 8);

        public FormatVersion TargetVersion => new(0, 9);

        public void Migrate(TmmParts parts, ICollection<TmmWarning> warnings)
        {
            XNamespace ns = TmmFormat.XmlNamespace;
            var titulo = parts.Map.Root!.Element(ns + "titulo")!;
            titulo.Name = ns + "title";
            warnings.Add(new TmmWarning("prueba", "0.8→0.9"));
        }
    }

    private sealed class Migrador09A10 : IFormatMigrator
    {
        public FormatVersion SourceVersion => new(0, 9);

        public FormatVersion TargetVersion => new(1, 0);

        public void Migrate(TmmParts parts, ICollection<TmmWarning> warnings) =>
            warnings.Add(new TmmWarning("prueba", "0.9→1.0"));
    }

    private sealed class MigradorQueNoAvanza : IFormatMigrator
    {
        public FormatVersion SourceVersion => new(1, 0);

        public FormatVersion TargetVersion => new(1, 0);

        public void Migrate(TmmParts parts, ICollection<TmmWarning> warnings)
        {
        }
    }
}
