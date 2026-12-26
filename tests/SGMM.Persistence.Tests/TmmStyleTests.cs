using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using SGMM.Core.Model;
using SGMM.Core.Styles;

namespace SGMM.Persistence.Tests;

/// <summary>
/// Pruebas del formato de bibliotecas de estilos <c>.tmmstyle</c>: ida y vuelta, esquema
/// (docs/formato/tmmstyle-1.1.xsd), lectura tolerante, errores y estilos de ejemplo.
/// </summary>
public class TmmStyleTests
{
    private static readonly XNamespace Ns = TmmFormat.XmlNamespace;

    private static readonly Lazy<XmlSchemaSet> Esquema = new(() =>
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "Esquema", "tmmstyle-1.1.xsd");
        var esquemas = new XmlSchemaSet { XmlResolver = new XmlUrlResolver() };
        using (var lector = XmlReader.Create(ruta, new XmlReaderSettings { XmlResolver = new XmlUrlResolver() }))
        {
            esquemas.Add(TmmFormat.XmlNamespace, lector);
        }

        esquemas.Compile();
        return esquemas;
    });

    public static TheoryData<string> Ejemplos => new(ArchivosDeEjemplo());

    private static string[] ArchivosDeEjemplo() =>
        [.. Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Estilos"), "*" + TmmStyleFormat.FileExtension)
            .Select(r => Path.GetFileName(r))
            .Order(StringComparer.Ordinal)];

    /// <summary>Biblioteca que usa todos los valores no predeterminados que admite el formato, con textos difíciles.</summary>
    private static StyleLibrary Completa() => new()
    {
        Name = "Estilo «especial» & <raro>\tcon tabulador",
        Description = "Línea 1\r\nLínea 2 con ñ, € y 😀",
        Settings = new GeneralSettings
        {
            Background = new ColorRgba(1, 2, 3, 4),
            Grid = new GridSettings { IsVisible = true, Spacing = 12.5, Color = new ColorRgba(5, 6, 7, 8), SnapToGrid = true },
            MenuTheme = MenuTheme.Dark,
            SelectionColor = new ColorRgba(9, 10, 11, 12),
        },
        NodeTypes =
        [
            .. StylePalette.DefaultNodeTypes,
            new NodeType
            {
                Id = "nodo.todo",
                Name = "Todo cambiado",
                Shape = "flujo.decision",
                CornerRadius = 1.25,
                Fill = new ColorRgba(10, 20, 30, 40),
                FillStyle = FillStyle.HorizontalGradient,
                FillEnd = new ColorRgba(50, 60, 70, 80),
                BorderColor = new ColorRgba(90, 100, 110, 120),
                BorderThickness = 0.5,
                BorderStyle = LineStyle.Dotted,
                HasShadow = true,
                Padding = 2,
                FontFamily = "Consolas",
                FontSize = 7.75,
                IsBold = true,
                IsItalic = true,
                TextColor = new ColorRgba(130, 140, 150, 160),
                TextAlignment = TextAlign.Right,
                MinWidth = 1,
                MinHeight = 2,
                MaxWidth = 3,
            },
        ],
        ConnectorTypes =
        [
            .. StylePalette.DefaultConnectorTypes,
            new ConnectorType
            {
                Id = "conector.todo",
                Name = "Todo cambiado",
                Color = new ColorRgba(1, 1, 1, 1),
                Thickness = 4.5,
                LineStyle = LineStyle.Dotted,
                Routing = ConnectorRouting.OrgChart,
                CornerRadius = 0,
                StartCap = LineCap.Diamond,
                StartCapSize = 3,
                EndCap = LineCap.Square,
                EndCapSize = 4,
                LabelFontFamily = "Arial",
                LabelFontSize = 13,
                LabelIsBold = true,
                LabelIsItalic = true,
                LabelColor = new ColorRgba(2, 2, 2, 2),
                LabelBackground = ColorRgba.Transparent,
            },
        ],
        GroupTypes =
        [
            new GroupType { Id = BuiltInStyleIds.DefaultGroup, Name = "Grupo" },
            new GroupType
            {
                Id = "grupo.todo",
                Name = "Zona",
                Shape = ShapeIds.Ellipse,
                Fill = new ColorRgba(3, 3, 3, 3),
                BorderColor = new ColorRgba(4, 4, 4, 4),
                BorderThickness = 6,
                BorderStyle = LineStyle.Solid,
                Padding = 0,
            },
        ],
    };

    private static byte[] Escribir(StyleLibrary biblioteca)
    {
        using var flujo = new MemoryStream();
        TmmStyleFile.Write(biblioteca, flujo);
        return flujo.ToArray();
    }

    private static TmmStyleLoadResult Leer(string xml) => TmmStyleFile.Read(new MemoryStream(Encoding.UTF8.GetBytes(xml)), "Archivo");

    private static TmmStyleLoadResult Leer(byte[] bytes) => TmmStyleFile.Read(new MemoryStream(bytes), "Archivo");

    private static string Xml(StyleLibrary biblioteca) => Encoding.UTF8.GetString(Escribir(biblioteca));

    private static string ConRaiz(string atributos, string contenido = "") =>
        $"<styleLibrary xmlns=\"{TmmFormat.XmlNamespace}\" {atributos}>{contenido}</styleLibrary>";

    // ───────────────────────────── Ida y vuelta ─────────────────────────────

    [Fact]
    public void WriteRead_BibliotecaCompleta_DevuelveLaMisma()
    {
        var original = Completa();

        var leida = Leer(Escribir(original));

        Assert.Empty(leida.Warnings);
        Assert.Equal(TmmStyleFormat.CurrentVersion, leida.FileVersion);
        Assert.True(original.HasSameContent(leida.Library));
    }

    [Fact]
    public void WriteRead_EstiloDeUnMapa_DevuelveElMismo()
    {
        var mapa = MindMap.Create("Mapa", "Pruebas");
        var original = StyleLibrary.FromMap(mapa, "Predeterminado");

        var leida = Leer(Escribir(original));

        Assert.Empty(leida.Warnings);
        Assert.True(original.HasSameContent(leida.Library));
    }

    [Fact]
    public void WriteRead_BibliotecaSinTiposNiDescripcion_DevuelveLaMisma()
    {
        var original = new StyleLibrary { Name = "Vacía" };

        var leida = Leer(Escribir(original));

        Assert.Empty(leida.Warnings);
        Assert.True(original.HasSameContent(leida.Library));
        Assert.Null(leida.Library.Description);
    }

    [Fact]
    public void WriteRead_DosVeces_ProduceLosMismosBytes()
    {
        var primera = Escribir(Completa());

        var segunda = Escribir(Leer(primera).Library);

        Assert.Equal(primera, segunda);
    }

    [Fact]
    public void SaveLoad_EnDisco_DevuelveLaMismaYNoDejaTemporales()
    {
        var carpeta = Directory.CreateTempSubdirectory("sgmm-estilos-");
        try
        {
            var ruta = Path.Combine(carpeta.FullName, "mi estilo" + TmmStyleFormat.FileExtension);
            TmmStyleFile.Save(Completa(), ruta);
            TmmStyleFile.Save(Completa() with { Name = "Sobrescrita" }, ruta);

            var leida = TmmStyleFile.Load(ruta);

            Assert.Equal("Sobrescrita", leida.Library.Name);
            Assert.True((Completa() with { Name = "Sobrescrita" }).HasSameContent(leida.Library));
            Assert.Equal([ruta], Directory.GetFiles(carpeta.FullName));
        }
        finally
        {
            carpeta.Delete(recursive: true);
        }
    }

    [Fact]
    public void Write_UsaUtf8SinBomYLaRaizEsperada()
    {
        var bytes = Escribir(Completa());
        var raiz = XDocument.Parse(Encoding.UTF8.GetString(bytes)).Root!;

        Assert.NotEqual(0xEF, bytes[0]);
        Assert.Equal(Ns + "styleLibrary", raiz.Name);
        Assert.Equal("1.1", (string?)raiz.Attribute("formatVersion"));
    }

    // ───────────────────────────── Esquema ─────────────────────────────

    [Fact]
    public void Write_BibliotecaCompleta_CumpleElEsquema()
    {
        Assert.Empty(Validar(Xml(Completa())));
    }

    [Fact]
    public void Write_BibliotecaVacia_CumpleElEsquema()
    {
        Assert.Empty(Validar(Xml(new StyleLibrary { Name = "Vacía" })));
    }

    [Fact]
    public void Esquema_SinNombre_NoLoCumple()
    {
        var xml = Xml(new StyleLibrary { Name = "X" }).Replace(" name=\"X\"", string.Empty, StringComparison.Ordinal);

        Assert.NotEmpty(Validar(xml));
    }

    [Fact]
    public void Esquema_IdDeTipoRepetido_NoLoCumple()
    {
        var biblioteca = new StyleLibrary
        {
            Name = "X",
            NodeTypes = [new NodeType { Id = "a", Name = "A" }, new NodeType { Id = "b", Name = "B" }],
        };
        var xml = Xml(biblioteca).Replace("id=\"b\"", "id=\"a\"", StringComparison.Ordinal);

        Assert.NotEmpty(Validar(xml));
    }

    // ───────────────────────────── Ejemplos ─────────────────────────────

    [Fact]
    public void Ejemplos_SonLosTresPrevistos()
    {
        var nombres = ArchivosDeEjemplo().Select(a => TmmStyleFile.Load(RutaDeEjemplo(a)).Library.Name).Order(StringComparer.Ordinal);

        Assert.Equal(["Alto contraste", "Clásico", "Corporativo TYPSA"], nombres);
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void Ejemplo_SeLeeSinAvisosYCumpleElEsquema(string archivo)
    {
        var ruta = RutaDeEjemplo(archivo);

        var leida = TmmStyleFile.Load(ruta);

        Assert.Empty(leida.Warnings);
        Assert.Empty(Validar(File.ReadAllText(ruta)));
        Assert.False(string.IsNullOrWhiteSpace(leida.Library.Description));
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void Ejemplo_TieneTodosLosTiposIntegrados(string archivo)
    {
        var biblioteca = TmmStyleFile.Load(RutaDeEjemplo(archivo)).Library;

        Assert.Equal(
            [BuiltInStyleIds.CentralNode, BuiltInStyleIds.MainNode, BuiltInStyleIds.SecondaryNode, BuiltInStyleIds.PlainTextNode],
            biblioteca.NodeTypes.Select(t => t.Id).Take(4));
        Assert.Equal([BuiltInStyleIds.HierarchicalConnector, BuiltInStyleIds.FreeConnector], biblioteca.ConnectorTypes.Select(t => t.Id));
        Assert.Equal([BuiltInStyleIds.DefaultGroup], biblioteca.GroupTypes.Select(t => t.Id));
        Assert.Equal(
            StylePalette.DefaultNodeTypes.Select(t => t.Name),
            biblioteca.NodeTypes.Take(4).Select(t => t.Name));
    }

    [Theory]
    [MemberData(nameof(Ejemplos))]
    public void Ejemplo_EscribeTodosLosAtributos_IdaYVueltaExacta(string archivo)
    {
        var biblioteca = TmmStyleFile.Load(RutaDeEjemplo(archivo)).Library;

        var normalizado = XDocument.Parse(Xml(biblioteca));
        var original = XDocument.Load(RutaDeEjemplo(archivo));

        Assert.True(XNode.DeepEquals(original.Root, normalizado.Root), "El ejemplo debe estar escrito como lo escribe SGMM, con todos los atributos.");
    }

    // ───────────────────────────── Lectura tolerante ─────────────────────────────

    [Fact]
    public void Read_SinNombre_UsaElNombreDeRespaldoYAvisa()
    {
        var leida = Leer(ConRaiz("formatVersion=\"1.0\""));

        Assert.Equal("Archivo", leida.Library.Name);
        Assert.Contains(leida.Warnings, w => w.Message.Contains("no tiene nombre", StringComparison.Ordinal));
    }

    [Fact]
    public void Load_SinNombre_UsaElNombreDelArchivo()
    {
        var ruta = Path.Combine(Path.GetTempPath(), $"Mi estilo {Guid.NewGuid():N}.tmmstyle");
        File.WriteAllText(ruta, ConRaiz("formatVersion=\"1.0\""));
        try
        {
            Assert.Equal(Path.GetFileNameWithoutExtension(ruta), TmmStyleFile.Load(ruta).Library.Name);
        }
        finally
        {
            File.Delete(ruta);
        }
    }

    [Fact]
    public void Read_SinAjustes_UsaLosPredeterminadosYAvisa()
    {
        var leida = Leer(ConRaiz("formatVersion=\"1.0\" name=\"X\""));

        Assert.Equal(new GeneralSettings(), leida.Library.Settings);
        Assert.Single(leida.Warnings);
    }

    [Fact]
    public void Read_AtributosYElementosDesconocidos_SeIgnoranConAviso()
    {
        var xml = Xml(new StyleLibrary { Name = "X" })
            .Replace("name=\"X\"", "name=\"X\" autor=\"Ana\"", StringComparison.Ordinal)
            .Replace("</styleLibrary>", "<iconos /></styleLibrary>", StringComparison.Ordinal);

        var leida = Leer(xml);

        Assert.Equal("X", leida.Library.Name);
        Assert.Equal(2, leida.Warnings.Count);
    }

    [Fact]
    public void Read_ValorNoValido_UsaElPredeterminadoYAvisa()
    {
        var biblioteca = new StyleLibrary { Name = "X", NodeTypes = [new NodeType { Id = "a", Name = "A", Fill = new ColorRgba(1, 2, 3) }] };
        var xml = Xml(biblioteca).Replace("fill=\"#010203FF\"", "fill=\"rojo\"", StringComparison.Ordinal);

        var leida = Leer(xml);

        Assert.Equal(ColorRgba.White, leida.Library.NodeTypes[0].Fill);
        Assert.Single(leida.Warnings);
    }

    [Fact]
    public void Read_TiposConIdRepetidoOVacio_SeDescartanConAviso()
    {
        var biblioteca = new StyleLibrary
        {
            Name = "X",
            NodeTypes = [new NodeType { Id = "a", Name = "A" }, new NodeType { Id = "b", Name = "B" }, new NodeType { Id = "c", Name = "C" }],
        };
        var xml = Xml(biblioteca)
            .Replace("id=\"b\"", "id=\"a\"", StringComparison.Ordinal)
            .Replace("id=\"c\"", "id=\" \"", StringComparison.Ordinal);

        var leida = Leer(xml);

        Assert.Equal(["A"], leida.Library.NodeTypes.Select(t => t.Name));
        Assert.Equal(2, leida.Warnings.Count);
    }

    [Fact]
    public void Read_VersionMenorPosterior_SeLeeConAviso()
    {
        var xml = Xml(new StyleLibrary { Name = "X" }).Replace("formatVersion=\"1.1\"", "formatVersion=\"1.4\"", StringComparison.Ordinal);

        var leida = Leer(xml);

        Assert.Equal(new FormatVersion(1, 4), leida.FileVersion);
        Assert.Single(leida.Warnings);
    }

    // ───────────────────────────── Errores ─────────────────────────────

    [Theory]
    [InlineData("formatVersion=\"2.0\" name=\"X\"")]
    [InlineData("formatVersion=\"uno\" name=\"X\"")]
    [InlineData("name=\"X\"")]
    public void Read_VersionNoAdmitida_Lanza(string atributos)
    {
        var e = Assert.Throws<TmmFormatException>(() => Leer(ConRaiz(atributos)));

        Assert.Equal(TmmErrorKind.UnsupportedVersion, e.Kind);
    }

    [Theory]
    [InlineData("esto no es XML")]
    [InlineData("<styleLibrary formatVersion=\"1.0\" name=\"Sin espacio de nombres\" />")]
    [InlineData("<styles xmlns=\"urn:typsa:sgmm:tmm\" schemaVersion=\"1.2\" />")]
    [InlineData("<?xml version=\"1.0\"?><!DOCTYPE x [<!ENTITY e \"e\">]><styleLibrary xmlns=\"urn:typsa:sgmm:tmm\" formatVersion=\"1.0\" name=\"&e;\" />")]
    public void Read_NoEsUnaBiblioteca_Lanza(string xml)
    {
        var e = Assert.Throws<TmmFormatException>(() => Leer(xml));

        Assert.Equal(TmmErrorKind.Corrupt, e.Kind);
    }

    [Fact]
    public void Load_ArchivoQueNoExiste_LanzaIOException()
    {
        Assert.ThrowsAny<IOException>(() => TmmStyleFile.Load(Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.tmmstyle")));
    }

    private static string RutaDeEjemplo(string archivo) => Path.Combine(AppContext.BaseDirectory, "Estilos", archivo);

    private static List<string> Validar(string xml)
    {
        var errores = new List<string>();
        var ajustes = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = Esquema.Value };
        ajustes.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
        ajustes.ValidationEventHandler += (_, e) => errores.Add($"{e.Severity}: {e.Message} (línea {e.Exception?.LineNumber})");
        using var lector = XmlReader.Create(new StringReader(xml), ajustes);
        while (lector.Read())
        {
        }

        return errores;
    }
}
