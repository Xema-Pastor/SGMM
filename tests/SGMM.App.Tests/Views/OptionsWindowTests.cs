using System.Windows;
using System.Windows.Controls;
using SGMM.App.Services;
using SGMM.App.Tests.Export;
using SGMM.App.ViewModels;
using SGMM.App.Views;

namespace SGMM.App.Tests.Views;

/// <summary>La ventana Opciones se crea con su ViewModel y enlaza sus opciones (en un hilo STA).</summary>
[Collection(nameof(NodeRenderer))]
public sealed class OptionsWindowTests
{
    [Fact]
    public void OptionsWindow_SeCreaConLaOpcionExperimental() => HiloSta.Ejecutar(() =>
    {
        var modelo = new OptionsViewModel(new AppPreferences());
        var ventana = new OptionsWindow(modelo);
        ventana.Measure(new Size(1000, 1000));
        ventana.Arrange(new Rect(ventana.DesiredSize));

        var casilla = Buscar<CheckBox>(ventana).Single(c => c.IsChecked == false);
        casilla.IsChecked = true;

        Assert.Equal("Opciones", ventana.Title);
        Assert.True(modelo.ExperimentalFlowchartShapes);
        Assert.True(modelo.RestartRequired);
        ventana.Close();
    });

    [Fact]
    public void OptionsWindow_DesactivarLaRecuperacion_DesactivaLosMinutos() => HiloSta.Ejecutar(() =>
    {
        var modelo = new OptionsViewModel(new AppPreferences());
        var ventana = new OptionsWindow(modelo);
        ventana.Measure(new Size(1000, 1000));
        ventana.Arrange(new Rect(ventana.DesiredSize));
        var minutos = Buscar<TextBox>(ventana).Single(t => System.Windows.Automation.AutomationProperties.GetName(t) == "Minutos entre copias de recuperación");

        Buscar<CheckBox>(ventana).Single(c => c.IsChecked == true).IsChecked = false;

        Assert.False(modelo.AutoSaveEnabled);
        Assert.False(minutos.IsEnabled);
        Assert.Equal(0, modelo.ToPreferences().AutoSaveMinutes);
        ventana.Close();
    });

    private static IEnumerable<T> Buscar<T>(DependencyObject raiz)
        where T : DependencyObject
    {
        foreach (var hijo in LogicalTreeHelper.GetChildren(raiz).OfType<DependencyObject>())
        {
            if (hijo is T encontrado)
            {
                yield return encontrado;
            }

            foreach (var nieto in Buscar<T>(hijo))
            {
                yield return nieto;
            }
        }
    }
}
