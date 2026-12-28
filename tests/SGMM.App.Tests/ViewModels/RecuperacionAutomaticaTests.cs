using System.IO;
using SGMM.App.Services;
using SGMM.App.Shortcuts;
using SGMM.App.Tests.Services;
using SGMM.App.ViewModels;
using SGMM.Persistence;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Recuperación automática de la ventana principal: copias periódicas y recuperación al arrancar.</summary>
public sealed class RecuperacionAutomaticaTests : IDisposable
{
    private readonly string _raiz = Path.Combine(Path.GetTempPath(), $"sgmm-recuperacion-vm-{Guid.NewGuid():N}");
    private readonly DialogosDePrueba _dialogos = new();
    private readonly RelojDePrueba _reloj = new();
    private readonly AppPreferencesStore _preferencias = AppPreferencesStore.InMemory(new AppPreferences { AutoSaveMinutes = 5 });
    private readonly List<MainViewModel> _ventanas = [];

    private string Copias => Path.Combine(_raiz, "copias");

    public void Dispose()
    {
        foreach (var ventana in _ventanas)
        {
            ventana.EndRecoverySession();
        }

        if (Directory.Exists(_raiz))
        {
            Directory.Delete(_raiz, recursive: true);
        }
    }

    [Fact]
    public void AutoSaveTick_SinCambios_NoGuardaCopia()
    {
        var ventana = Crear();
        _reloj.Avanzar(TimeSpan.FromMinutes(10));

        Assert.False(ventana.AutoSaveTick());
        Assert.Empty(CopiasGuardadas());
    }

    [Fact]
    public void AutoSaveTick_ConCambiosAntesDelIntervalo_EsperaAlIntervalo()
    {
        var ventana = Crear();
        Modificar(ventana);

        _reloj.Avanzar(TimeSpan.FromMinutes(4));
        Assert.False(ventana.AutoSaveTick());

        _reloj.Avanzar(TimeSpan.FromMinutes(1));
        Assert.True(ventana.AutoSaveTick());
        Assert.Single(CopiasGuardadas());
    }

    [Fact]
    public void AutoSaveTick_CopiaGuardada_NoSeOfreceMientrasSGMMSigueAbierto()
    {
        var ventana = Crear();
        Modificar(ventana);
        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        ventana.AutoSaveTick();

        Assert.Empty(new RecoveryStore(Copias).FindRecoverable());
    }

    [Fact]
    public void AutoSaveTick_SinCambiosNuevosDesdeLaCopia_NoVuelveAGuardar()
    {
        var ventana = Crear();
        Modificar(ventana);
        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        Assert.True(ventana.AutoSaveTick());

        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        Assert.False(ventana.AutoSaveTick());

        Modificar(ventana);
        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        Assert.True(ventana.AutoSaveTick());
    }

    [Fact]
    public void AutoSaveTick_Desactivada_NoGuardaCopia()
    {
        _preferencias.Save(new AppPreferences { AutoSaveMinutes = 0 });
        var ventana = Crear();
        Modificar(ventana);
        _reloj.Avanzar(TimeSpan.FromHours(1));

        Assert.False(ventana.AutoSaveTick());
        Assert.Empty(CopiasGuardadas());
    }

    [Fact]
    public void GuardarElMapa_ConCopia_BorraLaCopia()
    {
        var ventana = Crear();
        Modificar(ventana);
        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        ventana.AutoSaveTick();

        Directory.CreateDirectory(_raiz);
        ventana.Document.SaveTo(Path.Combine(_raiz, "mapa.tmm"));

        Assert.Empty(CopiasGuardadas());
    }

    [Fact]
    public void EndRecoverySession_CierreNormal_BorraLaCopia()
    {
        var ventana = Crear();
        Modificar(ventana);
        _reloj.Avanzar(TimeSpan.FromMinutes(5));
        ventana.AutoSaveTick();

        ventana.EndRecoverySession();

        Assert.Empty(CopiasGuardadas());
        Assert.Empty(new RecoveryStore(Copias).FindRecoverable());
    }

    [Fact]
    public void OfferRecovery_SinCopias_NoPregunta()
    {
        var ventana = Crear();

        Assert.False(ventana.OfferRecovery());
        Assert.Empty(_dialogos.RecuperacionesPreguntadas);
    }

