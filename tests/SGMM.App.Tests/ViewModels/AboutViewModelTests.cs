using System.Windows;
using System.Windows.Controls;
using SGMM.App.Services;
using SGMM.App.Tests.Export;
using SGMM.App.ViewModels;
using SGMM.App.Views;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Ayuda &gt; Acerca de: versión, licencia interna y avisos de terceros incrustados.</summary>
[Collection(nameof(NodeRenderer))]
public sealed class AboutViewModelTests
{
    [Fact]
    public void Constructor_VersionDelEjecutable_SinSufijoDeCompilacion()
    {
        var acercaDe = new AboutViewModel();

        Assert.Matches(@"^\d+\.\d+\.\d+$", acercaDe.Version);
        Assert.Equal($"Versión {acercaDe.Version}", acercaDe.VersionText);
    }

    [Fact]
    public void LicenseText_EsLaLicenciaInternaDeTypsa()
    {
        var acercaDe = new AboutViewModel("1.0.0");

        Assert.Contains("USO INTERNO EXCLUSIVO", acercaDe.LicenseText, StringComparison.Ordinal);
        Assert.Contains("TYPSA", acercaDe.Notice, StringComparison.Ordinal);
    }

    [Fact]
    public void ThirdPartyText_IncluyeCadaComponenteConSuCopyright()
    {
        var texto = new AboutViewModel("1.0.0").ThirdPartyText;

        Assert.Contains("PDFsharp", texto, StringComparison.Ordinal);
        Assert.Contains("empira Software GmbH", texto, StringComparison.Ordinal);
        Assert.Contains("Tabler Icons 3.62.0", texto, StringComparison.Ordinal);
        Assert.Contains("Paweł Kuna", texto, StringComparison.Ordinal);
        Assert.Contains(".NET Foundation and Contributors", texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Components_CadaUnoConVersionYLicenciaCompleta()
    {
        Assert.All(LegalNotices.Components, componente =>
        {
            Assert.DoesNotContain("?", componente.Version, StringComparison.Ordinal);
            Assert.Equal("MIT", componente.License);
            Assert.Contains("Permission is hereby granted", LegalNotices.LicenseText(componente), StringComparison.Ordinal);
        });
        Assert.StartsWith("6.2.4", LegalNotices.Components[0].Version, StringComparison.Ordinal);
    }

    [Fact]
    public void AssemblyVersion_EnsambladoDeSGMM_SinSufijoDeCompilacion()
    {
        Assert.DoesNotContain("+", LegalNotices.AssemblyVersion(typeof(AboutViewModel).Assembly), StringComparison.Ordinal);
    }

    [Fact]
    public void AboutWindow_SeCreaConLasDosPestanas() => HiloSta.Ejecutar(() =>
    {
        var ventana = new AboutWindow(new AboutViewModel("1.0.0"));
        ventana.Measure(new Size(1000, 1000));
        ventana.Arrange(new Rect(ventana.DesiredSize));

        var pestanas = (TabControl)((DockPanel)ventana.Content).Children[2];

        Assert.Equal("Acerca de SGMM", ventana.Title);
        Assert.Equal(2, pestanas.Items.Count);
        ventana.Close();
    });
}
