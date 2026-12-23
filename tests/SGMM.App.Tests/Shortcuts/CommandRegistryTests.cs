using System.Reflection;
using System.Windows.Input;
using SGMM.App.Shortcuts;

namespace SGMM.App.Tests.Shortcuts;

public class CommandRegistryTests
{
    private readonly CommandRegistry _registro = CommandRegistry.CreateDefault();

    public static TheoryData<string, string> AtajosPedidos => new()
    {
        { CommandIds.AddChild, "Tab" },
        { CommandIds.AddSibling, "Enter" },
        { CommandIds.EditText, "F2" },
        { CommandIds.Delete, "Supr" },
        { CommandIds.Group, "Ctrl+G" },
        { CommandIds.Ungroup, "Ctrl+Mayús+G" },
        { CommandIds.InsertLink, "Ctrl+L" },
        { CommandIds.Print, "Ctrl+P" },
        { CommandIds.Export, "Ctrl+E" },
        { CommandIds.FitToWindow, "Ctrl+0" },
        { CommandIds.ZoomIn, "Ctrl++" },
        { CommandIds.ZoomOut, "Ctrl+-" },
        { CommandIds.NavigateUp, "Flecha arriba" },
        { CommandIds.NavigateDown, "Flecha abajo" },
        { CommandIds.NavigateLeft, "Flecha izquierda" },
        { CommandIds.NavigateRight, "Flecha derecha" },
        { CommandIds.ToggleFold, "Espacio" },
        { CommandIds.Duplicate, "Ctrl+D" },
        { CommandIds.Undo, "Ctrl+Z" },
        { CommandIds.Redo, "Ctrl+Y" },
        { CommandIds.Save, "Ctrl+S" },
    };

    [Theory]
    [MemberData(nameof(AtajosPedidos))]
    public void CreateDefault_TieneLosAtajosPedidos(string comando, string atajo)
    {
        Assert.Equal(atajo, _registro.Get(comando).Defaults[0].ToDisplayString());
    }

    [Fact]
    public void CreateDefault_RehacerTambienConCtrlMayusZ()
    {
        Assert.Equal([new KeyChord(Key.Y, ModifierKeys.Control), new KeyChord(Key.Z, ModifierKeys.Control | ModifierKeys.Shift)], _registro.Get(CommandIds.Redo).Defaults);
    }

    [Fact]
    public void CreateDefault_CadaIdentificadorTieneSuComandoYAlReves()
    {
        var constantes = typeof(CommandIds).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (string)f.GetRawConstantValue()!)
            .Order(StringComparer.Ordinal);

        Assert.Equal(constantes, _registro.All.Select(d => d.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void CreateDefault_TodosTienenNombreYCategoria()
    {
        Assert.All(_registro.All, d =>
        {
            Assert.False(string.IsNullOrWhiteSpace(d.Name));
            Assert.False(string.IsNullOrWhiteSpace(d.Category));
        });
    }

    [Fact]
    public void CreateDefault_LasFuncionesFuturasEstanMarcadas()
    {
        var futuras = _registro.All.Where(d => !d.IsAvailable).Select(d => d.Id);

        Assert.Equal([CommandIds.Print, CommandIds.Export, CommandIds.Group, CommandIds.Ungroup, CommandIds.InsertLink], futuras);
    }

    [Fact]
    public void CreateDefault_LosAtajosSinModificadoresSoloActuanEnElLienzo()
    {
        // Una tecla sola en un atajo global se dispararía al escribir en cualquier cuadro de texto.
        Assert.All(_registro.All.Where(d => d.Scope == ShortcutScope.Global).SelectMany(d => d.Defaults), c => Assert.True(c.WorksWhileTyping, c.ToString()));
    }

    [Fact]
    public void Constructor_IdentificadorRepetido_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new CommandRegistry(
        [
            new("A", "C", "Uno", ShortcutScope.Map, []),
            new("A", "C", "Dos", ShortcutScope.Map, []),
        ]));
    }

    [Fact]
    public void Constructor_AtajoPorDefectoRepetido_LanzaExcepcion()
    {
        var atajo = new KeyChord(Key.D, ModifierKeys.Control);
        Assert.Throws<ArgumentException>(() => new CommandRegistry(
        [
            new("A", "C", "Uno", ShortcutScope.Map, [atajo]),
            new("B", "C", "Dos", ShortcutScope.Map, [atajo]),
        ]));
    }

    [Fact]
    public void Constructor_AtajoPorDefectoReservado_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() => new CommandRegistry([new("A", "C", "Uno", ShortcutScope.Map, [new KeyChord(Key.Escape)])]));
    }

    [Fact]
    public void Get_ComandoDesconocido_LanzaExcepcion()
    {
        Assert.Null(_registro.Find("NoExiste"));
        Assert.Throws<KeyNotFoundException>(() => _registro.Get("NoExiste"));
    }
}
