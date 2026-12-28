using System.Windows;
using System.Windows.Controls;
using SGMM.App.Services;
using SGMM.App.Tests.Export;
using SGMM.App.ViewModels;
using SGMM.App.Views;

namespace SGMM.App.Tests.Views;

/// <summary>La ventana Opciones se crea con su ViewModel y enlaza la opción experimental (en un hilo STA).</summary>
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

        var casilla = Buscar<CheckBox>(ventana).Single();
        casilla.IsChecked = true;

        Assert.Equal("Opciones", ventana.Title);
        Assert.True(modelo.ExperimentalFlowchartShapes);
        Assert.True(modelo.RestartRequired);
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
