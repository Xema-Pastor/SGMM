using SGMM.App.Services;
using SGMM.App.ViewModels;

namespace SGMM.App.Tests.ViewModels;

/// <summary>Herramientas &gt; Opciones: recuperación automática.</summary>
public sealed class OpcionesRecuperacionTests
{
    [Fact]
    public void Constructor_PreferenciasPorDefecto_RecuperacionCadaCincoMinutos()
    {
        var opciones = new OptionsViewModel(new AppPreferences());

        Assert.True(opciones.AutoSaveEnabled);
        Assert.Equal(AppPreferences.DefaultAutoSaveMinutes, opciones.AutoSaveMinutes);
    }

    [Fact]
    public void ToPreferences_RecuperacionDesactivada_GuardaCero()
    {
        var opciones = new OptionsViewModel(new AppPreferences()) { AutoSaveEnabled = false };

        Assert.Equal(0, opciones.ToPreferences().AutoSaveMinutes);
    }

    [Fact]
    public void Constructor_RecuperacionDesactivada_ProponeCincoMinutosAlActivarla()
    {
        var opciones = new OptionsViewModel(new AppPreferences { AutoSaveMinutes = 0 });

        Assert.False(opciones.AutoSaveEnabled);
        opciones.AutoSaveEnabled = true;
        Assert.Equal(5, opciones.ToPreferences().AutoSaveMinutes);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void IsValid_MinutosDeRecuperacion_SoloDeUnoACientoVeinte(int minutos, bool valido)
    {
        var opciones = new OptionsViewModel(new AppPreferences()) { AutoSaveMinutes = minutos };

        Assert.Equal(valido, opciones.IsValid);
    }

    [Fact]
    public void IsValid_RecuperacionDesactivada_NoCompruebaLosMinutos()
    {
        var opciones = new OptionsViewModel(new AppPreferences()) { AutoSaveMinutes = 0, AutoSaveEnabled = false };

        Assert.True(opciones.IsValid);
    }

    [Fact]
    public void Normalized_MinutosFueraDeRango_LosAcota()
    {
        Assert.Equal(AppPreferences.MaxAutoSaveMinutes, new AppPreferences { AutoSaveMinutes = 999 }.Normalized().AutoSaveMinutes);
        Assert.Equal(0, new AppPreferences { AutoSaveMinutes = -3 }.Normalized().AutoSaveMinutes);
    }

    [Fact]
    public void ResetCommand_RecuperacionDesactivada_LaVuelveAActivar()
    {
        var opciones = new OptionsViewModel(new AppPreferences { AutoSaveMinutes = 0 });

        opciones.ResetCommand.Execute(null);

        Assert.True(opciones.AutoSaveEnabled);
        Assert.Equal(AppPreferences.DefaultAutoSaveMinutes, opciones.AutoSaveMinutes);
    }
}
