# Avisos de terceros

SGMM usa el mínimo posible de dependencias externas. Solo se admiten licencias permisivas (MIT, Apache 2.0, BSD o ISC), y cada dependencia debe estar aprobada y registrada aquí **antes** de añadirse al proyecto. Las versiones están fijadas en [Directory.Packages.props](Directory.Packages.props).

## Resumen

| Paquete | Versión | Licencia | Ámbito | ¿Se distribuye? |
|---|---|---|---|---|
| PDFsharp-WPF | 6.2.4 | MIT | Aplicación (`SGMM.App`): exportación a PDF | Sí |
| xunit.v3 | 4.0.4 | Apache 2.0 | Solo pruebas | No |

Recursos de terceros incluidos en la aplicación (no son paquetes NuGet ni código):

| Recurso | Versión | Licencia | Ámbito | ¿Se distribuye? |
|---|---|---|---|---|
| Tabler Icons (iconos de contorno) | 3.62.0 | MIT | Aplicación (`SGMM.App`) | Sí: 250 iconos incluidos; el resto, descarga opcional |

Entorno de ejecución:

| Componente | Versión | Licencia | Ámbito | ¿Se distribuye? |
|---|---|---|---|---|
| .NET y WPF (runtime de Windows Desktop) | 10.0 | MIT | Aplicación | Sí: `build/publish.ps1` publica SGMM autocontenido, con el runtime dentro de `SGMM.exe` |

La ventana **Ayuda > Acerca de** muestra la licencia de SGMM y los avisos y licencias completas de los componentes que se distribuyen. Los textos van incrustados en el ejecutable (`src/SGMM.App/Services/LegalNotices.cs`), así que acompañan a cualquier copia de `SGMM.exe`.

---

## PDFsharp-WPF

- **Proyecto:** PDFsharp, https://docs.pdfsharp.net/
- **Repositorio:** https://github.com/empira/PDFsharp (etiqueta `v6.2.4`)
- **Paquete:** `PDFsharp-WPF` 6.2.4 de NuGet (licencia `MIT` en su `.nuspec`), la compilación de PDFsharp para WPF.
- **Licencia:** MIT (texto completo más abajo; también en `src/SGMM.App/Export/PdfSharp/LICENSE`, que se copia junto al ejecutable como `licencias/pdfsharp-LICENSE.txt`)
- **Copyright:** (c) 2001-2026 empira Software GmbH, Troisdorf (Cologne Area), Germany
- **Usado en:** `src/SGMM.App/Export/PdfExporter.cs`, solo para Archivo > Exportar > PDF.
- **Justificación:** la fase 14 pide un PDF vectorial con vínculos que se puedan pulsar. La biblioteca base de .NET no escribe PDF (WPF solo imprime a XPS o a una impresora, y «Microsoft Print to PDF» rasteriza y pierde los vínculos). Escribir un generador de PDF propio con fuentes incrustadas no compensa. La compilación para WPF dibuja directamente las geometrías (`PathGeometry`), fuentes (`Typeface`) e imágenes (`BitmapSource`) de WPF, que son las que usa el lienzo, sin un resolvedor de fuentes aparte. Decisión registrada en el [ADR 0006](docs/adr/0006-exportacion-pdf.md).
- **⚠️ Versión fijada por la licencia:** **6.2.4 es la última versión con licencia MIT.** Desde la 6.5.0 (diciembre de 2026) PDFsharp se publica con licencia dual AGPL-3.0 o comercial, que el proyecto no admite. No se debe actualizar sin revisar antes la licencia de la versión nueva.
- **Dependencias transitivas** (se distribuyen con la aplicación):

  | Paquete | Versión | Licencia |
  |---|---|---|
  | Microsoft.Extensions.Logging.Abstractions | 8.0.3 | MIT |
  | Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 | MIT |

  `System.Security.Cryptography.Pkcs`, que también figura entre sus dependencias, ya forma parte de .NET 10 y no se descarga. El paquete incluye además otros ensamblados de PDFsharp (`PdfSharp.Charting`, `PdfSharp.BarCodes`, `PdfSharp.Quality`, `PdfSharp.Snippets`…), con la misma licencia, que SGMM no usa.

```text
Copyright (c) 2001-2026 empira Software GmbH, Troisdorf (Cologne Area), Germany

http://docs.pdfsharp.net

MIT License

Permission is hereby granted, free of charge, to any person obtaining a
copy of this software and associated documentation files (the "Software"),
to deal in the Software without restriction, including without limitation
the rights to use, copy, modify, merge, publish, distribute, sublicense,
and/or sell copies of the Software, and to permit persons to whom the
Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included
in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL
THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
DEALINGS IN THE SOFTWARE.
```

---

## Tabler Icons

