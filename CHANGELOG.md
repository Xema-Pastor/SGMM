# Registro de cambios

Todos los cambios relevantes de este proyecto se documentan en este archivo.

El formato se basa en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/)
y el proyecto sigue el [Versionado Semántico](https://semver.org/lang/es/).

## [Sin publicar]

### Añadido

- Documento `docs/estado.md` con el estado del proyecto: qué está hecho, qué decisiones se han tomado y qué queda pendiente.

### Cambiado

- GitHub se usa solo como copia de seguridad pasiva. `docs/github.md` describe el flujo de push, la comprobación y la restauración.

### Eliminado

- Integración continua en GitHub Actions (`.github/workflows/ci.yml`). Ahora se compila y se prueba en local antes de cada push.

## [0.0.1] - 2026-12-22

### Añadido

- Estructura inicial de la solución `SGMM.sln` con los proyectos `SGMM.Core`, `SGMM.Layout`, `SGMM.Persistence` y `SGMM.App` (WPF).
- Proyectos de pruebas con xUnit v3 para Core, Layout y Persistence.
- Implementación propia de `ObservableObject` y `RelayCommand` para MVVM.
- Ventana principal vacía.
- Configuración común (`Directory.Build.props`), gestión central de paquetes, `.editorconfig` y `.gitignore`.
- Integración continua en GitHub Actions (Windows).
- Documentación: README, ADR 0001 de elección tecnológica, guía para GitHub y avisos de terceros.

[Sin publicar]: https://github.com/Xema-Pastor/SGMM/compare/v0.0.1...HEAD
[0.0.1]: https://github.com/Xema-Pastor/SGMM/releases/tag/v0.0.1
