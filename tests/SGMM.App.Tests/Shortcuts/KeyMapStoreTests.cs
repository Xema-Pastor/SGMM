using System.IO;
using System.Windows.Input;
using System.Xml.Linq;
using SGMM.App.Shortcuts;

namespace SGMM.App.Tests.Shortcuts;

public sealed class KeyMapStoreTests : IDisposable
{
    private static readonly KeyChord CtrlShiftD = new(Key.D, ModifierKeys.Control | ModifierKeys.Shift);

    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "sgmm-pruebas-atajos", Guid.NewGuid().ToString("N"));
    private readonly CommandRegistry _registro = CommandRegistry.CreateDefault();

    private string Archivo => Path.Combine(_carpeta, "keymap.xml");

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
        {
            Directory.Delete(_carpeta, recursive: true);
        }
    }

    [Fact]
    public void SaveLoad_IdaYVuelta_RecuperaLosMismosAtajos()
    {
        var mapa = new KeyMap(_registro);
        mapa.Assign(CommandIds.Duplicate, CtrlShiftD, replace: true);
        mapa.Assign(CommandIds.AddChild, new KeyChord(Key.Insert), replace: false);
        mapa.Clear(CommandIds.Print);
        var almacen = new KeyMapStore(Archivo);

        almacen.Save(mapa);
        var leido = almacen.Load(_registro);

        foreach (var comando in _registro.All)
        {
            Assert.Equal(mapa.GetChords(comando.Id), leido.GetChords(comando.Id));
        }
    }

    [Fact]
    public void Save_SoloGuardaLosComandosCambiados()
    {
        var mapa = new KeyMap(_registro);
        mapa.Assign(CommandIds.Duplicate, CtrlShiftD, replace: true);
        mapa.Clear(CommandIds.Print);

        new KeyMapStore(Archivo).Save(mapa);

        var raiz = XDocument.Load(Archivo).Root!;
        Assert.Equal(KeyMapStore.Namespace + "keymap", raiz.Name);
        Assert.Equal("1.0", (string?)raiz.Attribute("version"));
        var comandos = raiz.Elements(KeyMapStore.Namespace + "command").ToList();
        Assert.Equal([CommandIds.Print, CommandIds.Duplicate], comandos.Select(c => (string?)c.Attribute("id")));
        Assert.Empty(comandos[0].Elements());
        Assert.Equal("Ctrl+Shift+D", comandos[1].Element(KeyMapStore.Namespace + "shortcut")!.Value);
        Assert.Empty(Directory.GetFiles(_carpeta, "*.tmp"));
    }

    [Fact]
    public void Load_SinArchivo_DevuelveLosAtajosPorDefecto()
    {
        var mapa = new KeyMapStore(Archivo).Load(_registro);

        Assert.Empty(mapa.GetCustomizations());
    }

    [Fact]
    public void Load_ArchivoDanado_DevuelveLosAtajosPorDefecto()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Archivo, "<keymap xmlns=\"urn:typsa:sgmm:keymap\"><command id=");

        var mapa = new KeyMapStore(Archivo).Load(_registro);

        Assert.Empty(mapa.GetCustomizations());
    }

    [Fact]
    public void Load_OtroXml_DevuelveLosAtajosPorDefecto()
    {
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Archivo, "<otro><command id=\"Duplicate\" /></otro>");

        var mapa = new KeyMapStore(Archivo).Load(_registro);

        Assert.Empty(mapa.GetCustomizations());
    }

    [Fact]
    public void Parse_IgnoraLoQueNoEntiende()
    {
        var documento = XDocument.Parse("""
            <keymap xmlns="urn:typsa:sgmm:keymap" version="9.0">
              <command id="Duplicate"><shortcut>Ctrl+Shift+D</shortcut><shortcut>Hiper+Q</shortcut></command>
              <command id="Delete"><shortcut>Teclita</shortcut></command>
              <command id="NoExiste"><shortcut>Ctrl+Q</shortcut></command>
              <command><shortcut>Ctrl+W</shortcut></command>
              <otro id="Save" />
            </keymap>
            """);
        var mapa = new KeyMap(_registro);

        mapa.Load(KeyMapStore.Parse(documento));

        Assert.Equal([CtrlShiftD], mapa.GetChords(CommandIds.Duplicate));
        Assert.Equal([new KeyChord(Key.Delete)], mapa.GetChords(CommandIds.Delete));
        Assert.Equal([CommandIds.Duplicate], mapa.GetCustomizations().Select(c => c.Key));
    }

    [Fact]
    public void Load_ComandoNuevoDeUnaVersionPosterior_ConservaSuAtajoPorDefecto()
    {
        // El archivo de una versión anterior no menciona Duplicar: debe seguir con Ctrl+D.
        Directory.CreateDirectory(_carpeta);
        File.WriteAllText(Archivo, """<keymap xmlns="urn:typsa:sgmm:keymap" version="1.0"><command id="Save"><shortcut>Ctrl+G</shortcut></command></keymap>""");

        var mapa = new KeyMapStore(Archivo).Load(_registro);

        Assert.Equal("Ctrl+D", mapa.GetDisplayText(CommandIds.Duplicate));
        Assert.Equal(CommandIds.Save, mapa.FindCommand(new KeyChord(Key.G, ModifierKeys.Control)));
        Assert.Empty(mapa.GetChords(CommandIds.Group));
    }

    [Fact]
    public void Path_PorDefecto_EstaEnAppDataTypsaSgmm()
    {
        var esperado = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TYPSA", "SGMM", "keymap.xml");

        Assert.Equal(esperado, new KeyMapStore().Path);
    }
}
