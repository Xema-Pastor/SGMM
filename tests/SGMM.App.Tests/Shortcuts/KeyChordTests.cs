using System.Windows.Input;
using SGMM.App.Shortcuts;

namespace SGMM.App.Tests.Shortcuts;

public class KeyChordTests
{
    private const ModifierKeys Ctrl = ModifierKeys.Control;
    private const ModifierKeys CtrlShift = ModifierKeys.Control | ModifierKeys.Shift;

    [Theory]
    [InlineData(Key.G, CtrlShift, "Ctrl+Mayús+G")]
    [InlineData(Key.Delete, ModifierKeys.None, "Supr")]
    [InlineData(Key.OemPlus, Ctrl, "Ctrl++")]
    [InlineData(Key.OemMinus, Ctrl, "Ctrl+-")]
    [InlineData(Key.D0, Ctrl, "Ctrl+0")]
    [InlineData(Key.Space, ModifierKeys.None, "Espacio")]
    [InlineData(Key.Up, ModifierKeys.None, "Flecha arriba")]
    [InlineData(Key.Enter, ModifierKeys.None, "Enter")]
    [InlineData(Key.F2, ModifierKeys.None, "F2")]
    [InlineData(Key.S, ModifierKeys.Alt | ModifierKeys.Shift, "Mayús+Alt+S")]
    public void ToDisplayString_TextoEnEspanol(Key tecla, ModifierKeys modificadores, string esperado)
    {
        Assert.Equal(esperado, new KeyChord(tecla, modificadores).ToDisplayString());
    }

    [Fact]
    public void Constructor_TecladoNumerico_EquivaleAlPrincipal()
    {
        Assert.Equal(new KeyChord(Key.OemPlus, Ctrl), new KeyChord(Key.Add, Ctrl));
        Assert.Equal(new KeyChord(Key.OemMinus, Ctrl), new KeyChord(Key.Subtract, Ctrl));
        Assert.Equal(new KeyChord(Key.D0, Ctrl), new KeyChord(Key.NumPad0, Ctrl));
        Assert.Equal(new KeyChord(Key.D7), new KeyChord(Key.NumPad7));
    }

    [Fact]
    public void ToStorageString_TryParse_IdaYVueltaConTodosLosAtajosPorDefecto()
    {
        var atajos = CommandRegistry.CreateDefault().All.SelectMany(d => d.Defaults)
            .Append(new KeyChord(Key.F12, ModifierKeys.Alt | ModifierKeys.Shift))
            .Append(new KeyChord(Key.OemComma, Ctrl));

        foreach (var atajo in atajos)
        {
            Assert.True(KeyChord.TryParse(atajo.ToStorageString(), out var leido), atajo.ToStorageString());
            Assert.Equal(atajo, leido);
        }
    }

    [Fact]
    public void ToStorageString_NoDependeDelIdioma()
    {
        Assert.Equal("Ctrl+Shift+G", new KeyChord(Key.G, CtrlShift).ToStorageString());
        Assert.Equal("Delete", new KeyChord(Key.Delete).ToStorageString());
    }

    [Theory]
    [InlineData("ctrl+shift+g", Key.G, CtrlShift)]
    [InlineData(" Ctrl + D ", Key.D, Ctrl)]
    [InlineData("Control+Add", Key.OemPlus, Ctrl)]
    [InlineData("Space", Key.Space, ModifierKeys.None)]
    public void TryParse_TextoValido_LoLee(string texto, Key tecla, ModifierKeys modificadores)
    {
        Assert.True(KeyChord.TryParse(texto, out var atajo));
        Assert.Equal(new KeyChord(tecla, modificadores), atajo);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Teclita")]
    [InlineData("Shift+Shift+A")]
    [InlineData("Mayús+A")]
    [InlineData("44")]
    [InlineData("Ctrl+LeftCtrl")]
    [InlineData("None")]
    public void TryParse_TextoNoValido_DevuelveFalse(string? texto)
    {
        Assert.False(KeyChord.TryParse(texto, out var atajo));
        Assert.Equal(default, atajo);
    }

    [Fact]
    public void FromEvent_ConAlt_TomaLaTeclaDelSistema()
    {
        var atajo = KeyChord.FromEvent(Key.System, Key.F, Key.None, ModifierKeys.Alt);

        Assert.Equal(new KeyChord(Key.F, ModifierKeys.Alt), atajo);
    }

    [Fact]
    public void FromEvent_SoloUnModificador_EsIncompleto()
    {
        var atajo = KeyChord.FromEvent(Key.LeftCtrl, Key.None, Key.None, Ctrl);

        Assert.True(atajo.IsIncomplete);
        Assert.Equal("Ctrl", atajo.ToDisplayString());
        Assert.NotNull(atajo.ReservedReason);
    }

    [Theory]
    [InlineData(Key.Escape, ModifierKeys.None)]
    [InlineData(Key.Escape, Ctrl)]
    [InlineData(Key.F4, ModifierKeys.Alt)]
    [InlineData(Key.Tab, ModifierKeys.Alt)]
    [InlineData(Key.D, ModifierKeys.Windows)]
    [InlineData(Key.F10, ModifierKeys.None)]
    [InlineData(Key.LeftShift, ModifierKeys.Shift)]
    public void ReservedReason_TeclasDelSistemaOCancelar_NoSePuedenAsignar(Key tecla, ModifierKeys modificadores)
    {
        Assert.NotNull(new KeyChord(tecla, modificadores).ReservedReason);
    }

    [Theory]
    [InlineData(Key.D, Ctrl)]
    [InlineData(Key.Space, ModifierKeys.None)]
    [InlineData(Key.F4, Ctrl)]
    [InlineData(Key.G, ModifierKeys.None)]
    public void ReservedReason_CombinacionesNormales_SePuedenAsignar(Key tecla, ModifierKeys modificadores)
    {
        Assert.Null(new KeyChord(tecla, modificadores).ReservedReason);
    }

    [Theory]
    [InlineData(Key.S, Ctrl, true)]
    [InlineData(Key.S, ModifierKeys.Alt, true)]
    [InlineData(Key.F5, ModifierKeys.None, true)]
    [InlineData(Key.G, ModifierKeys.None, false)]
    [InlineData(Key.G, ModifierKeys.Shift, false)]
    [InlineData(Key.Space, ModifierKeys.None, false)]
    [InlineData(Key.Delete, ModifierKeys.None, false)]
    public void WorksWhileTyping_SoloConCtrlAltOTeclasDeFuncion(Key tecla, ModifierKeys modificadores, bool esperado)
    {
        Assert.Equal(esperado, new KeyChord(tecla, modificadores).WorksWhileTyping);
    }
}
