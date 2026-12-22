# Avisos de terceros

SGMM usa el mínimo posible de dependencias externas. Solo se admiten licencias permisivas (MIT, Apache 2.0, BSD o ISC), y cada dependencia debe estar aprobada y registrada aquí **antes** de añadirse al proyecto. Las versiones están fijadas en [Directory.Packages.props](Directory.Packages.props).

## Resumen

| Paquete | Versión | Licencia | Ámbito | ¿Se distribuye? |
|---|---|---|---|---|
| xunit.v3 | 4.0.4 | Apache 2.0 | Solo pruebas | No |

---

## xunit.v3

- **Proyecto:** xUnit.net, https://xunit.net/
- **Repositorio:** https://github.com/xunit/xunit
- **Licencia:** Apache License 2.0, https://github.com/xunit/xunit/blob/main/LICENSE
- **Copyright:** .NET Foundation and Contributors
- **Usado en:** `tests/SGMM.Core.Tests`, `tests/SGMM.Layout.Tests`, `tests/SGMM.Persistence.Tests`
- **Justificación:** las pruebas de Core, Layout y Persistence son obligatorias y hace falta un marco de pruebas. xUnit es el estándar de facto en .NET y en la versión 3 se ejecuta sobre Microsoft Testing Platform con un único paquete, sin necesidad de `Microsoft.NET.Test.Sdk` ni de un adaptador VSTest aparte. Es una dependencia **solo de pruebas**: no forma parte de la aplicación que se distribuye.
- **Dependencias transitivas** (también solo de pruebas y sin distribuir):

  | Paquete | Licencia |
  |---|---|
  | xunit.v3.assert, xunit.v3.common, xunit.v3.core.mtp-v2, xunit.v3.extensibility.core, xunit.v3.mtp-v2, xunit.v3.runner.common, xunit.v3.runner.inproc.console, xunit.analyzers | Apache 2.0 |
  | Microsoft.Testing.Platform, Microsoft.Testing.Platform.MSBuild, Microsoft.Testing.Extensions.Telemetry, Microsoft.Testing.Extensions.TrxReport.Abstractions | MIT |
  | Microsoft.ApplicationInsights | MIT |
  | Microsoft.Bcl.AsyncInterfaces, Microsoft.Win32.Registry, System.Security.AccessControl | MIT |

- **Telemetría:** Microsoft Testing Platform envía telemetría de uso anónima a Microsoft (de ahí Microsoft.ApplicationInsights). Para desactivarla, defina la variable de entorno `TESTINGPLATFORM_TELEMETRY_OPTOUT=1`. En la CI ya está desactivada.
