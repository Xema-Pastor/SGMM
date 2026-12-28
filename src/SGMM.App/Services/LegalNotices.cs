using System.IO;
using System.Reflection;
using System.Text;
using SGMM.App.Icons;

namespace SGMM.App.Services;

/// <summary>Componente de terceros que se distribuye con SGMM.</summary>
/// <param name="Name">Nombre.</param>
/// <param name="Version">Versión.</param>
/// <param name="License">Licencia (por ejemplo, «MIT»).</param>
/// <param name="Usage">Para qué lo usa SGMM.</param>
/// <param name="Url">Página del proyecto.</param>
/// <param name="LicenseResource">Recurso incrustado con el texto de la licencia.</param>
public sealed record ThirdPartyComponent(string Name, string Version, string License, string Usage, string Url, string LicenseResource);

/// <summary>
/// Aviso de licencia de SGMM y avisos de los componentes de terceros que se distribuyen con él, para
/// la ventana Acerca de. Los textos van incrustados en el ejecutable: así acompañan a cualquier copia
/// de <c>SGMM.exe</c>, aunque se copie sin la carpeta <c>licencias</c>. La lista completa, con las
/// dependencias que solo usan las pruebas, está en <c>THIRD-PARTY-NOTICES.md</c>.
/// </summary>
public static class LegalNotices
{
    private const string Prefix = "SGMM.App.Legal.";

    /// <summary>Componentes de terceros que se distribuyen con la aplicación.</summary>
    public static IReadOnlyList<ThirdPartyComponent> Components { get; } =
    [
        new(
            "PDFsharp (PDFsharp-WPF)",
            AssemblyVersion(typeof(PdfSharp.Pdf.PdfDocument).Assembly),
            "MIT",
            "Exportación a PDF.",
            "https://docs.pdfsharp.net/",
            "pdfsharp-LICENSE.txt"),
        new(
            "Tabler Icons",
            TablerIconProvider.Version,
            "MIT",
            "Iconos de los nodos y el indicador de vínculo.",
            "https://tabler.io/icons",
            "tabler-icons-LICENSE.txt"),
        new(
            ".NET, WPF y Microsoft.Extensions (Logging.Abstractions y DependencyInjection.Abstractions)",
            Environment.Version.ToString(),
            "MIT",
            "Entorno de ejecución incluido en el ejecutable, y bibliotecas que usa PDFsharp.",
            "https://dotnet.microsoft.com/",
            "dotnet-LICENSE.txt"),
    ];

    /// <summary>Texto de la licencia de SGMM (archivo <c>LICENSE</c>): software propietario de uso interno de TYPSA.</summary>
    public static string InternalLicense => ReadResource("LICENSE.txt");

    /// <summary>Texto de la licencia de un componente.</summary>
    /// <param name="component">Componente.</param>
    public static string LicenseText(ThirdPartyComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return ReadResource(component.LicenseResource);
    }

    /// <summary>Avisos de todos los componentes en texto plano: datos de cada uno y su licencia completa.</summary>
    public static string ThirdPartyText()
    {
        var text = new StringBuilder();
        text.AppendLine("SGMM incluye los siguientes componentes de código abierto, que se rigen por sus propias licencias.");
        foreach (var component in Components)
        {
            text.AppendLine();
            text.AppendLine(new string('─', 60));
            text.AppendLine($"{component.Name} {component.Version}");
            text.AppendLine($"Licencia: {component.License}");
            text.AppendLine($"Uso en SGMM: {component.Usage}");
            text.AppendLine(component.Url);
            text.AppendLine();
            text.AppendLine(LicenseText(component).TrimEnd());
        }

        return text.ToString();
    }

    /// <summary>Versión de un ensamblado sin el sufijo de compilación (<c>+…</c>).</summary>
    /// <param name="assembly">Ensamblado.</param>
    public static string AssemblyVersion(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "?";
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        return plus >= 0 ? version[..plus] : version;
    }

    private static string ReadResource(string name)
    {
        using var stream = typeof(LegalNotices).Assembly.GetManifestResourceStream(Prefix + name)
            ?? throw new InvalidOperationException($"Falta el recurso incrustado «{Prefix + name}».");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
