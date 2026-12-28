using SGMM.App.Services.Access;

namespace SGMM.App.Tests.Services;

public sealed class AccessValidationTests
{
    private static readonly AccessRequest Solicitud = new(@"TYPSA\usuario", "EQUIPO-01", "0.16.0");

    private sealed class ValidadorDePrueba(Func<Task<AccessResult>> respuesta) : IAccessValidator
    {
        public int Llamadas { get; private set; }

        public Task<AccessResult> ValidateAsync(AccessRequest request, CancellationToken cancellationToken)
        {
            Llamadas++;
            return respuesta();
        }
    }

    [Fact]
    public void IsEnabled_SinConfiguracion_EstaDesactivada()
    {
        Assert.False(AccessValidation.IsEnabled);
    }

    [Fact]
    public async Task CheckAsync_Desactivada_PermiteSinLlamarAlValidador()
    {
        var validador = new ValidadorDePrueba(() => Task.FromResult(AccessResult.Denied("no")));

        var resultado = await AccessValidation.CheckAsync(enabled: false, validador, Solicitud, TestContext.Current.CancellationToken);

        Assert.True(resultado.IsAllowed);
        Assert.Equal(0, validador.Llamadas);
    }

    [Fact]
    public async Task CheckAsync_ActivadaConElValidadorNulo_Permite()
    {
        var resultado = await AccessValidation.CheckAsync(enabled: true, new NoOpAccessValidator(), Solicitud, TestContext.Current.CancellationToken);

        Assert.True(resultado.IsAllowed);
        Assert.Null(resultado.Message);
    }

    [Fact]
    public async Task CheckAsync_ActivadaYDenegada_DevuelveElMotivo()
    {
        var validador = new ValidadorDePrueba(() => Task.FromResult(AccessResult.Denied("Licencia caducada.")));

        var resultado = await AccessValidation.CheckAsync(enabled: true, validador, Solicitud, TestContext.Current.CancellationToken);

        Assert.False(resultado.IsAllowed);
        Assert.Equal("Licencia caducada.", resultado.Message);
        Assert.Equal(1, validador.Llamadas);
    }

    public static TheoryData<string> Fallos() => ["excepción", "cancelación", "nula"];

    [Theory]
    [MemberData(nameof(Fallos))]
    public async Task CheckAsync_ActivadaYElValidadorFalla_Deniega(string fallo)
    {
        var validador = new ValidadorDePrueba(() => fallo switch
        {
            "excepción" => Task.FromException<AccessResult>(new InvalidOperationException("sin red")),
            "cancelación" => Task.FromCanceled<AccessResult>(new CancellationToken(canceled: true)),
            _ => Task.FromResult<AccessResult>(null!),
        });

        var resultado = await AccessValidation.CheckAsync(enabled: true, validador, Solicitud, TestContext.Current.CancellationToken);

        Assert.False(resultado.IsAllowed);
        Assert.False(string.IsNullOrWhiteSpace(resultado.Message));
    }

    [Fact]
    public void ForCurrentUser_TomaElUsuarioYElEquipoDeWindows()
    {
        var solicitud = AccessRequest.ForCurrentUser("1.2.3");

        Assert.EndsWith(Environment.UserName, solicitud.UserName, StringComparison.Ordinal);
        Assert.Equal(Environment.MachineName, solicitud.MachineName);
        Assert.Equal("1.2.3", solicitud.ApplicationVersion);
    }
}
