using System.Runtime.ExceptionServices;
using System.Windows;
using SGMM.App.Tests.ViewModels;
using SGMM.App.ViewModels;
using SGMM.App.Views;
using SGMM.Core.Commands;
using SGMM.Core.Geometry;
using SGMM.Core.Model;

namespace SGMM.App.Tests.Views;

/// <summary>Indicador de vínculo del nodo y ventana Insertar vínculo (en un hilo STA, como la interfaz).</summary>
[Collection(nameof(NodeRenderer))]
public sealed class VinculosVistaTests
{
    private static void EnHiloSta(Action accion)
    {
        ExceptionDispatchInfo? error = null;
        var hilo = new Thread(() =>
        {
            try
            {
                accion();
            }
            catch (Exception e)
            {
                error = ExceptionDispatchInfo.Capture(e);
            }
        });
        hilo.SetApartmentState(ApartmentState.STA);
        hilo.Start();
        hilo.Join();
        error?.Throw();
    }

    [Fact]
    public void NodeVisual_ConVinculo_DibujaElIndicadorEnLaEsquinaSuperiorDerecha()
    {
        EnHiloSta(() =>
        {
            var mapa = MindMap.Create("Central", "Pruebas");
            var nodo = mapa.Root;
            var estilo = mapa.GetEffectiveStyle(nodo.Id);
            var visual = new NodeVisual(nodo.Id);

            visual.Update(nodo, estilo, null, 1, 0, false);
            Assert.Null(visual.LinkBadgeBounds);
            var sinVinculo = visual.Bounds;

            visual.Update(nodo, estilo, null, 1, 0, false, hasLink: true);
            var indicador = Assert.IsType<Rect>(visual.LinkBadgeBounds);
            Assert.True(indicador.Contains(new Point(visual.Bounds.Right, visual.Bounds.Top)));
            Assert.Equal(sinVinculo, visual.Bounds);
        });
    }

    [Fact]
    public void LinkWindow_SeCreaConElViewModel()
    {
        EnHiloSta(() =>
        {
            var mapa = MindMap.Create("Central", "Pruebas");
            var hijo = new AddChildNodeCommand(mapa, mapa.Root.Id, "A", new Point2D(0, 0));
            hijo.Execute();
            var modelo = new LinkDialogViewModel(mapa, hijo.CreatedNode!.Id, null, LinkRef.ToNode(mapa.Root.Id), new DialogosDePrueba());

            var ventana = new LinkWindow(modelo);

            Assert.Equal("Editar vínculo", ventana.Title);
            ventana.Close();
        });
    }
}
