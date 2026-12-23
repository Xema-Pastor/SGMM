using System.Windows.Input;
using SGMM.App.Shortcuts;

namespace SGMM.App.Tests.Shortcuts;

public class ShortcutRouterTests
{
    private readonly KeyMap _mapa = new(CommandRegistry.CreateDefault());

    private string? Resolver(Key tecla, ModifierKeys modificadores, KeyboardContext contexto) =>
        ShortcutRouter.Resolve(_mapa, new KeyChord(tecla, modificadores), contexto)?.Id;

    [Fact]
    public void Resolve_AtajoDelLienzo_SoloConElFocoEnElLienzo()
    {
        Assert.Equal(CommandIds.AddChild, Resolver(Key.Tab, ModifierKeys.None, KeyboardContext.Map));
        Assert.Null(Resolver(Key.Tab, ModifierKeys.None, KeyboardContext.Typing));
        Assert.Null(Resolver(Key.Tab, ModifierKeys.None, KeyboardContext.Other));
        Assert.Null(Resolver(Key.D, ModifierKeys.Control, KeyboardContext.Typing));
    }

    [Fact]
    public void Resolve_AtajoGlobal_EnCualquierSitio()
    {
        Assert.Equal(CommandIds.Save, Resolver(Key.S, ModifierKeys.Control, KeyboardContext.Map));
        Assert.Equal(CommandIds.Save, Resolver(Key.S, ModifierKeys.Control, KeyboardContext.Typing));
        Assert.Equal(CommandIds.Save, Resolver(Key.S, ModifierKeys.Control, KeyboardContext.Other));
    }

    [Fact]
    public void Resolve_AtajoGlobalSinModificadores_NoActuaMientrasSeEscribe()
    {
        _mapa.Assign(CommandIds.ZoomIn, new KeyChord(Key.Z), replace: true);

        Assert.Equal(CommandIds.ZoomIn, Resolver(Key.Z, ModifierKeys.None, KeyboardContext.Map));
        Assert.Null(Resolver(Key.Z, ModifierKeys.None, KeyboardContext.Typing));
    }

    [Fact]
    public void Resolve_CombinacionSinComando_DevuelveNull()
    {
        Assert.Null(Resolver(Key.Q, ModifierKeys.Control, KeyboardContext.Map));
        Assert.Null(Resolver(Key.LeftCtrl, ModifierKeys.Control, KeyboardContext.Map));
    }

    [Fact]
    public void Resolve_TecladoNumerico_FuncionaComoElPrincipal()
    {
        Assert.Equal(CommandIds.ZoomIn, Resolver(Key.Add, ModifierKeys.Control, KeyboardContext.Typing));
        Assert.Equal(CommandIds.FitToWindow, Resolver(Key.NumPad0, ModifierKeys.Control, KeyboardContext.Map));
    }

    [Fact]
    public void Resolve_SigueLosCambiosDelMapa()
    {
        _mapa.Assign(CommandIds.Delete, new KeyChord(Key.Back), replace: true);

        Assert.Equal(CommandIds.Delete, Resolver(Key.Back, ModifierKeys.None, KeyboardContext.Map));
        Assert.Null(Resolver(Key.Delete, ModifierKeys.None, KeyboardContext.Map));
    }
}
