namespace SGMM.App.Services.Access;

/// <summary>Datos de quien abre la aplicación, para decidir si puede usarla.</summary>
/// <param name="UserName">Usuario de Windows (<c>DOMINIO\usuario</c> si está en un dominio).</param>
/// <param name="MachineName">Nombre del equipo.</param>
/// <param name="ApplicationVersion">Versión de SGMM.</param>
public sealed record AccessRequest(string UserName, string MachineName, string ApplicationVersion)
{
    /// <summary>Datos del usuario y del equipo actuales.</summary>
    /// <param name="applicationVersion">Versión de SGMM.</param>
    public static AccessRequest ForCurrentUser(string applicationVersion) => new(
        string.IsNullOrEmpty(Environment.UserDomainName) ? Environment.UserName : $"{Environment.UserDomainName}\\{Environment.UserName}",
        Environment.MachineName,
        applicationVersion);
}

/// <summary>Respuesta de la validación de acceso.</summary>
/// <param name="IsAllowed">Si se permite usar la aplicación.</param>
/// <param name="Message">Explicación para el usuario cuando no se permite; <see langword="null"/> si se permite.</param>
public sealed record AccessResult(bool IsAllowed, string? Message = null)
{
    /// <summary>Acceso permitido.</summary>
    public static AccessResult Allowed { get; } = new(true);

    /// <summary>Acceso denegado, con la explicación para el usuario.</summary>
    /// <param name="message">Explicación.</param>
    public static AccessResult Denied(string message) => new(false, message);
}

/// <summary>
/// Punto de extensión para comprobar al arrancar que quien abre SGMM puede usarlo (por ejemplo, que es
/// personal de TYPSA). Las opciones previstas están en <c>docs/adr/0007-validacion-acceso.md</c>.
/// </summary>
/// <remarks>
/// La aplicación solo lo llama si la validación está activada en la configuración del despliegue
/// (<see cref="AccessValidation.EnabledSwitch"/>). Hoy no lo está, y la única implementación es
/// <see cref="NoOpAccessValidator"/>.
/// </remarks>
public interface IAccessValidator
{
    /// <summary>Comprueba si se permite el acceso.</summary>
    /// <param name="request">Usuario, equipo y versión.</param>
    /// <param name="cancellationToken">Cancelación (por ejemplo, al cerrar la aplicación mientras se comprueba).</param>
    /// <returns>Si se permite y, si no, por qué.</returns>
    Task<AccessResult> ValidateAsync(AccessRequest request, CancellationToken cancellationToken);
}

/// <summary>Validador que siempre permite el acceso: el comportamiento actual de SGMM.</summary>
public sealed class NoOpAccessValidator : IAccessValidator
{
    /// <inheritdoc />
    public Task<AccessResult> ValidateAsync(AccessRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Task.FromResult(AccessResult.Allowed);
    }
}
