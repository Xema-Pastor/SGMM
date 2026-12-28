# ADR 0007: Validación de acceso TYPSA (punto de extensión, sin activar)

- **Estado:** Aceptada (el punto de extensión). La forma de validar queda **pendiente de decidir**.
- **Fecha:** 2026-12-28
- **Decisores:** responsable del proyecto y equipo de desarrollo de SGMM (TYPSA)

> El plan de la fase 15 proponía guardar esta decisión como `0004-validacion-acceso.md`, pero el número 0004 ya lo usa el ADR de imágenes e iconos. Se guarda con el siguiente número libre.

## Contexto

SGMM es de uso interno de TYPSA. Más adelante puede hacer falta comprobar al arrancar que quien lo abre puede usarlo: que es personal de TYPSA, que su equipo está autorizado o que tiene una licencia en vigor. Todavía no se sabe cuál de estas comprobaciones se querrá, y ninguna está decidida.

La fase 15 pide preparar el punto donde irá esa comprobación, sin activarlo y sin añadir paquetes.

## Decisión: el punto de extensión

### Interfaz y validador nulo

En `src/SGMM.App/Services/Access/`:

- `IAccessValidator.ValidateAsync(AccessRequest, CancellationToken)` devuelve un `AccessResult` (si se permite y, si no, el motivo para el usuario). Es asíncrona porque cualquier validación real consultará algo externo: un proveedor de identidad, un servicio web o un archivo de licencia.
- `AccessRequest` lleva el usuario de Windows (`DOMINIO\usuario`), el nombre del equipo y la versión de SGMM.
- `NoOpAccessValidator` siempre permite el acceso: es el comportamiento actual.

Vive en la capa App, no en Core: es una cuestión del arranque de la aplicación, no del modelo de mapas, y las implementaciones reales necesitarán red, Windows o un proveedor de identidad.

### Punto de llamada, desactivado por configuración

`App.OnStartup` consulta `AccessValidation.IsEnabled` antes de crear la ventana principal:

- **Desactivada** (hoy): arranca como siempre, sin llamar a ningún validador.
- **Activada**: llama al validador de `App.CreateAccessValidator()` (hoy `NoOpAccessValidator`). Si se deniega el acceso, muestra el motivo y cierra la aplicación con el código 1. Si se permite, arranca.

El interruptor es `SGMM.AccessValidation.Enabled`, de `SGMM.runtimeconfig.json`. Lo escribe `<RuntimeHostConfigurationOption>` en `SGMM.App.csproj` con el valor de la propiedad `SGMMAccessValidation`, hoy `false`. Se lee con `AppContext.TryGetSwitch`, de la biblioteca base de .NET.

- Es configuración del **despliegue**, no una preferencia del usuario: quien instala SGMM decide si se valida. Por eso no está en Herramientas > Opciones ni en `preferencias.json`, que el usuario puede cambiar.
- **Actualización (fase 16, 2026-12-28):** SGMM se distribuye como un único ejecutable (`build/publish.ps1`, véase [docs/publicacion.md](../publicacion.md)), y en ese caso `SGMM.runtimeconfig.json` va dentro de `SGMM.exe`: no se puede editar después. La validación se activa al publicar, con `build/publish.ps1 -ValidacionDeAcceso` (que pasa `-p:SGMMAccessValidation=true`). Así tampoco la puede desactivar el usuario. En una compilación normal (`dotnet build`) el archivo sigue junto al ejecutable y se puede cambiar a mano para probar.

### Si el validador falla, se deniega

Con la validación activada, una excepción, una cancelación o una respuesta nula del validador deniegan el acceso con un mensaje (`AccessValidation.CheckAsync`). Si se ha decidido validar, la aplicación no se abre sin una respuesta afirmativa. Si se quiere un modo sin conexión (por ejemplo, unos días de gracia), lo decidirá la implementación elegida, no el punto de llamada.

### Pruebas

`AccessValidationTests` comprueba lo siguiente:

- Desactivada, se permite el acceso sin llamar al validador.
- Activada con `NoOpAccessValidator`, se permite.
- Una denegación llega con su motivo.
- Los fallos (excepción, cancelación y respuesta nula) deniegan.
- Sin configuración, la validación está desactivada.

## Opciones para la validación real (pendiente de decidir)

| | A. Microsoft Entra ID (MSAL) | B. Servicio interno de TYPSA | C. Licencia vinculada al equipo |
|---|---|---|---|
| **Qué comprueba** | Que el usuario tiene una cuenta de TYPSA en Entra ID (antes Azure AD) y, si se quiere, que pertenece a un grupo o tiene asignada la aplicación. | Lo que decida el servicio: usuario, equipo, versión mínima, bajas… | Que el equipo tiene un archivo de licencia firmado por TYPSA y en vigor. |
| **Cómo** | Registro de aplicación en Entra ID. Inicio de sesión con MSAL, silencioso si Windows ya tiene la sesión (WAM), y comprobación de los *claims* del token. | Llamada HTTPS (`HttpClient`) a un servicio de TYPSA con la identidad de Windows (Kerberos o NTLM, `UseDefaultCredentials`) o con un token de Entra ID. | Archivo firmado con la clave privada de TYPSA. La aplicación comprueba la firma con la clave pública (`System.Security.Cryptography`), la fecha y el identificador del equipo. |
| **Paquetes** | **Sí**: `Microsoft.Identity.Client` (MIT) y, para WAM, `Microsoft.Identity.Client.Broker` (MIT). Habría que pedirlo según CLAUDE.md §8. | No: `HttpClient` y la autenticación de Windows son de la biblioteca base. | No: la criptografía es de la biblioteca base. |
| **Sin conexión** | Necesita conexión para el primer token. Después, MSAL guarda tokens en caché durante un tiempo. | Necesita conexión en cada arranque, salvo que se guarde una respuesta firmada con caducidad. | Funciona sin conexión hasta que caduca la licencia. |
| **Mantenimiento** | Lo gestiona Sistemas en Entra ID (altas, bajas y grupos). Sin infraestructura propia. | Hay que desarrollar, alojar y mantener el servicio. | Hay que emitir y renovar licencias y custodiar la clave privada. Un cambio de equipo exige una licencia nueva. |
| **Puntos débiles** | Depende de la configuración del inquilino y del registro de la aplicación. Fuera de la red corporativa puede pedir iniciar sesión. | Un punto de fallo más. Si el servicio cae, nadie puede abrir SGMM. | El identificador del equipo cambia al cambiar piezas o reinstalar. Se puede copiar el archivo a otro equipo si el identificador es débil. |
| **Encaja si…** | …basta con saber que el usuario es de TYPSA, que es lo más probable para una herramienta interna. | …se quieren reglas propias (versiones mínimas, avisos, estadísticas de uso). | …hay equipos sin conexión habitual (obra, campo) o se quiere limitar el número de instalaciones. |

En todos los casos, la validación real es una clase nueva que implementa `IAccessValidator` y se devuelve en `App.CreateAccessValidator()`, más el interruptor a `true` en el despliegue. No hay que tocar el resto de la aplicación.

**Recomendación provisional**: la opción A (Entra ID con MSAL), si basta con saber que el usuario es de TYPSA, porque reutiliza la gestión de cuentas que ya existe. Necesita aprobar dos paquetes MIT. Si no se quiere añadir paquetes, la opción B con la identidad de Windows es la alternativa sin dependencias.

## Consecuencias

- Hoy no cambia nada para el usuario: la validación está desactivada y el validador permite siempre el acceso.
- Activar la validación es una decisión de despliegue y no exige compilar. Elegir una opción real sí exige escribir el validador y, en la opción A, aprobar los paquetes.
- El arranque tiene dos caminos: directo (desactivada) y asíncrono (activada, con la ventana principal creada después de la respuesta). El segundo solo lo cubren las pruebas de `AccessValidation`. Antes de activarlo en producción hay que probarlo a mano con un validador real.