    [Fact]
    public void OfferRecovery_Recuperar_AbreElMapaConCambiosEnSuArchivo()
    {
        Directory.CreateDirectory(_raiz);
        var original = Path.Combine(_raiz, "obra.tmm");
        var antigua = RecoveryStoreTests.CrearCopiaHuerfana(Copias, "Mapa recuperado", original, "obra.tmm", DateTimeOffset.UnixEpoch);
        _dialogos.RespuestaRecuperacion = RecoveryAnswer.Recover;
        var ventana = Crear();

        Assert.True(ventana.OfferRecovery());

        Assert.Equal("Mapa recuperado", ventana.Document.Map.Root.Text);
        Assert.Equal(original, ventana.Document.FilePath);
        Assert.True(ventana.Document.IsModified);
        Assert.False(Directory.Exists(antigua));
        Assert.Single(CopiasGuardadas());
        Assert.Empty(new RecoveryStore(Copias).FindRecoverable());
    }

    [Fact]
    public void OfferRecovery_CarpetaOriginalQueYaNoExiste_AbreElMapaSinArchivo()
    {
        RecoveryStoreTests.CrearCopiaHuerfana(Copias, "Mapa", Path.Combine(_raiz, "no-existe", "obra.tmm"), "obra.tmm", DateTimeOffset.UnixEpoch);
        _dialogos.RespuestaRecuperacion = RecoveryAnswer.Recover;
        var ventana = Crear();

        ventana.OfferRecovery();

        Assert.Null(ventana.Document.FilePath);
        Assert.True(ventana.Document.IsModified);
    }

    [Fact]
    public void OfferRecovery_Descartar_BorraLaCopia()
    {
        var antigua = RecoveryStoreTests.CrearCopiaHuerfana(Copias, "Mapa", null, "Sin título", DateTimeOffset.UnixEpoch);
        _dialogos.RespuestaRecuperacion = RecoveryAnswer.Discard;
        var ventana = Crear();

        Assert.False(ventana.OfferRecovery());

        Assert.Single(_dialogos.RecuperacionesPreguntadas);
        Assert.False(Directory.Exists(antigua));
        Assert.False(ventana.Document.IsModified);
    }

    [Fact]
    public void OfferRecovery_MasTarde_ConservaLaCopia()
    {
        var antigua = RecoveryStoreTests.CrearCopiaHuerfana(Copias, "Mapa", null, "Sin título", DateTimeOffset.UnixEpoch);
        _dialogos.RespuestaRecuperacion = RecoveryAnswer.Later;
        var ventana = Crear();

        Assert.False(ventana.OfferRecovery());

        Assert.True(Directory.Exists(antigua));
        Assert.Single(new RecoveryStore(Copias).FindRecoverable());
    }

    private MainViewModel Crear()
    {
        var ventana = new MainViewModel(
            _dialogos,
            new RecentFilesStore(Path.Combine(_raiz, "recientes.json")),
            new MedidorFijo(),
            new KeyMapStore(Path.Combine(_raiz, "atajos.xml")),
            StyleOptions.Minimal,
            new StyleLibraryStore([], Path.Combine(_raiz, "estilos"), Path.Combine(_raiz, "estilos.json"), Path.Combine(_raiz, "corporativos")),
            MediaServices.None with { Preferences = _preferencias },
            recovery: new RecoveryStore(Copias),
            clock: _reloj);
        _ventanas.Add(ventana);
        return ventana;
    }

    private static void Modificar(MainViewModel ventana)
    {
        ventana.Document.SelectOnly(ventana.Document.Map.Root.Id);
        ventana.Document.AddChildCommand.Execute(null);
        ventana.Document.CancelEdit();
    }

    /// <summary>Copias guardadas por las sesiones de las pruebas (abiertas o no).</summary>
    private IEnumerable<string> CopiasGuardadas() =>
        Directory.Exists(Copias)
            ? Directory.GetDirectories(Copias).Select(c => Path.Combine(c, RecoveryStore.MapFileName)).Where(File.Exists)
            : [];

    /// <summary>Reloj que solo avanza cuando la prueba lo pide.</summary>
    private sealed class RelojDePrueba : TimeProvider
    {
        private DateTimeOffset _ahora = new(2026, 12, 28, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _ahora;

        public void Avanzar(TimeSpan tiempo) => _ahora += tiempo;
    }
}
