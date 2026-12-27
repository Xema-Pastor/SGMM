using System.Diagnostics;
using System.IO;

namespace SGMM.App.Services;

/// <summary>
/// Abre los destinos de los vínculos (páginas web, carpetas y archivos) con el programa que tenga
/// asignado Windows, y comprueba si existen. Separado para que los ViewModels se puedan probar sin
/// abrir nada.
/// </summary>
public interface ILinkLauncher
{
    /// <summary>Indica si existe el archivo.</summary>
    /// <param name="path">Ruta absoluta.</param>
    bool FileExists(string path);

    /// <summary>Indica si existe la carpeta.</summary>
    /// <param name="path">Ruta absoluta.</param>
    bool DirectoryExists(string path);

    /// <summary>
    /// Abre el destino: una URL con el navegador, una carpeta con el Explorador de Windows y un
    /// archivo con su aplicación predeterminada.
    /// </summary>
    /// <param name="target">URL o ruta absoluta.</param>
    /// <exception cref="InvalidOperationException">Si no se puede abrir.</exception>
    void Open(string target);
}

/// <summary>Abre los vínculos con <see cref="Process.Start(ProcessStartInfo)"/> y <c>UseShellExecute</c>.</summary>
public sealed class ShellLinkLauncher : ILinkLauncher
{
    /// <inheritdoc />
    public bool FileExists(string path) => File.Exists(path);

    /// <inheritdoc />
    public bool DirectoryExists(string path) => Directory.Exists(path);

    /// <inheritdoc />
    public void Open(string target)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            throw new InvalidOperationException(e.Message, e);
        }
    }
}

/// <summary>No abre nada (para las pruebas que no usan vínculos): nada existe y abrir falla.</summary>
public sealed class NoLinkLauncher : ILinkLauncher
{
    /// <summary>Instancia única.</summary>
    public static NoLinkLauncher Instance { get; } = new();

    /// <inheritdoc />
    public bool FileExists(string path) => false;

    /// <inheritdoc />
    public bool DirectoryExists(string path) => false;

    /// <inheritdoc />
    public void Open(string target) => throw new InvalidOperationException("No se pueden abrir vínculos.");
}
