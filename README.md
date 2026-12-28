# SGMM: Sistema de Gestión de Mapas Mentales

Aplicación de escritorio para crear, editar y organizar mapas mentales y diagramas, para uso interno de TYPSA. Está en la línea de herramientas como XMind, MindManager, Coggle o Visio. No se comercializa.

> Estado: **1.0.0**, primera versión para uso en producción. El modelo de dominio está implementado en `SGMM.Core` ([ADR 0002](docs/adr/0002-modelo-dominio.md)), las disposiciones automáticas en `SGMM.Layout` y el formato de archivo `.tmm` en `SGMM.Persistence` ([docs/formato](docs/formato/README.md)). La aplicación permite crear, abrir, editar y guardar mapas con tipos de nodo, conector y grupo, bibliotecas de estilos, disposiciones automáticas, imágenes, iconos y vínculos, e imprimirlos o exportarlos a imagen, SVG y PDF. Guarda copias de recuperación de los cambios sin guardar. Hay una biblioteca experimental de formas de diagrama de flujo y están preparadas, sin activar, las plantillas de nodo y la validación de acceso. Hay ejemplos en [samples/](samples/README.md). Véase [docs/estado.md](docs/estado.md).

## Requisitos

| Requisito | Versión |
|---|---|
| Sistema operativo | Windows 10 (1809 o posterior) o Windows 11 |
| SDK de .NET | 10.0 (fijado en [global.json](global.json)) |
| Git | 2.40 o posterior |
| Editor (opcional) | VS Code con la extensión **C# Dev Kit** |

Compruebe que el SDK está instalado:

```powershell
dotnet --list-sdks
```

## Compilar, ejecutar y probar

Desde la raíz del repositorio:

```powershell
dotnet build SGMM.sln                          # compilar (Debug)
dotnet build SGMM.sln -c Release               # compilar (Release)
dotnet run --project src/SGMM.App              # ejecutar la aplicación
dotnet test --solution SGMM.sln                # lanzar todas las pruebas
```

En VS Code:

- **Ctrl+Mayús+B**: compilar (tarea `build`).
- **F5**: depurar la aplicación (configuración "SGMM (depurar)").
- Paleta de comandos, *Tasks: Run Test Task*: lanzar las pruebas.

Los avisos del compilador se tratan como errores, así que la compilación tiene que terminar con 0 avisos.

## Publicar

```powershell
.\build\publish.ps1                            # SGMM.exe autocontenido para win-x64 en artifacts\publicacion
```

SGMM se distribuye sin instalador: basta con copiar `SGMM.exe`. Véase [docs/publicacion.md](docs/publicacion.md).

## Estructura

```
SGMM.sln
├── src/
│   ├── SGMM.Core/           Modelo de dominio (sin dependencias, sin WPF)
│   ├── SGMM.Layout/         Algoritmos de disposición automática (→ Core)
│   ├── SGMM.Persistence/    Lectura y escritura del formato .tmm (→ Core)
│   └── SGMM.App/            Aplicación WPF, patrón MVVM (→ Core, Layout, Persistence)
├── tests/
│   ├── SGMM.App.Tests/      ViewModels, servicios y ventanas de la App
│   ├── SGMM.Core.Tests/
│   ├── SGMM.Layout.Tests/
│   └── SGMM.Persistence.Tests/
├── samples/                 Mapas de ejemplo (.tmm)
├── build/                   Script de publicación (publish.ps1)
├── tools/                   Herramientas de desarrollo (subconjunto de Tabler Icons, medición del rendimiento)
├── docs/
│   ├── adr/                 Registros de decisiones de arquitectura
│   ├── formato/             Especificación y esquema XSD del formato .tmm
│   ├── estado.md            Estado del proyecto y tareas pendientes
│   ├── manual.md            Manual de usuario
│   ├── publicacion.md       Publicación y distribución
│   └── github.md            Cómo crear y conectar el repositorio remoto
├── Directory.Build.props    Configuración común y versión
└── Directory.Packages.props Versiones centralizadas de paquetes NuGet
```

## Documentación

- [docs/manual.md](docs/manual.md): manual de usuario.
- [docs/publicacion.md](docs/publicacion.md): cómo publicar y distribuir SGMM.
- [docs/estado.md](docs/estado.md): estado actual, decisiones y tareas pendientes.
- [CHANGELOG.md](CHANGELOG.md): historial de cambios.
- [CLAUDE.md](CLAUDE.md): reglas permanentes del proyecto.
- [docs/adr/](docs/adr/): decisiones de arquitectura.
- [docs/formato/](docs/formato/README.md): formato de archivo `.tmm` y su esquema XSD.
- [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md): dependencias y recursos de terceros (como Tabler Icons) y sus licencias.

## Licencia

Software propietario de TYPSA, de uso interno exclusivo. Véase [LICENSE](LICENSE).
