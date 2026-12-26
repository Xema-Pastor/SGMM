using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using static SGMM.Persistence.Tests.MapasDePrueba;

namespace SGMM.Persistence.Tests;

/// <summary>Valida las partes que escribe SGMM contra el esquema publicado en docs/formato/tmm-1.5.xsd.</summary>
public class TmmEsquemaTests
{
    private static readonly Lazy<XmlSchemaSet> Esquema = new(() =>
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "Esquema", "tmm-1.5.xsd");
        var esquemas = new XmlSchemaSet();
        using (var lector = XmlReader.Create(ruta))
        {
            esquemas.Add(TmmFormat.XmlNamespace, lector);
        }

        esquemas.Compile();
        return esquemas;
    });

    public static TheoryData<string, string> PartesDeCadaMapa
    {
        get
        {
            var datos = new TheoryData<string, string>();
            foreach (var nombre in Nombres)
            {
                foreach (var parte in new[] { TmmFormat.ManifestEntry, TmmFormat.MapEntry, TmmFormat.StylesEntry })
                {
                    datos.Add(nombre, parte);
                }
            }

            return datos;
        }
    }

    [Theory]
    [MemberData(nameof(PartesDeCadaMapa))]
    public void Write_ParteXml_CumpleElEsquema(string mapa, string parte)
    {
        var xml = LeerEntrada(Guardar(Crear(mapa)), parte);

        Assert.Empty(Validar(xml));
    }

    [Fact]
    public void Esquema_ConexionANodoInexistente_NoLoCumple()
    {
        var xml = LeerEntrada(Guardar(Completo()), TmmFormat.MapEntry);
        var documento = XDocument.Parse(xml);
        var conexion = documento.Descendants(XName.Get("connector", TmmFormat.XmlNamespace)).First();
        conexion.SetAttributeValue("target", Guid.NewGuid().ToString());

        Assert.NotEmpty(Validar(documento.ToString()));
    }

    [Fact]
    public void Esquema_ColorMalEscrito_NoLoCumple()
    {
        var xml = LeerEntrada(Guardar(Minimo()), TmmFormat.StylesEntry).Replace("background=\"#FFFFFFFF\"", "background=\"blanco\"", StringComparison.Ordinal);

        Assert.NotEmpty(Validar(xml));
    }

    [Fact]
    public void Esquema_VersionDeEsquemaDistinta_NoLoCumple()
    {
        var xml = LeerEntrada(Guardar(Minimo()), TmmFormat.MapEntry).Replace("schemaVersion=\"1.5\"", "schemaVersion=\"1.6\"", StringComparison.Ordinal);

        Assert.NotEmpty(Validar(xml));
    }

    internal static List<string> Validar(string xml)
    {
        var errores = new List<string>();
        var ajustes = new XmlReaderSettings { ValidationType = ValidationType.Schema, Schemas = Esquema.Value };
        ajustes.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;
        ajustes.ValidationEventHandler += (_, e) => errores.Add($"{e.Severity}: {e.Message} (línea {e.Exception?.LineNumber})");
        using var lector = XmlReader.Create(new MemoryStream(Encoding.UTF8.GetBytes(xml)), ajustes);
        while (lector.Read())
        {
        }

        return errores;
    }
}
