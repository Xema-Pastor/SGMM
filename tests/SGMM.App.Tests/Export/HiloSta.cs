using System.Runtime.ExceptionServices;

namespace SGMM.App.Tests.Export;

/// <summary>Ejecuta una prueba en un hilo STA, como la interfaz de WPF.</summary>
internal static class HiloSta
{
    public static void Ejecutar(Action accion)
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
}