- **Proyecto:** Tabler Icons, https://tabler.io/icons
- **Repositorio:** https://github.com/tabler/tabler-icons
- **Paquete de origen:** `@tabler/icons` 3.62.0 de npm (licencia `MIT` en su `package.json`), servido por jsDelivr en `https://cdn.jsdelivr.net/npm/@tabler/icons@3.62.0/`
- **Licencia:** MIT (texto completo más abajo; también en `src/SGMM.App/Icons/Tabler/LICENSE`, que se copia junto al ejecutable como `licencias/tabler-icons-LICENSE.txt`)
- **Copyright:** (c) 2020-2026 Paweł Kuna
- **Usado en:** `src/SGMM.App/Icons/Tabler/tabler-subset.json` (recurso incrustado en la aplicación) y descarga opcional desde el panel de iconos. Además, el trazado del icono «link» dibuja el indicador de vínculo de los nodos (`src/SGMM.App/Views/NodeAppearance.cs`).
- **Qué se incluye:** un subconjunto de 250 iconos de contorno elegidos para mapas mentales (lista en `tools/tabler/subconjunto.txt`), solo como datos de trazado SVG (el atributo `d` de cada `<path>`), con su categoría y etiquetas en inglés y palabras clave en español añadidas por SGMM. Se generan con `tools/tabler/GenerarSubconjunto.cs` a partir de los archivos del paquete, comprobados con su huella SHA-256. No se incluyen los iconos de marcas comerciales (categoría «Brand»).
- **Qué se descarga (opcional, a petición del usuario):** los archivos `tabler-nodes-outline.json` (trazados de todos los iconos de contorno), `icons.json` (categorías y etiquetas) y `LICENSE` de la versión 3.62.0, desde jsDelivr. Cada archivo se comprueba con su huella SHA-256 antes de usarlo y se guarda en `%APPDATA%\TYPSA\SGMM\icons\tabler\3.62.0\`.
- **Justificación:** la fase 12 pide una biblioteca de iconos. Tabler Icons tiene más de 5.000 iconos de trazo uniforme en una caja de 24 × 24, adecuados para dibujarse como geometría vectorial de WPF a cualquier tamaño y color, y una licencia MIT que permite incluirlos y redistribuirlos conservando el aviso de copyright. No hay alternativa en la biblioteca base de .NET. No añade ningún paquete NuGet ni código de terceros: SGMM lee los trazados con su propio intérprete.
- **Aviso sobre marcas:** la licencia MIT cubre los dibujos, pero los iconos de la categoría «Brand» representan logotipos de marcas comerciales de terceros, cuyo uso puede estar sujeto a las normas de cada marca. Por eso no están en el subconjunto incluido; sí llegan con la descarga completa.

```text
MIT License

Copyright (c) 2020-2026 Paweł Kuna

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

---

## .NET y WPF

- **Proyecto:** .NET, https://dotnet.microsoft.com/ (repositorios https://github.com/dotnet/runtime y https://github.com/dotnet/wpf)
- **Licencia:** MIT (texto en `src/SGMM.App/Legal/dotnet-LICENSE.txt`, que se muestra en Acerca de)
- **Copyright:** (c) .NET Foundation and Contributors
- **Usado en:** toda la aplicación. Con la publicación autocontenida (`build/publish.ps1`) el runtime de .NET y WPF va dentro de `SGMM.exe`, de modo que el equipo no necesita tener .NET instalado.
- **Justificación:** es la plataforma elegida en el [ADR 0001](docs/adr/0001-eleccion-tecnologica.md). Distribuir el runtime evita depender de lo que tenga instalado cada equipo.
- **Avisos del propio runtime:** el runtime incluye a su vez componentes de terceros, relacionados en su archivo THIRD-PARTY-NOTICES (https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT).

---

## xunit.v3

- **Proyecto:** xUnit.net, https://xunit.net/
- **Repositorio:** https://github.com/xunit/xunit
- **Licencia:** Apache License 2.0, https://github.com/xunit/xunit/blob/main/LICENSE
- **Copyright:** .NET Foundation and Contributors
- **Usado en:** `tests/SGMM.Core.Tests`, `tests/SGMM.Layout.Tests`, `tests/SGMM.Persistence.Tests`, `tests/SGMM.App.Tests`
- **Justificación:** las pruebas de Core, Layout y Persistence son obligatorias y hace falta un marco de pruebas. xUnit es el estándar de facto en .NET y en la versión 3 se ejecuta sobre Microsoft Testing Platform con un único paquete, sin necesidad de `Microsoft.NET.Test.Sdk` ni de un adaptador VSTest aparte. Es una dependencia **solo de pruebas**: no forma parte de la aplicación que se distribuye.
- **Dependencias transitivas** (también solo de pruebas y sin distribuir):

  | Paquete | Licencia |
  |---|---|
  | xunit.v3.assert, xunit.v3.common, xunit.v3.core.mtp-v2, xunit.v3.extensibility.core, xunit.v3.mtp-v2, xunit.v3.runner.common, xunit.v3.runner.inproc.console, xunit.analyzers | Apache 2.0 |
  | Microsoft.Testing.Platform, Microsoft.Testing.Platform.MSBuild, Microsoft.Testing.Extensions.Telemetry, Microsoft.Testing.Extensions.TrxReport.Abstractions | MIT |
  | Microsoft.ApplicationInsights | MIT |
  | Microsoft.Bcl.AsyncInterfaces, Microsoft.Win32.Registry, System.Security.AccessControl | MIT |

- **Telemetría:** Microsoft Testing Platform envía telemetría de uso anónima a Microsoft (de ahí Microsoft.ApplicationInsights). Para desactivarla, defina la variable de entorno `TESTINGPLATFORM_TELEMETRY_OPTOUT=1`.
