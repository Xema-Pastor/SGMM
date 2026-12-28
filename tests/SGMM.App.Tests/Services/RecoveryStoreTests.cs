using System.IO;
using System.Text.Json;
using SGMM.App.Services;
using SGMM.Core.Model;
using SGMM.Persistence;

namespace SGMM.App.Tests.Services;

/// <summary>Copias de recuperación: sesiones con bloqueo, copias huérfanas y limpieza.</summary>
public sealed class RecoveryStoreTests : IDisposable
{
    private readonly string _raiz = Path.Combine(Path.GetTempPath(), $"sgmm-recuperacion-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_raiz))
        {
            Directory.Delete(_raiz, recursive: true);
        }
    }

    [Fact]
    public void FindRecoverable_SinCarpeta_DevuelveVacia()
    {
        Assert.Empty(new RecoveryStore(_raiz).FindRecoverable());
    }

    [Fact]
    public void Save_SesionAbierta_GuardaLaCopiaPeroNoSeOfreceParaRecuperar()
    {
        var almacen = new RecoveryStore(_raiz);
        using var sesion = almacen.StartSession();

        Assert.True(sesion.Save(Documento("Mapa"), @"C:\mapas\mapa.tmm", "mapa.tmm"));

        Assert.True(sesion.HasCopy);
        Assert.Empty(almacen.FindRecoverable());
    }

    [Fact]
    public void Save_DosVeces_SustituyeLaCopia()
    {
        var almacen = new RecoveryStore(_raiz);
        using var sesion = almacen.StartSession();
        sesion.Save(Documento("Primera"), null, "Sin título");

        sesion.Save(Documento("Segunda"), null, "Sin título");

        var copia = TmmFile.Load(Path.Combine(sesion.Folder, RecoveryStore.MapFileName));
        Assert.Equal("Segunda", copia.Document.Map.Root.Text);
        Assert.Equal(3, Directory.GetFiles(sesion.Folder).Length);
    }

    [Fact]
    public void Clear_BorraLaCopiaYConservaLaSesion()
    {
        var almacen = new RecoveryStore(_raiz);
        using var sesion = almacen.StartSession();
        sesion.Save(Documento("Mapa"), null, "Sin título");

        sesion.Clear();

        Assert.False(sesion.HasCopy);
        Assert.True(sesion.Save(Documento("Otra vez"), null, "Sin título"));
    }

    [Fact]
    public void Dispose_CierreNormal_BorraLaCarpetaDeLaSesion()
    {
        var sesion = new RecoveryStore(_raiz).StartSession();
        sesion.Save(Documento("Mapa"), null, "Sin título");

        sesion.Dispose();

        Assert.False(Directory.Exists(sesion.Folder));
    }

    [Fact]
    public void FindRecoverable_SesionQueNoSeCerro_DevuelveLaCopiaConSusDatos()
    {
        var guardada = new DateTimeOffset(2026, 12, 28, 10, 30, 0, TimeSpan.Zero);
        var carpeta = CrearCopiaHuerfana(_raiz, "Recuperado", @"C:\mapas\obra.tmm", "obra.tmm", guardada);

        var copia = Assert.Single(new RecoveryStore(_raiz).FindRecoverable());

        Assert.Equal(carpeta, copia.FolderPath);
        Assert.Equal(@"C:\mapas\obra.tmm", copia.OriginalPath);
        Assert.Equal("obra.tmm", copia.DisplayName);
        Assert.Equal(guardada, copia.SavedAt);
        Assert.Equal("Recuperado", TmmFile.Load(copia.MapPath).Document.Map.Root.Text);
    }

    [Fact]
    public void FindRecoverable_VariasCopias_LaMasRecientePrimero()
    {
        var antes = new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero);
        CrearCopiaHuerfana(_raiz, "Antigua", null, "Sin título", antes);
        CrearCopiaHuerfana(_raiz, "Reciente", null, "Sin título", antes.AddHours(5));

        var copias = new RecoveryStore(_raiz).FindRecoverable();

        Assert.Equal(["Reciente", "Antigua"], copias.Select(c => TmmFile.Load(c.MapPath).Document.Map.Root.Text));
    }

    [Fact]
    public void FindRecoverable_CarpetaSinCopia_LaBorra()
    {
        var abandonada = Path.Combine(_raiz, "abandonada");
        Directory.CreateDirectory(abandonada);
        File.WriteAllText(Path.Combine(abandonada, RecoveryStore.LockFileName), string.Empty);

        Assert.Empty(new RecoveryStore(_raiz).FindRecoverable());
        Assert.False(Directory.Exists(abandonada));
    }

    [Fact]
    public void FindRecoverable_DatosDanados_UsaElNombrePorDefecto()
    {
        var carpeta = CrearCopiaHuerfana(_raiz, "Mapa", null, "x", DateTimeOffset.UnixEpoch);
        File.WriteAllText(Path.Combine(carpeta, RecoveryStore.InfoFileName), "{ no es json");

        var copia = Assert.Single(new RecoveryStore(_raiz).FindRecoverable());

        Assert.Equal("Sin título", copia.DisplayName);
        Assert.Null(copia.OriginalPath);
    }

    [Fact]
    public void Discard_BorraLaCopia()
    {
        CrearCopiaHuerfana(_raiz, "Mapa", null, "Sin título", DateTimeOffset.UnixEpoch);
        var almacen = new RecoveryStore(_raiz);

        RecoveryStore.Discard(almacen.FindRecoverable()[0]);

        Assert.Empty(almacen.FindRecoverable());
    }

    /// <summary>Lo que deja una sesión que se cierra de forma inesperada: copia, datos y bloqueo sin dueño.</summary>
    internal static string CrearCopiaHuerfana(string raiz, string textoCentral, string? original, string nombre, DateTimeOffset guardada)
    {
        var carpeta = Path.Combine(raiz, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpeta);
        File.WriteAllText(Path.Combine(carpeta, RecoveryStore.LockFileName), string.Empty);
        TmmFile.Save(Documento(textoCentral), Path.Combine(carpeta, RecoveryStore.MapFileName));
        File.WriteAllText(
            Path.Combine(carpeta, RecoveryStore.InfoFileName),
            JsonSerializer.Serialize(new RecoveryStore.RecoveryInfo(original, nombre, guardada)));
        return carpeta;
    }

    private static TmmDocument Documento(string textoCentral) => new(MindMap.Create(textoCentral, "Pruebas"), null);
}
