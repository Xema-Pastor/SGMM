namespace SGMM.App.Services.Access;

/// <summary>
/// Comprobación de acceso al arrancar: decide si se llama al validador y qué hacer con su respuesta.
/// </summary>
/// <remarks>
/// <para>
/// Se activa con el interruptor <see cref="EnabledSwitch"/> de <c>SGMM.runtimeconfig.json</c> (lo escribe la
/// propiedad <c>RuntimeHostConfigurationOption</c> de <c>SGMM.App.csproj</c>, hoy con el valor <c>false</c>). En
/// la publicación de un solo archivo ese archivo va dentro de <c>SGMM.exe</c>: se activa al publicar, con
/// <c>build/publish.ps1 -ValidacionDeAcceso</c>. Es configuración del despliegue, no una preferencia del usuario: quien
/// instala SGMM decide si se valida, y el usuario no puede desactivarlo desde la aplicación.
/// </para>
/// <para>
/// Con la validación activada, cualquier fallo del validador (excepción, cancelación o respuesta nula)
/// deniega el acceso: si se decide validar, no se abre la aplicación sin una respuesta afirmativa.
/// </para>
/// </remarks>
public static class AccessValidation
{
    /// <summary>Nombre del interruptor de configuración que activa la validación.</summary>
    public const string EnabledSwitch = "SGMM.AccessValidation.Enabled";

    /// <summary>Si la configuración del despliegue activa la validación. Por defecto, no.</summary>
    public static bool IsEnabled => AppContext.TryGetSwitch(EnabledSwitch, out var enabled) && enabled;

    /// <summary>Comprueba el acceso.</summary>
    /// <param name="enabled">Si la validación está activada; si no, se permite sin llamar al validador.</param>
    /// <param name="validator">Validador.</param>
    /// <param name="request">Usuario, equipo y versión.</param>
    /// <param name="cancellationToken">Cancelación.</param>
    /// <returns>La respuesta del validador, o una denegación si ha fallado.</returns>
    public static async Task<AccessResult> CheckAsync(bool enabled, IAccessValidator validator, AccessRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(validator);
        ArgumentNullException.ThrowIfNull(request);
        if (!enabled)
        {
            return AccessResult.Allowed;
        }

        try
        {
            var result = await validator.ValidateAsync(request, cancellationToken).ConfigureAwait(true);
            return result ?? AccessResult.Denied("No se ha podido comprobar si puede usar SGMM.");
        }
        catch (OperationCanceledException)
        {
            return AccessResult.Denied("Se ha cancelado la comprobación de acceso.");
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            return AccessResult.Denied($"No se ha podido comprobar si puede usar SGMM: {e.Message}");
        }
    }
}
