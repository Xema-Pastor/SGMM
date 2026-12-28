using System.Runtime.InteropServices;
using SGMM.App.Services;

namespace SGMM.App.ViewModels;

/// <summary>
/// ViewModel de la ventana Ayuda &gt; Acerca de: versión, aviso de licencia interna y avisos de terceros.
/// </summary>
public sealed class AboutViewModel
{
    /// <summary>Crea el ViewModel con la versión de este ejecutable.</summary>
    public AboutViewModel()
        : this(LegalNotices.AssemblyVersion(typeof(AboutViewModel).Assembly))
    {
    }

    /// <summary>Crea el ViewModel con la versión indicada.</summary>
    /// <param name="version">Versión de SGMM.</param>
    public AboutViewModel(string version)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        Version = version;
        LicenseText = LegalNotices.InternalLicense;
        ThirdPartyText = LegalNotices.ThirdPartyText();
        Components = LegalNotices.Components;
    }

    /// <summary>Nombre de la aplicación.</summary>
    public string ApplicationName => "SGMM - Sistema de Gestión de Mapas Mentales";

    /// <summary>Versión de SGMM.</summary>
    public string Version { get; }

    /// <summary>Línea con la versión.</summary>
    public string VersionText => $"Versión {Version}";

    /// <summary>Aviso breve de la licencia.</summary>
    public string Notice => "© TYPSA (Técnica y Proyectos, S.A.). Software propietario de uso interno exclusivo.";

    /// <summary>Entorno de ejecución, para las consultas al soporte.</summary>
    public string RuntimeText => $"{RuntimeInformation.FrameworkDescription} · {RuntimeInformation.OSDescription} · {RuntimeInformation.ProcessArchitecture}";

    /// <summary>Texto completo de la licencia de SGMM.</summary>
    public string LicenseText { get; }

    /// <summary>Avisos de los componentes de terceros, con sus licencias completas.</summary>
    public string ThirdPartyText { get; }

    /// <summary>Componentes de terceros que se distribuyen.</summary>
    public IReadOnlyList<ThirdPartyComponent> Components { get; }
}
