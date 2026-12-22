# Estado del proyecto

> Última actualización: 2026-12-22 · Versión: **0.2.0**

## Fase 1: base del proyecto, reglas y control de versiones ✅

### Hecho
- Solución `SGMM.sln` con cuatro capas: `SGMM.Core`, `SGMM.Layout` y `SGMM.Persistence` (`net10.0`) y `SGMM.App` (WPF, `net10.0-windows`).
- Tres proyectos de pruebas con xUnit v3. Las pruebas de humo comprueban las dependencias entre capas (Core sin WPF; Layout y Persistence dependen solo de Core).
- MVVM propio en `SGMM.App/Mvvm`: `ObservableObject`, `RelayCommand` y `RelayCommand<T>`. Ventana principal vacía enlazada a `MainViewModel`.
- Configuración común: `Directory.Build.props` (Nullable, avisos como errores, versión única), `Directory.Packages.props`, `global.json`, `.editorconfig`, `.gitignore` y `.gitattributes`.
- VS Code: tareas `build`, `build-release`, `run`, `test` y `clean`, y depuración con F5.
- Documentación: README, CHANGELOG, LICENSE, THIRD-PARTY-NOTICES, CLAUDE.md, [ADR 0001](adr/0001-eleccion-tecnologica.md) y [guía de GitHub](github.md).
- Repositorio git en `main` con la etiqueta `v0.0.1`.
- Repositorio remoto privado como copia de seguridad: https://github.com/Xema-Pastor/SGMM (`origin`, cuenta personal), con `main` y `v0.0.1` subidos. GitHub configurado como almacén pasivo: Actions desactivado, Issues, Wiki, Projects y Discussions desactivados, y la regla `proteger-main` contra *force push* y borrado, activa y aplicada. *Secret scanning* no está disponible en el plan gratuito.

### Verificado a mano (2026-12-22)
- La aplicación arranca y muestra la ventana principal.
- Las tareas de VS Code compilan y lanzan las 6 pruebas, que pasan.
- `interaccion_con_claude.md` se ve correctamente en GitHub (codificación UTF-8).

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| WPF sobre .NET 10 | Véase el [ADR 0001](adr/0001-eleccion-tecnologica.md). |
| xUnit v3 sobre Microsoft Testing Platform | Un único paquete (`xunit.v3`, Apache 2.0) en lugar de tres. Las pruebas se lanzan con `dotnet test --solution SGMM.sln`. |
| Gestión central de paquetes (`Directory.Packages.props`) | Versiones en un único sitio, fáciles de auditar junto a THIRD-PARTY-NOTICES. |
| Formato `.sln` clásico (no `.slnx`) | Lo pidió el responsable del proyecto. Es compatible con todas las herramientas. |
| GitHub solo como copia de seguridad, sin GitHub Actions | Lo decidió el responsable del proyecto. La verificación (`dotnet build` + `dotnet test`) se hace en local antes de cada push. Véase [docs/github.md](github.md). |
| `interaccion_con_claude.md` versionado; `.claude/` ignorado | El registro de instrucciones forma parte de la historia del proyecto. La configuración de Claude Code depende de cada equipo. |
| Clases marcador provisionales en Core, Layout y Persistence | Solo para que los proyectos compilen. Se sustituirán por el modelo real. |

### Pendiente
- Ninguno en esta fase.

## Fase 2: modelo de dominio ✅

### Hecho (0.1.0)
- Modelo en `SGMM.Core` (véase el [ADR 0002](adr/0002-modelo-dominio.md)): mapa, nodos en árbol, conectores, grupos, estilos y tipos geométricos propios.
- Reglas de negocio con pruebas: mapa nuevo con un único nodo central, nodo central que no se puede borrar, borrado en cascada (descendientes, conectores y grupos vacíos) y cambio de padre sin ciclos.
- Consultas: hijos, descendientes, ruta hasta el nodo central, profundidad, `IsDescendantOf` y `CanReparent`.
- Se ha eliminado la clase marcador `CoreAssembly`. Core genera documentación XML y la exige en toda su API pública.

### Revisión del alcance (0.2.0)
Tras revisar el ADR 0002, el responsable del proyecto decidió que la aplicación sea sencilla:
- Se eliminan los iconos e imágenes sueltos, las imágenes en nodos, las bibliotecas de formas y la biblioteca de estilos compartida.
- Cada mapa tiene su paleta de estilos (`MindMap.Palette`) y sus ajustes (`MindMap.Settings`).
- Nodos y conectores (también las ramas) admiten cambios locales de estilo. `GetEffectiveStyle` da el estilo resultante.
- Formas: rectángulo, rectángulo redondeado, elipse o círculo, hexágono y ninguna.
- Al borrar un nodo se borran los enlaces que apuntaban a él. Los grupos solo contienen nodos.

Estado del modelo: `Model` (`MindMap`, `Node`, `Connector`, `Group`, `MapMetadata`, `NodeKind`, `NodeSize`, `LinkRef`, `IconRef`, `NodeRemoval` y `RemovedLink`) y `Styles` (`StylePalette`, `NodeType` y `NodeStyleOverride`, `ConnectorType` y `ConnectorStyleOverride`, `GroupType`, `GeneralSettings`, `ShapeKind`, `ColorRgba` y `BuiltInStyleIds`).

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| Las modificaciones del modelo son `internal` | El compilador impide modificar el modelo sin comandos (CLAUDE.md, §3). Lo confirmó el responsable. |
| Rama (conector jerárquico) como objeto, mantenida por `MindMap` | Las ramas tienen estilo propio, cambios locales, etiqueta y puntos de control. |
| Paleta de estilos por mapa, sin bibliotecas compartidas | Decisión del responsable: cada mapa es autocontenido. |
| Estilo de paleta más cambios locales opcionales | Decisión del responsable: se puede retocar un elemento sin crear estilos nuevos. |
| Plantillas guardadas con su mapa, sin compartir | Decisión del responsable. Aún no están implementadas (véase el ADR 0002). |
| Claves de texto para estilos e iconos | Son legibles en el archivo y estables entre versiones. |
| Versión menor (0.1.0) al cerrar la fase | El modelo de dominio es una funcionalidad completa y probada, aunque todavía no se ve en la interfaz. |
| Versión 0.2.0 tras la revisión del alcance | Elimina API de la 0.1.0 (cambio incompatible); en 0.x se publica como versión menor. |

### Verificación
- 0.1.0: `dotnet build` sin avisos y `dotnet test` con 74 pruebas correctas. Verificado a mano el 2026-12-22: la aplicación arranca y `src/SGMM.App/bin/Debug/net10.0-windows/SGMM.exe` tiene la versión 0.1.0.0.
- 0.2.0: `dotnet build` sin avisos y `dotnet test` con 94 pruebas correctas. Verificado a mano el 2026-12-22: la aplicación arranca (ventana vacía, sin nodo central ni menús, como corresponde mientras la interfaz no usa el modelo) y `SGMM.exe` tiene la versión 0.2.0.0.

### Pendiente (pasa a la fase 3)
- Comandos de dominio y pila de deshacer y rehacer.
- Borrar estilos de la paleta (sin borrar los integrados ni los que están en uso).
- Vía pública para reconstruir un mapa desde Persistence.
## Próximas fases (orientativo)
- Fase 3: comandos de dominio (crear, borrar, mover, cambiar de padre, editar texto y estilo, compuesto) y pila de deshacer y rehacer.
- Formato de archivo propio en Persistence.
- Lienzo de edición en App.
- Algoritmos de disposición en Layout.
