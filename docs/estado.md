# Estado del proyecto

> Última actualización: 2026-12-28 · Versión: **1.0.0**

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

### Pendiente (pasa a la fase 5)
- Comandos de dominio y pila de deshacer y rehacer. La base y los primeros comandos se adelantaron a la fase 4.
- ~~Borrar estilos de la paleta (sin borrar los integrados ni los que están en uso)~~: cerrado el 2026-12-26. Resuelto para los tipos de nodo (fase 7) y de conector (fase 8); los tipos de grupo llegan con su editor en la fase 10.

## Fase 3: formato de archivo propio ✅

### Hecho (0.3.0)
- Formato `.tmm` 1.0 en `SGMM.Persistence`: un ZIP con `manifest.xml`, `map.xml`, `styles.xml` y `assets/`, en XML legible con el espacio de nombres `urn:typsa:sgmm:tmm` y el atributo `schemaVersion`. Especificación en [docs/formato/README.md](formato/README.md) y esquema en [tmm-1.0.xsd](formato/tmm-1.0.xsd).
- API: `TmmFile` (abrir y guardar en disco), `TmmReader` y `TmmWriter` (flujos), `TmmDocument` (mapa más adjuntos), `TmmLoadResult` con sus avisos y `TmmFormatException` con su tipo (`Corrupt`, `MissingPart` o `UnsupportedVersion`).
- Guardado seguro: escribe un temporal en la misma carpeta, lo comprueba y después sustituye el original.
- Lectura tolerante: lo que no reconoce lo ignora o lo corrige con un aviso, y conserva el resto.
- `IFormatMigrator` y una cadena de migradores, vacía por ahora porque solo existe la versión 1.0.
- En Core, `MapSnapshot`, `MindMap.ToSnapshot()` y `MindMap.Restore(snapshot, repairs)` reconstruyen un mapa comprobando las invariantes, en modo estricto o tolerante.
- Corregida la codificación de caracteres de `MindMap.cs`.
- Se ha eliminado la clase marcador `PersistenceAssembly`. Persistence exige documentación XML en su API pública.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| Nodos anidados en `map.xml` y en `MapSnapshot` | Con la jerarquía en el propio XML no puede haber ciclos ni nodos huérfanos, y el archivo se lee mejor. |
| `MindMap.Restore` no es un comando | Crea un mapa nuevo y no modifica ninguno existente, así que no hay nada que deshacer. Los *setters* siguen siendo `internal`. |
| El lector no valida contra el XSD | El XSD describe lo que escribe SGMM; el lector es más tolerante a propósito. Las pruebas sí validan contra el XSD lo que se escribe. |
| Versión menor del formato: se abre con un aviso; versión mayor posterior: no se abre | Las versiones menores solo añaden datos opcionales. Véase la sección *Versiones* del formato. |
| Adjuntos conservados byte a byte, sin referencia desde el modelo | Las imágenes en nodos se eliminaron del alcance. Si vuelven, bastará con guardar el nombre del adjunto, sin cambiar la versión del formato. |
| Sin dependencias nuevas | Solo `System.IO.Compression` y `System.Xml.Linq`, del propio .NET (las pruebas validan con `System.Xml.Schema`). |
| Versión 0.3.0 | Funcionalidad nueva y compatible: leer y guardar mapas. |

### Verificación
- 0.3.0: `dotnet build` sin avisos y `dotnet test` con 213 pruebas correctas (94 en la 0.2.0).

### Pendiente
- ~~La interfaz todavía no abre ni guarda archivos~~: resuelto en la fase 4.
- Pruebas de compatibilidad con archivos reales de versiones anteriores: harán falta cuando exista una versión 2.0 del formato. Los mapas de `samples/` ya se comprueban como archivos 1.0.

## Fase 4: ventana principal y lienzo de edición ✅

### Hecho (0.4.0)
- **Core** (`Commands/`): `IUndoableCommand`, `UndoRedoStack` (con punto de guardado para saber si hay cambios sin guardar), `CompositeCommand` (un paso de deshacer; si falla uno, deshace los anteriores), `AddChildNodeCommand`, `SetNodeTextCommand` y `MoveNodesCommand` (con `WithDescendants`). `MindMap.ReattachLeaf` (interno) permite rehacer una creación con el mismo nodo y los mismos Id.
- **Layout**: `NewNodePlacement.ForChild` coloca un nodo nuevo junto a su padre, hacia fuera del central y debajo de los subárboles de sus hermanos, sin mover nada. Se ha eliminado la clase marcador `LayoutAssembly`.
- **App**:
  - Ventana con menú, barra de herramientas, lienzo, panel de propiedades (vacío) y barra de estado (nodos, selección y zoom).
  - `Views/MapCanvas`: lienzo infinito con desplazamiento (botón central, Espacio + arrastrar, rueda), zoom con Ctrl + rueda centrado en el puntero (10 %–400 %) y Ajustar a la ventana; selección con clic, Ctrl + clic y rectángulo; arrastre de nodos con sus descendientes; edición de texto en el nodo (doble clic o F2; Enter, Esc, Mayús + Enter); Tab (hijo) y Enter (hermano).
  - `DocumentViewModel` (mapa, historial, selección y edición) y `MainViewModel` (archivos, zoom y estado). Servicios: `IDialogService`, `RecentFilesStore` (`%APPDATA%\TYPSA\SGMM\recientes.json`, 10 archivos; quita los que ya no existen al abrir el menú Archivo) e `INodeMeasurer`.
  - Archivo > Nuevo, Abrir, Guardar, Guardar como y Abrir reciente; aviso de cambios sin guardar al cerrar, abrir o crear; los avisos de la lectura tolerante se muestran al abrir; los adjuntos del archivo se conservan al guardar.
  - Deshacer y rehacer (Ctrl+Z, Ctrl+Y) con la descripción del paso en el menú Edición.
  - Abre el archivo `.tmm` que recibe al arrancar.
- `samples/ejemplo.tmm` (30 nodos) y `samples/rendimiento-500-nodos.tmm` (500 nodos), comprobados en `MuestrasTests`. `*.tmm` marcado como binario en `.gitattributes`.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| Se adelanta a la fase 4 la base de comandos de la fase 5 | CLAUDE.md §3 exige que todo cambio del modelo pase por comandos que se pueden deshacer, y crear, editar y mover nodos los necesitaba. Solo se han hecho los tres comandos imprescindibles. |
| Comandos que guardan referencias a los nodos y rehacen con los mismos objetos | Las referencias externas (selección, elementos visuales) siguen siendo válidas tras deshacer y rehacer. Exige respetar el orden de la pila; `AddChildNodeCommand.Undo` lo comprueba. |
| Un `DrawingVisual` por nodo y una sola transformación para zoom y desplazamiento | Desplazarse y hacer zoom no redibuja nada; al arrastrar solo cambia una traslación compartida y se redibujan los conectores (una sola geometría). Fluido con 500 nodos. |
| Estilo fijo (`NodeAppearance`) sin usar aún la paleta del mapa | Lo pide la fase; los tipos visuales llegan en la fase 7. |
| Tamaño de los nodos medido en la App e inyectado con `INodeMeasurer` | El tamaño depende del dibujo (WPF), pero los ViewModels y Layout no deben conocer WPF. |
| Un texto vacío al confirmar la edición no se aplica | Evita nodos invisibles; para borrar un nodo estará Supr (fase 5). |
| Los ajustes de zoom (`Ajustar a la ventana`) y el cierre se piden a la vista con eventos del ViewModel | Son acciones puramente visuales; el code-behind solo las conecta. |
| Los recientes que ya no existen se quitan de la lista | Lo pidió el responsable tras probar la fase. Contrapartida: un archivo en una unidad de red desconectada también se quita. |
| Versión 0.4.0 | Funcionalidad nueva y compatible: la aplicación ya edita mapas. |

### Verificación
- 0.4.0: `dotnet build` sin avisos y `dotnet test` con 261 pruebas correctas (213 en la 0.3.0). Verificado a mano el 2026-12-23 por el responsable: todo funciona; la lista de recientes mostraba archivos borrados y se corrigió.

### Pendiente
- Al guardar no se actualiza `MapMetadata.ModifiedAt`, y `MindMap.Title` no cambia con el texto del nodo central: hace falta un comando en Core (propuesto para la fase 5). El título se resolvió en la fase 5; la fecha, en la 0.10.0 (la pone Persistence al guardar).
- ~~La fase 6 prevé Espacio para plegar y desplegar ramas: hay que distinguir pulsar Espacio de mantenerlo para desplazar el lienzo~~: resuelto en la fase 6.
- Las conexiones libres que traiga un archivo se dibujan como una línea discontinua recta; su creación llegó en la fase 5; su edición y sus estilos llegan en la fase 8.
- ~~La App no tiene proyecto de pruebas~~: desde la fase 6 existe `tests/SGMM.App.Tests` para la lógica que no necesita ventanas.

## Fase 5: deshacer y rehacer, borrado y reconexión ✅

### Hecho (0.5.0)
- **Core**:
  - `UndoRedoStack.BeginTransaction`: transacciones (anidables) cuyos comandos forman un único paso de deshacer. Si se liberan sin confirmar, se deshacen. Deshacer, rehacer y vaciar no se permiten con una transacción abierta.
  - Comandos `DeleteNodesCommand` (uno o varios nodos con su subárbol), `ReparentNodeCommand` (impide ciclos), `AddFreeConnectorCommand` y `SetNodeKindCommand` (estándar o texto simple).
  - `SetNodeTextCommand` cambia también `MindMap.Title` si el nodo es el central.
  - `MindMap.RestoreRemoval` deshace un `RemoveNode` dejando el mapa idéntico, incluido el orden de hermanos, conectores, grupos, miembros y enlaces. Para ello `NodeRemoval` guarda las posiciones originales en propiedades internas.
  - `MindMap.RemoveFreeConnector` e `InsertFreeConnector`, ambos internos.
- **App**:
  - Supr borra; se pide confirmación si se borran más de 10 nodos (`DocumentViewModel.DeleteConfirmationThreshold`).
  - Alt + arrastrar sobre otro nodo reconecta: el destino se resalta en verde si es válido y en rojo si no, y se dibuja la rama prevista.
  - Edición > Reconectar a… (Ctrl+R): el siguiente clic elige el nuevo padre; Esc o un clic fuera de los nodos cancela.
  - Al reconectar, cada nodo se recoloca con su subárbol junto al nuevo padre, en una transacción (un solo paso de deshacer).
  - Ctrl + arrastrar desde el borde de un nodo crea una conexión libre; el cursor cambia a cruz sobre el borde.
  - Formato > Tipo de nodo.
  - `IDialogService.Confirm`.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| Transacciones en `UndoRedoStack`, además de `CompositeCommand` | Algunos pasos necesitan ver el mapa ya modificado para calcular el siguiente comando (por ejemplo, colocar varios nodos reconectados uno debajo de otro). |
| Al reconectar, el nodo se recoloca junto al nuevo padre | Si se quedara donde estaba, la rama nueva cruzaría el lienzo. La colocación es la misma que la de un nodo nuevo (`NewNodePlacement`). |
| Alt + soltar sobre un destino no válido no cambia nada; Alt + soltar en vacío mueve los nodos sin reconectar | Así no se pierde un arrastre por soltar Alt un momento tarde. |
| Ctrl + clic en el interior de un nodo sigue alternando la selección; solo el borde (7 px de pantalla) inicia una conexión | El enunciado pide arrastrar «desde el borde» y así no se pierde Ctrl + clic. |
| No se crea una conexión libre repetida entre los mismos dos nodos (en cualquier sentido) | Dos líneas superpuestas no se distinguen en el lienzo. |
| Versión 0.5.0 | Funcionalidad nueva y compatible: borrar, reconectar, conexiones libres y cambio de tipo. El formato de archivo no cambia. |
| Umbral de confirmación del borrado: más de 10 nodos | Es el N del enunciado. Por debajo no se pregunta porque el borrado se puede deshacer. |
| Cambiar el tipo = cambiar la clase de nodo (estándar o texto simple) | Son las dos clases del modelo. Si el nodo usa el estilo integrado de su clase, pasa al de la otra; si usa uno propio, lo conserva. |

### Verificación
- 0.5.0: `dotnet build` sin avisos y `dotnet test` con 324 pruebas correctas (261 en la 0.4.0). Cada commit de la fase compila y pasa sus pruebas por separado. La aplicación arranca y abre `samples/ejemplo.tmm`.
- Pendiente: que el responsable pruebe a mano los gestos (Alt + arrastrar, Ctrl + arrastrar desde el borde, Reconectar a…, Supr con más de 10 nodos).

### Pendiente
- ~~`MapMetadata.ModifiedAt` sigue sin actualizarse al guardar~~: resuelto en la 0.10.0; lo pone Persistence al escribir.
- Las conexiones libres aún no se pueden seleccionar ni borrar sueltas (se borran con sus nodos o con Deshacer). Su edición llega en la fase 8.
- ~~Borrar estilos de la paleta (pendiente de la fase 2)~~: resuelto en las fases 7 y 8.

## Fase 6: atajos de teclado centralizados ✅

### Hecho (0.6.0)
- **App** (`Shortcuts/`):
  - `CommandRegistry`: todos los comandos con Id fijo, nombre, categoría, ámbito (toda la ventana o solo el lienzo) y atajos por defecto.
  - `KeyChord`: combinación de teclas con texto en español («Ctrl+Mayús+G», «Supr») y forma neutra para el archivo. El teclado numérico cuenta como el principal.
  - `KeyMap`: atajos en uso, con conflictos y restablecimiento. `KeyMapStore` lo guarda en `%APPDATA%\TYPSA\SGMM\keymap.xml` (guardado seguro y lectura tolerante).
  - `ShortcutRouter`: decide qué comando ejecuta una tecla según dónde está el foco (lienzo, cuadro de texto u otro control). Ya no hay `KeyBinding` en la ventana ni teclas fijas en el lienzo.
  - Ayuda > Atajos de teclado (Ctrl+Mayús+L): buscador sin distinguir mayúsculas ni tildes, captura de la combinación con aviso de conflicto, atajos alternativos, quitar, restablecer uno o todos. Los cambios se aplican al aceptar.
  - Cada opción de menú y cada botón de la barra muestran el atajo actual.
  - Duplicar (Ctrl+D), Plegar o desplegar rama (Espacio, con un círculo que cuenta los nodos ocultos y que despliega al pulsarlo) y navegar con las flechas (el lienzo se desplaza hasta el nodo).
- **Core**: `SetCollapsedCommand`, `DuplicateNodesCommand` y `MindMap.IsHidden`. Añadidos a las pruebas encadenadas de deshacer y rehacer.
- **Layout**: `NodeNavigation.Find` (destino de las flechas).
- **Pruebas**: nuevo proyecto `tests/SGMM.App.Tests` (atajos, `keymap.xml` y ViewModel de la ventana de atajos), con el mismo `xunit.v3`.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| Agrupar, desagrupar, vínculo, imprimir y exportar se registran ya, desactivados | Sus atajos quedan reservados y las opciones se ven en los menús («Disponible en una versión posterior»). |
| `keymap.xml` guarda solo los atajos cambiados | Un comando nuevo de una versión posterior trae su atajo por defecto aunque el usuario ya tenga el archivo. |
| Espacio: pulsar y soltar pliega; mantener y arrastrar desplaza | Conserva el gesto de desplazamiento de la fase 4. La pulsación se reconoce al soltar si no ha habido arrastre. |
| Teclas reservadas: Esc, tecla Windows, Alt+F4, Alt+Tab, Alt+Espacio, F10, tecla de menú | Son del sistema o de la propia ventana de atajos. |
| Salir no está en el registro; el menú muestra «Alt+F4» | Alt+F4 es del sistema y no tiene sentido cambiarlo. |
| Ctrl+Mayús+L abre los atajos | Como en XMind 8; el enunciado no pedía ninguno. |
| En un cuadro de texto solo funcionan los atajos con Ctrl, Alt o teclas de función | Tab, Enter, Supr, Espacio y las flechas deben escribir o mover el cursor. |
| Ámbito «lienzo» para los comandos de edición | Supr o las flechas no deben actuar sobre el mapa con el foco en otro control. |
| Al crear un hijo de un nodo plegado, o reconectar a él, se despliega en el mismo paso de deshacer | Si no, el nodo nuevo quedaría oculto. |
| Proyecto de pruebas para la App | La lógica de atajos es lo bastante compleja para probarla; no añade paquetes. |
| Versión 0.6.0 | Funcionalidad nueva y compatible. El formato de archivo no cambia. |

### Verificación
- 0.6.0: `dotnet build` sin avisos y `dotnet test` con 469 pruebas correctas (324 en la 0.5.0). Cada commit de la fase compila y pasa sus pruebas por separado. La aplicación arranca, abre `samples/ejemplo.tmm`, Ctrl+Mayús+L abre la ventana de atajos y el buscador filtra.
- Pendiente: que el responsable pruebe a mano los gestos y la ventana de atajos.

### Pendiente
- Duplicar coloca la copia debajo del original y puede taparse con otros nodos hasta que lleguen las disposiciones automáticas (fase 11).
- Las opciones desactivadas (agrupar, desagrupar, vínculo, imprimir y exportar) se activarán en sus fases.
- Siguen pendientes de fases anteriores: `MapMetadata.ModifiedAt` al guardar (resuelto en la 0.10.0) y seleccionar y borrar conexiones libres sueltas (resuelto en la fase 8). Borrar estilos de la paleta se resolvió en las fases 7 y 8.

## Fase 7: tipos de nodo y configuración general ✅

### Hecho (0.7.0)
- **Core**:
  - `NodeType` con todas las propiedades de aspecto: forma, radio de las esquinas, relleno sólido o degradado, borde (color, grosor y estilo), sombra, márgenes interiores, letra (fuente, tamaño, color, negrita, cursiva y alineación) y tamaño mínimo y ancho máximo. `NodeStyleOverride` admite las mismas propiedades como cambios locales.
  - `ShapeIds` sustituye a `ShapeKind`: la forma es un identificador abierto, validado solo por su sintaxis.
  - Cuatro tipos predeterminados (`StylePalette.DefaultNodeTypes`): Central, Principal (`nodo.principal`, nuevo), Secundario (`nodo.estandar`) y Texto plano. `MindMap.GetDefaultNodeTypeId` elige el de cada nivel; reconectar y cambiar la clase de nodo pasan al tipo del nuevo nivel si el nodo usaba uno de nivel.
  - `GeneralSettings.SelectionColor`.
  - Comandos `SetNodeTypeCommand`, `AddNodeTypeCommand`, `UpdateNodeTypeCommand`, `RemoveNodeTypeCommand` (los nodos del tipo borrado pasan a otro) y `SetGeneralSettingsCommand`.
- **Persistence**: formato 1.1 (atributos opcionales nuevos, esquema `tmm-1.1.xsd`) y `Migrator10To11`, que convierte los archivos 1.0 sin avisos. Prueba de compatibilidad con un archivo 1.0 real.
- **App**:
  - `Shapes/`: `IShapeRenderer`, `ShapeRenderer` (base), las diez formas integradas y `ShapeRegistry` (una forma no registrada se dibuja como rectángulo).
  - `NodeRenderer` mide y dibuja cada nodo con su estilo efectivo; lo usan el lienzo, el medidor de nodos y la vista previa. `NodeAppearance` queda para los elementos fijos del lienzo.
  - Lienzo con color de fondo, cuadrícula y color de selección del mapa.
  - Formato > Tipos de nodo… (lista, propiedades, vista previa en vivo, crear, duplicar, borrar y restablecer), Formato > Aplicar tipo, Formato > Configuración general… y tipo de la selección en el panel Propiedades. Selector de color propio con el de Windows (`ChooseColor`).
  - Tema Fluent claro u oscuro (`Application.ThemeMode`).

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| La forma es un identificador abierto (`ShapeIds`), no un enum | Una biblioteca de formas se añade registrando un `IShapeRenderer` en la App, sin cambiar Core ni el formato. Revisa la decisión 3 del ADR 0002. |
| Formato 1.1 con migrador desde la 1.0 | Solo hay atributos opcionales nuevos, pero el lector exige una cadena de migradores completa. El migrador además actualiza los tipos predeterminados no modificados y asigna «Principal» a los hijos del central, para que un mapa antiguo se vea como uno nuevo. |
| El Id `nodo.estandar` se conserva con el nombre «Secundario» | Cambiar el Id rompería los archivos existentes. |
| Nuevo tipo integrado «Principal» para los hijos del nodo central | Lo pide el enunciado (tipos por defecto). Los nodos cambian de tipo de nivel al reconectarlos. |
| El editor trabaja sobre copias y aplica todo como un único paso de deshacer | Aceptar o cancelar el editor completo es más claro que deshacer cada pulsación. |
| Al borrar un tipo, sus nodos pasan a «Secundario» (con confirmación si se usa) | Un nodo siempre tiene un tipo válido. Los tipos predeterminados no se pueden borrar, solo restablecer. |
| Los valores fuera de rango se acotan al aceptar y al dibujar, no al escribir | No se cambia lo que el usuario está tecleando. Un archivo editado a mano con valores extraños se dibuja igual. |
| El tema se guarda en el mapa (`GeneralSettings.MenuTheme`) | Ya estaba así en el modelo y el formato. Consecuencia: abrir un mapa cambia el tema de la interfaz. |
| `Application.ThemeMode` con WPF0001 suprimido en un solo método | Es el tema Fluent incluido en .NET (sin paquetes); .NET lo marca aún como «en evaluación». Está justificado en el código. |
| Selector de color propio + `ChooseColor` de Windows por P/Invoke | WPF no trae selector de color y no se añade ninguna dependencia. |
| Los números del editor usan el idioma de Windows (`1,5`) | Por defecto las vinculaciones de WPF usan en-US. |
| Versión 0.7.0 | Funcionalidad nueva y compatible: los archivos 1.0 se abren y las versiones anteriores abren los 1.1 con un aviso. |

### Verificación
- 0.7.0: `dotnet build` sin avisos y `dotnet test` con 610 pruebas correctas (469 en la 0.6.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- Probado en la aplicación con `samples/ejemplo.tmm`: el mapa 1.0 se abre convertido; cambiar la forma de «Secundario» a hexágono con sombra actualiza la vista previa y los 23 nodos, y Ctrl+Z lo deshace en un paso; cambiar el tipo desde el panel; cuadrícula y tema claro desde Configuración general, y deshacerlo.
- Pendiente: que el responsable pruebe a mano el editor de tipos, el selector de color y los temas.

### Pendiente
- Cambiar un tipo a uno más grande puede hacer que los nodos se solapen: las posiciones no se recalculan hasta las disposiciones automáticas (fase 11).
- ~~En tema oscuro, los iconos de la barra de herramientas se ven algo apagados~~: el responsable confirma el 2026-12-26 que se ven bien.
- La vista previa del editor muestra un único nodo; no hay vista previa del lienzo completo mientras se edita.
- Los cambios locales de estilo de un nodo (`NodeStyleOverride`) existen en el modelo y el formato, pero aún no hay interfaz para editarlos. Resuelto en la 0.10.0: sección «Formato de la selección» del panel Propiedades (forma, relleno, borde, color y tamaño del texto, negrita y cursiva; el resto de propiedades solo desde el archivo).
- Siguen pendientes de fases anteriores: `MapMetadata.ModifiedAt` al guardar (resuelto en la 0.10.0) y seleccionar y borrar conexiones libres sueltas (resuelto en la fase 8). Borrar estilos de conector y de grupo llegará con sus editores (fases 8 a 10).

## Fase 8: tipos de conector ✅

### Hecho (0.8.0)
- **Core**:
  - `ConnectorType` completo: trazado (`Straight`, `Curved`, `Orthogonal` y `OrgChart`, nuevo), radio de las esquinas, color, grosor, patrón, terminaciones de inicio y fin (`None`, `OpenArrow`, `ClosedArrow` —la antigua `Arrow`, con el mismo valor—, `Circle`, `Diamond` y `Square`) con su tamaño, y letra, color y fondo de la etiqueta. `ConnectorStyleOverride` admite las mismas propiedades como cambios locales.
  - Tipos predeterminados (`StylePalette.DefaultConnectorTypes`): Jerárquico (`conector.rama`) y Relación (`conector.libre`), con el aspecto con el que el lienzo ya dibujaba ramas y conexiones.
  - Comandos `AddConnectorTypeCommand`, `UpdateConnectorTypeCommand`, `RemoveConnectorTypeCommand` (las ramas pasan a Jerárquico y las conexiones libres a Relación), `SetConnectorTypeCommand`, `SetConnectorLabelCommand`, `SetConnectorControlPointsCommand` y `DeleteFreeConnectorsCommand`. `MoveNodesCommand.WithDescendantsAndConnectors` mueve los puntos de control de las conexiones cuyos dos nodos se mueven.
- **Layout**: `ConnectorRouter` calcula el trazado de cada conector (segmentos rectos y curvas de Bézier, esquinas redondeadas, recorte en el borde de los nodos y hueco para las terminaciones), la posición de la etiqueta, los puntos de control que se pueden arrastrar (`Handles`) y el resultado de arrastrar uno (`MoveHandle`). Es geometría pura, con pruebas.
- **Persistence**: formato 1.2 (atributos opcionales nuevos, esquema `tmm-1.2.xsd`) y `Migrator11To12`, que convierte los archivos 1.1 sin avisos. Prueba de compatibilidad con un archivo 1.1 real generado con la 0.7.0.
- **App**:
  - `ConnectorRenderer` dibuja línea, terminaciones, etiqueta y resalte de selección; lo usan el lienzo y la vista previa (`ConnectorTypePreview`).
  - Lienzo: selección de conectores (clic, Ctrl + clic), doble clic para la etiqueta, puntos de control de las conexiones libres seleccionadas que se arrastran con vista previa y se aplican al soltar (un paso de deshacer), Supr borra las conexiones libres seleccionadas.
  - Formato > Tipos de conector… (lista, propiedades, vista previa en vivo, crear, duplicar, borrar y restablecer), Formato > Aplicar tipo de conector y Formato > Restablecer recorrido del conector.
  - Panel Propiedades: tipo del conector seleccionado o de las ramas de los nodos seleccionados, etiqueta del conector y Restablecer recorrido.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| El trazado se calcula en `SGMM.Layout` y la App solo lo dibuja | Es geometría sin WPF: se prueba con xUnit y lo pueden reutilizar la exportación y la impresión. |
| Significado de los puntos de control según el trazado (paso en las rectas, controles de Bézier en las curvas, posición del tramo central en ángulo y organigrama) | Con un mismo campo del modelo (`ControlPoints`) se edita cualquier trazado. Sin puntos, el recorrido es automático y sigue a los nodos. |
| Al cambiar el trazado de un tipo no se borran los puntos de control de sus conectores | Se interpretan con el trazado nuevo; Restablecer recorrido los quita. |
| Solo las conexiones libres muestran puntos de control | Lo pide el enunciado; las ramas siguen siempre la disposición del mapa. |
| Formato 1.2 con migrador desde la 1.1; `arrow` pasa a `closedArrow` | Hay terminaciones nuevas y «flecha» ya no es un nombre único. El enum conserva el valor numérico, así que el modelo no cambia de significado. |
| El Id `conector.rama` se conserva con el nombre «Jerárquico» | Cambiar el Id rompería los archivos existentes. |
| La selección es de nodos o de conectores, nunca mezclada | El panel y Supr actúan siempre sobre una sola clase de elementos. |
| Con nodos seleccionados, el tipo de conector del panel cambia sus ramas | Permite cambiar el aspecto de las ramas sin tener que hacer clic en líneas finas. |
| La etiqueta se escribe en el panel lateral, no sobre el lienzo | Reutiliza un cuadro de texto normal (deshacer, Intro, Escape) sin otro editor flotante. |
| Los puntos de control tienen tamaño fijo en pantalla | Se pueden coger con cualquier zoom. |
| Versión 0.8.0 | Funcionalidad nueva y compatible: los archivos anteriores se abren y las versiones anteriores abren los 1.2 con un aviso. |

### Verificación
- 0.8.0: `dotnet build` sin avisos y `dotnet test` con 713 pruebas correctas (610 en la 0.7.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- Probado en la aplicación con el archivo 1.1 de las pruebas de compatibilidad: se abre convertido; ramas curvas, cambio local con flecha, tipo propio punteado y conexión con puntos de control y etiqueta se dibujan bien. El editor de tipos de conector se abre con su vista previa.
- Pendiente: que el responsable pruebe a mano el arrastre de los puntos de control, la selección de conectores y el editor.

### Pendiente
- ~~Las ramas nuevas toman siempre el tipo Jerárquico, aunque la rama del padre tenga otro~~: resuelto en la 0.10.0; heredan el tipo de la rama del padre.
- ~~La etiqueta va siempre en el punto medio del recorrido; no se puede arrastrar~~: el responsable decide el 2026-12-26 dejarlo así.
- Los cambios locales de estilo de un conector (`ConnectorStyleOverride`) existen en el modelo y el formato, pero aún no hay interfaz para editarlos. Resuelto en la 0.10.0: sección «Formato de la selección» del panel Propiedades (color, grosor, patrón y terminaciones; el recorrido y la etiqueta, solo desde el tipo).
- No se puede llegar a un conector con el teclado. Aplazado el 2026-12-26 hasta que se trabaje la accesibilidad.

## Fase 9: bibliotecas de estilos reutilizables ✅

### Hecho (0.9.0)
- **Core**: `StyleLibrary` (nombre, descripción, configuración general y tipos de nodo, conector y grupo; `FromMap` copia el estilo de un mapa) y `ApplyStyleLibraryCommand`, que aplica una biblioteca en un único paso de deshacer emparejando los tipos por nombre (véase [docs/formato](formato/README.md#aplicar-una-biblioteca-a-un-mapa)). Comandos `AddGroupTypeCommand` y `UpdateGroupTypeCommand`, que hasta ahora no existían.
- **Persistence**: formato `.tmmstyle` 1.0 (`TmmStyleFormat`, `TmmStyleFile`: leer, escribir, guardado seguro) con el mismo vocabulario que `styles.xml`, y su esquema [tmmstyle-1.0.xsd](formato/tmmstyle-1.0.xsd). El contenido de `<styles>` de `tmm-1.2.xsd` pasa a un tipo con nombre (`stylesContent`) para compartirlo, sin cambiar lo que valida.
- **App**:
  - `StyleLibraryStore`: Mis estilos (`%APPDATA%\TYPSA\SGMM\styles`), carpeta corporativa (configurada o de la variable `SGMM_ESTILOS_CORPORATIVOS`), ejemplos incluidos y biblioteca predeterminada (preferencias en `estilos.json`).
  - Formato > Estilos…: lista con vista previa de los tipos, aplicar al mapa (botón o doble clic), guardar el estilo actual, importar, exportar, borrar, predeterminada para mapas nuevos y carpeta corporativa.
  - Los mapas nuevos se crean con la biblioteca predeterminada, sin cambios pendientes ni paso de deshacer.
  - Tres estilos de ejemplo en `src/SGMM.App/Styles` (recursos incrustados): Corporativo TYPSA (que añade el tipo «Destacado»), Clásico y Alto contraste.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| Las bibliotecas se copian en el mapa al aplicarlas | Mantiene la decisión de la fase 2 de que cada mapa sea autocontenido: un mapa se abre igual aunque la biblioteca se borre o cambie, o en otro equipo. Lo que cambia respecto a la 0.2.0 es que ahora sí hay bibliotecas compartidas, como pide el plan. |
| Emparejar por nombre sin distinguir mayúsculas ni tildes, con el Id integrado como respaldo | El enunciado pide emparejar por nombre. Los Ids de los tipos creados por el usuario son aleatorios y distintos en cada mapa. El respaldo permite que una biblioteca que renombra «Central» se aplique al nodo central. |
| El tipo emparejado conserva su Id y toma el nombre de la biblioteca | Así los nodos y conectores no cambian de tipo: no hace falta reasignarlos y deshacer es más simple. |
| Los tipos del mapa que no están en la biblioteca se conservan | Aplicar un estilo nunca borra tipos ni cambia el tipo de ningún elemento. |
| `.tmmstyle` es XML plano en el espacio de nombres del `.tmm`, con su propia versión | Reutiliza el código y el esquema de `styles.xml`; se puede leer y editar a mano. |
| Una biblioteca puede no tener los tipos integrados | Permite bibliotecas parciales (por ejemplo, solo unos tipos de nodo extra). |
| Bibliotecas corporativas y ejemplos de solo lectura | La carpeta corporativa suele estar en un servidor sin permiso de escritura y su contenido lo mantiene un responsable. Para cambiar una, se aplica y se guarda en Mis estilos. |
| Variable de entorno `SGMM_ESTILOS_CORPORATIVOS` como carpeta corporativa por defecto | Sistemas puede configurarla en todos los equipos sin que cada usuario tenga que elegirla. |
| Importar nunca sustituye una biblioteca; guardar con un nombre existente pregunta | Importar es copiar un archivo ajeno; sobrescribir sin querer haría perder una biblioteca propia. |
| El mapa nuevo con la biblioteca predeterminada no tiene paso de deshacer | El estilo forma parte del mapa recién creado; deshacerlo dejaría un mapa que el usuario no ha pedido. Se aplica con el comando y después se vacía el historial. |
| Versión 0.9.0 | Funcionalidad nueva y compatible: el formato `.tmm` no cambia de versión y `.tmmstyle` es un formato nuevo. |

### Verificación
- 0.9.0: `dotnet build` sin avisos y `dotnet test` con 823 pruebas correctas (713 en la 0.8.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- La ventana Formato > Estilos se ha dibujado con los tres ejemplos (vista previa de tipos de nodo y de conector sobre el fondo de cada biblioteca).
- Pendiente: que el responsable pruebe a mano la ventana en la aplicación (aplicar, guardar, importar, exportar, predeterminada y carpeta corporativa) y revise los colores de «Corporativo TYPSA» con la guía de imagen corporativa.

### Pendiente
- Los colores de «Corporativo TYPSA» (rojo `#C8102E` y gris `#3C3C3B`) son una propuesta; hay que ajustarlos a la guía oficial. El responsable decide el 2026-12-26 dejarlos así por el momento.
- Aplicar un estilo con nodos más grandes puede hacer que se solapen: las posiciones no se recalculan hasta las disposiciones automáticas (fase 11).
- ~~No hay editor de tipos de grupo~~: resuelto en la 0.11.0 con Formato > Tipos de grupo…
- ~~No se puede renombrar ni editar la descripción de una biblioteca guardada~~: resuelto en la 0.10.0 con Formato > Estilos > Propiedades…

## Decisiones sobre los pendientes (2026-12-26)

El responsable revisó los pendientes de las fases 1 a 9 y decidió:

| Pendiente | Decisión | Motivo |
|---|---|---|
| `MapMetadata.ModifiedAt` no se actualiza | **Lo pone Persistence al guardar**: `TmmFile.Save` escribe la fecha actual en el archivo (con un reloj que se puede sustituir en las pruebas). El mapa en memoria no cambia. | No deja un paso «Guardar» en el historial ni necesita una excepción a la regla de los comandos (CLAUDE.md §3). La interfaz no muestra la fecha. |
| Tipo de las ramas nuevas | **Heredan el tipo de la rama del padre**; los hijos del nodo central usan Jerárquico. Duplicar sigue copiando la rama y reconectar conserva el tipo de la rama. | Una rama con un tipo propio mantiene su aspecto al crecer, como en otras herramientas de mapas mentales. No cambia el formato. |
| Mover la etiqueta de un conector | **Se deja como está**: siempre en el punto medio del recorrido. | No compensa cambiar el formato por ello. |
| Llegar a un conector con el teclado | **Aplazado** hasta que se trabaje la accesibilidad. | — |
| Interfaz para los cambios locales de estilo | **Sección «Formato de la selección» en el panel Propiedades** para los nodos y conectores seleccionados, con «Quitar cambios locales». Cada cambio es un paso de deshacer. | Retocar un elemento sin abrir ventanas ni crear tipos. |
| Renombrar una biblioteca de estilos | **Botón «Propiedades…» en Formato > Estilos** (nombre y descripción), solo en Mis estilos. | Las corporativas y los ejemplos son de solo lectura. |
| Borrar estilos de la paleta | **Cerrado**: resuelto en las fases 7 y 8; los tipos de grupo llegan con su editor en la fase 10. | — |
| Solapamientos al duplicar, cambiar de tipo o aplicar estilos | **Esperar a la fase 11** (disposiciones automáticas). | Un arreglo provisional se tiraría después. |
| Colores de «Corporativo TYPSA» | **Se dejan como están** por el momento. | — |
| Iconos apagados en tema oscuro | **Cerrado**: el responsable confirma que se ven bien. | — |
| Pruebas a mano de las fases 5 a 9 | **Siguen pendientes.** | — |
| `samples/borrar.tmm` (archivo temporal sin versionar) | **Borrado.** | — |

### Hecho (0.10.0)
- **Persistence**: `TmmFile.Save` escribe la hora de guardado en `<metadata modified>`; la sobrecarga con `TimeProvider` permite fijarla en las pruebas. `TmmWriter.Write` sigue escribiendo el mapa tal cual.
- **Core**:
  - `MindMap.GetDefaultBranchTypeId`: la rama de un hijo nuevo toma el tipo de la rama de su padre (Jerárquico para los hijos del central). Los cambios locales de la rama del padre no se heredan.
  - `SetNodeStyleOverrideCommand` y `SetConnectorStyleOverrideCommand`: cambian los cambios locales de varios elementos con una función (así se conservan los demás cambios de cada uno) y guardan como `null` los que se quedan vacíos (`IsEmpty`). `Clear` los quita. Incluidos en las pruebas encadenadas.
- **App**:
  - Panel Propiedades > Formato de la selección (`SelectionFormatViewModel`): forma, relleno, color y grosor del borde, color y tamaño del texto, negrita y cursiva de los nodos; color, grosor, patrón y terminaciones de los conectores; «Quitar cambios de formato». El panel tiene barra de desplazamiento.
  - Formato > Estilos > Propiedades…: nombre y descripción de las bibliotecas de Mis estilos (`StyleLibraryStore.UpdateProperties`); el archivo cambia de nombre y la predeterminada se conserva.

### Decisiones tomadas (0.10.0)
| Decisión | Motivo |
|---|---|
| Los comandos de estilo local reciben una función, no los valores finales | Cambiar una propiedad en varios elementos conserva el resto de cambios locales de cada uno. |
| Los controles muestran el estilo efectivo del elemento principal de la selección | Con una selección mixta no hay un único valor que mostrar; el cambio se aplica a todos. |
| Los números del panel se aplican con Intro o al salir del cuadro, y se acotan a los rangos del editor de tipos | Evita un paso de deshacer por cada tecla y valores que no se pueden dibujar. |
| El panel no ofrece todas las propiedades del estilo (degradado, sombra, márgenes, fuente, recorrido, etiqueta…) | Son las de uso más frecuente; para lo demás está el editor de tipos. Se pueden añadir sin cambiar Core ni el formato. |
| Renombrar una biblioteca con el nombre de otra se rechaza con un aviso | Igual que importar, no se sustituye una biblioteca sin querer. |
| Versión 0.10.0 | Funcionalidad nueva y compatible; el formato de archivo no cambia. |

### Verificación
- 0.10.0: `dotnet build` sin avisos y `dotnet test` con 876 pruebas correctas (823 en la 0.9.0). Cada commit compila y pasa sus pruebas por separado.
- La aplicación arranca, abre `samples/ejemplo.tmm` y muestra la sección «Formato de la selección» en el panel.
- Pendiente: que el responsable pruebe a mano la sección con nodos y conectores seleccionados y Formato > Estilos > Propiedades…

## Fase 10: grupos y nodos de texto plano ✅

### Hecho (0.11.0)
- **Core**:
  - Nodos libres: un mapa puede tener nodos sin padre ni rama, además del central (`MindMap.FloatingNodes`, `Node.IsFloating`), con sus propios descendientes. `AddFloatingNodeCommand` crea un texto libre, `DetachNodesCommand` desenlaza nodos (con sus descendientes) y `ReparentNodeCommand` enlaza un nodo libre creándole una rama. Se revisa la decisión 1 del [ADR 0002](adr/0002-modelo-dominio.md).
  - Grupos: un nodo solo puede estar en un grupo (`MindMap.GetGroupOf`). Cada grupo tiene un título opcional (`Group.Title`). `GroupType` añade el radio de las esquinas y el aspecto del título, y `ShapeIds.Hull` (envolvente ajustada).
  - Comandos `GroupNodesCommand` (funde los grupos tocados en el nuevo), `UngroupCommand`, `RemoveFromGroupCommand`, `SetGroupTitleCommand`, `SetGroupTypeCommand` y `RemoveGroupTypeCommand` (los grupos del tipo borrado pasan al predeterminado), con sus pruebas de deshacer y rehacer.
- **Persistence**: formato `.tmm` 1.3 ([tmm-1.3.xsd](formato/tmm-1.3.xsd)): `<floatingNodes>` después del nodo central, atributo `title` de los grupos y nuevos atributos de `groupType`. `Migrator12To13` solo cambia la versión. `.tmmstyle` pasa a la 1.1 ([tmmstyle-1.1.xsd](formato/tmmstyle-1.1.xsd)). Al leer, un nodo que está en varios grupos se queda en el primero y se avisa. Prueba de compatibilidad con un archivo 1.2 real guardado por la 0.10.0.
- **Layout**: `GroupOutline.Compute` calcula el contorno de un grupo a partir de los rectángulos de sus miembros (rectángulo, redondeado, elipse que pasa por las esquinas de la caja o envolvente convexa con esquinas redondeadas) y sabe si un punto está dentro.
- **App**:
  - Ctrl+G agrupa y Ctrl+Mayús+G desagrupa. Edición > Quitar del grupo y Desenlazar.
  - El lienzo dibuja los grupos detrás de conectores y nodos (`GroupRenderer`), con su título encima; los contornos siguen a los nodos al arrastrarlos.
  - Un clic en un miembro, en el fondo o en el título de un grupo lo selecciona entero (el rectángulo de selección también), y se mueve y se borra entero. Doble clic entra en el grupo; Esc lo deja seleccionado al salir y un clic fuera también sale.
  - Panel Propiedades: tipo y título del grupo seleccionado.
  - Formato > Tipos de grupo…: editor con vista previa (`GroupTypesViewModel`, `GroupTypesWindow`, `GroupTypePreview`).
  - Insertar > Texto (en el centro de la ventana) y doble clic en una zona vacía crean un texto libre y empiezan a editarlo.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| Nodos libres en el modelo, no hijos ocultos del central | El enunciado pide texto «libre en el lienzo»; un hijo oculto se movería con el central y aparecería al navegar. También servirá para las imágenes e iconos libres. Revisa la decisión 1 del ADR 0002. |
| Un nodo, un solo grupo | Un grupo se selecciona como un único objeto; con grupos solapados, un clic no sabría qué seleccionar. Agrupar nodos que ya están en un grupo funde ese grupo en el nuevo. |
| El grupo nuevo hereda el tipo, el título y la posición del primer grupo fundido | Añadir un nodo a un grupo (seleccionarlo con el grupo y pulsar Ctrl+G) no le cambia el aspecto. |
| Un grupo seleccionado equivale a sus miembros seleccionados | Mover, borrar, duplicar o cambiar el tipo de los nodos funciona igual sin código nuevo. Los miembros no llevan resalte propio: lo lleva el contorno. |
| El título se escribe en el grupo y su aspecto lo da el tipo | Igual que la etiqueta de los conectores. |
| La elipse pasa por las esquinas de la caja de los miembros | Una elipse inscrita en la caja dejaría fuera las esquinas de los nodos. |
| Versión 0.11.0 | Funcionalidad nueva compatible: el formato pasa a la 1.3, pero los archivos anteriores se siguen abriendo. |

### Verificación
- 0.11.0: `dotnet build` sin avisos y `dotnet test` con 976 pruebas correctas (876 en la 0.10.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- La aplicación abre el archivo de compatibilidad 1.2 y dibuja sus dos grupos (elipse y rectángulo redondeado) detrás de los conectores. La vista previa del editor se ha dibujado con las cuatro formas y título.
- Pendiente: que el responsable pruebe a mano agrupar, entrar y salir de un grupo, arrastrarlo, el editor de tipos de grupo, Insertar > Texto, el doble clic en el lienzo y Alt + arrastrar un texto libre sobre un nodo.

### Pendiente
- ~~Un texto libre se coloca donde se crea; la fase 11 decidirá si las disposiciones automáticas lo mueven.~~ Resuelto en la fase 11: los nodos libres no se mueven; sus hijos sí se colocan.
- No hay grupos anidados (un grupo dentro de otro).

## Fase 11: disposiciones automáticas ✅

### Hecho (0.12.0)
- **Core**:
  - `MindMap.Layout` (`LayoutSettings`) guarda el tipo de disposición y las separaciones horizontal y vertical (de 0 a 500).
  - `Node.BranchLayout` da a una rama una disposición propia; `MindMap.GetChildrenLayout` resuelve la que se aplica.
  - Comandos `SetLayoutSettingsCommand` y `SetBranchLayoutCommand`, incluidos en las pruebas encadenadas.
- **Layout**:
  - `ILayoutAlgorithm` (con `LayoutSpacing`) y siete algoritmos: mapa mental, árbol vertical, árbol horizontal, organigrama, espina de pez, radial y libre.
  - Los árboles usan Reingold-Tilford con contornos, para nodos de tamaños distintos, y reparten el espacio entre hermanos como Walker.
  - `MapLayout` combina la disposición del mapa con la de las ramas, que se tratan como bloques rígidos. Respeta las ramas plegadas, cuyos descendientes ocultos se mueven con su nodo, y deja en su sitio los nodos libres.
  - `MapLayout` también da el lugar entre hermanos al soltar un nodo (`SiblingIndexForDrop`) y el lado de una rama nueva del mapa mental.
- **Persistence**: formato `.tmm` 1.4 ([tmm-1.4.xsd](formato/tmm-1.4.xsd)), con el elemento `<layout>` y el atributo `layout` de los nodos. `Migrator13To14` solo cambia la versión. Hay una prueba de compatibilidad con un archivo 1.3 real.
- **App**:
  - Menú Disposición: disposición del mapa, disposición de la rama, Reorganizar ahora (Ctrl+Mayús+R) y Separación entre nodos….
  - Con una disposición automática, el mapa se recoloca tras cada cambio, dentro del mismo paso de deshacer (`DocumentViewModel.Layout.cs`).
  - Arrastrar un nodo lo reordena entre sus hermanos.
  - El lienzo anima los cambios de posición (`MapCanvas.Animation.cs`).

### Decisiones tomadas
Están detalladas en el [ADR 0003](adr/0003-disposiciones-automaticas.md).

| Decisión | Motivo |
|---|---|
| Mover un nodo en una disposición automática **reordena a sus hermanos**, no lo fija | Un nodo fijado rompe la garantía de que no hay solapes y crea un estado que no se ve. En un árbol, arrastrar para cambiar el orden es lo esperado. Para colocar a mano una parte del mapa, se le pone a esa rama la disposición Libre. |
| Soltar un nodo en su sitio no añade ningún paso de deshacer | Vuelve a su sitio con la transición y el documento no queda modificado. |
| La disposición se guarda en `map.xml`, no en la configuración general | Las bibliotecas de estilos sustituyen la configuración general, y no deben cambiar cómo se coloca el mapa. |
| Se recoloca tras cada cambio, en el mismo paso de deshacer | Deshacer devuelve a la vez el cambio y las posiciones. Resuelve también los solapes al duplicar, cambiar de tipo o aplicar estilos, que estaban pendientes de la fase 9. |
| Los archivos anteriores y los mapas nuevos empiezan con la disposición libre | Al abrir un archivo no se mueve nada. Que los mapas nuevos empiecen en mapa mental queda a decisión del responsable. |
| Los nodos libres (por ejemplo, los textos libres) no se mueven; sus hijos sí se colocan | Se crean precisamente para ponerlos donde se quiera. |
| En el mapa mental, cada rama se queda en su lado salvo al elegir la disposición o al usar Reorganizar ahora | El mapa no salta de lado con cada cambio. Las ramas nuevas van al lado con menos altura. |
| La animación es solo de la vista (250 ms, con salida suave) | El modelo ya tiene las posiciones finales y los clics usan esas. Si Windows tiene las animaciones desactivadas, el cambio es inmediato. |
| Versión 0.12.0 | Funcionalidad nueva y compatible: el formato pasa a la 1.4 y los archivos anteriores se siguen abriendo. |

### Verificación
- 0.12.0: `dotnet build` sin avisos y `dotnet test` con 1294 pruebas correctas (976 en la 0.11.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- Las pruebas de Layout comprueban, con mapas aleatorios de todas las disposiciones (con ramas propias y plegadas), que no hay solapes, que el resultado es el mismo para el mismo mapa (también tras guardarlo y volver a abrirlo) y que aplicar la disposición dos veces no cambia nada. Rendimiento: unos 5 ms con 500 nodos y unos 25 ms con 2000.
- No se ha arrancado la aplicación en esta fase. Pendiente: que el responsable pruebe a mano el menú Disposición, el arrastre en las disposiciones automáticas y la animación.

### Pendiente
- Decidir si los mapas nuevos empiezan con la disposición de mapa mental en lugar de la libre.
- Mientras se arrastra en una disposición automática, no se ve el lugar en el que caerá el nodo: solo se ve al soltarlo.
- Los puntos de control de las conexiones libres no se recolocan cuando la disposición automática mueve sus nodos.

## Fase 12: imágenes e iconos ✅

### Hecho (0.13.0)
- **Core**:
  - `NodeImage` (adjunto, tamaño natural y tamaño dibujado, que mantiene la proporción) y `Node.Image`.
  - `IconRef` con color, tamaño y posición respecto al texto (`IconPlacement`).
  - Comandos `SetNodeImageCommand` y `SetNodeIconCommand`. `AddChildNodeCommand` y `AddFloatingNodeCommand` admiten imagen e icono. Todo incluido en las pruebas encadenadas.
- **Persistence**:
  - Formato `.tmm` 1.5 ([tmm-1.5.xsd](formato/tmm-1.5.xsd)), con el elemento `<image>` y los atributos `color`, `size` y `placement` de `<icon>`.
  - Lectura tolerante: corrige la proporción y los tamaños fuera de rango, y avisa si falta el adjunto.
  - `Migrator14To15` solo cambia la versión. Hay una prueba de compatibilidad con un archivo 1.4 real.
- **App**:
  - Imágenes en un nodo, como nodo hijo o libres (menú Insertar y arrastrar archivos). Se redimensionan con un tirador o desde el panel, y los formatos admitidos son PNG, JPG, BMP, GIF y SVG básico (`Svg/`).
  - Límite de tamaño en Herramientas > Opciones (`AppPreferencesStore`).
  - Biblioteca de iconos (`Icons/`): `IIconProvider`, `IconCatalog` y `TablerIconProvider`, con 250 iconos incluidos y descarga verificada de la colección completa.
  - Pestaña Iconos con buscador y categorías, y sección Icono en Propiedades (color, tamaño y posición).
  - El `.tmm` guarda una copia de cada icono usado.
  - `tools/tabler/` regenera el subconjunto. Tabler Icons está registrado en [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

### Decisiones tomadas
Están detalladas en el [ADR 0004](adr/0004-imagenes-e-iconos.md). Esta fase **revisa la decisión de la 0.2.0** de quitar imágenes e iconos del alcance.

| Decisión | Motivo |
|---|---|
| Un nodo imagen o icono es un nodo de texto simple sin texto; uno libre, un nodo libre | Todo lo que ya existe (selección, grupos, disposiciones, deshacer…) funciona sin código nuevo. |
| El tamaño de la imagen se guarda en el modelo | Un nodo se mide sin leer la imagen, y las disposiciones siguen siendo puras. |
| Las imágenes se guardan con un nombre sacado de su huella (`images/<sha256>.<ext>`) y las que no se usan se descartan al guardar | Una imagen repetida se guarda una vez, y deshacer no necesita volver a leer el archivo. |
| El límite de tamaño es una preferencia del usuario, no del mapa | Controla el peso de los archivos que se crean en cada equipo. |
| Intérprete propio de SVG y de trazados, sin DTD | No hace falta ningún paquete NuGet, y un SVG no puede leer archivos del equipo. |
| Clave `biblioteca:nombre` e `IIconProvider` | Para añadir una biblioteca no hay que tocar Core ni el formato. |
| Copia de los iconos usados dentro del `.tmm` | El mapa se ve igual sin la biblioteca completa. |
| 250 iconos incluidos, sin los de la categoría «Brand» | Los logotipos de marcas comerciales no se incluyen. |
| Descarga de 3 archivos de la versión fijada 3.62.0, con huella SHA-256 | Una descarga alterada o de otra versión se rechaza. |
| Versión 0.13.0 | Funcionalidad nueva y compatible: el formato pasa a la 1.5 y los archivos anteriores se siguen abriendo. |

### Verificación
- 0.13.0: `dotnet build` sin avisos y `dotnet test` con 1439 pruebas correctas (1294 en la 0.12.0).
- La aplicación arranca sin errores. Se probó a mano el cambio entre las pestañas Propiedades e Iconos, tras corregir el fallo que dejaba el panel bloqueado en Iconos.
- No se ha hecho la descarga real de la biblioteca completa desde la aplicación. Sí se comprobaron la licencia, la ruta de jsDelivr y las huellas de los archivos.
- Pendiente: que el responsable pruebe a mano la inserción y el redimensionado de imágenes, el panel de iconos y la descarga.

### Pendiente
- Decidir si se filtran también los iconos «Brand» de la descarga completa.
- Las imágenes no se reducen al insertarlas: una foto grande ocupa en el `.tmm` lo mismo que el archivo original, dentro del límite.
- Un GIF animado se ve quieto, y el SVG solo se dibuja en su versión básica (sin texto, degradados ni `<use>`).
- No se puede pegar una imagen desde el portapapeles.
- Mientras se escribe el texto de un nodo con imagen, el cuadro de edición tapa la imagen.

## Fase 13: vínculos ✅

### Hecho (0.14.0)
- **Core**:
  - `SetNodeLinksCommand` cambia la lista de enlaces de un nodo como un paso de deshacer y comprueba los vínculos internos. Está incluido en las pruebas encadenadas.
  - `LinkTargets`: vínculo efectivo de un nodo (su primer enlace o la primera URL del texto), detección de URL, rutas relativas a la carpeta del `.tmm`, carpetas (ruta que termina en separador), ejecutables y esquemas de URL seguros.
- **Persistence**: sin cambios. El formato 1.0 ya guardaba los enlaces y sigue en la 1.5.
- **App**:
  - Insertar > Vínculo… (Ctrl+L, que deja de estar desactivado), Abrir vínculo y Quitar vínculo.
  - Diálogo Insertar vínculo (`LinkDialogViewModel`, `LinkWindow`): página web, carpeta, archivo o nodo del mapa (con buscador), «Examinar…», ruta relativa o absoluta y una línea que muestra lo que se guardará.
  - Apertura con `ILinkLauncher` / `ShellLinkLauncher` (`Process.Start` con `UseShellExecute`). Avisa si la ruta no existe y pide confirmación ante ejecutables y esquemas raros. Un vínculo interno selecciona el nodo y despliega su rama (`DocumentViewModel.Links.cs`).
  - Lienzo: eslabón en la esquina superior derecha de los nodos con vínculo, ayuda emergente con el destino y Mayús + clic para abrir (`MapCanvas.Links.cs`).

### Decisiones tomadas
Están detalladas en el [ADR 0005](adr/0005-vinculos.md).

| Decisión | Motivo |
|---|---|
| Una carpeta es un enlace `File` cuya ruta termina en separador | No cambia el formato, y el indicador sabe qué es sin consultar una unidad de red. |
| La interfaz edita el primer enlace y conserva los demás | El modelo admite varios, pero Mayús + clic abre uno. |
| Las URL del texto se detectan al dibujar y al abrir, sin guardarse como enlace | Si se borra la URL del texto, el vínculo desaparece, y escribir no crea pasos de deshacer ocultos. |
| Ruta relativa a la carpeta del `.tmm` por defecto si el mapa está guardado; absoluta si está en otra unidad | Una carpeta de proyecto se puede mover o copiar entera sin romper los vínculos. |
| Confirmación ante ejecutables y ante esquemas que no son `http`, `https`, `mailto` ni `ftp` | Un mapa recibido de otra persona no puede ejecutar nada con un clic. |
| El indicador no cambia el tamaño del nodo | Las disposiciones automáticas y las medidas no cambian. |
| Versión 0.14.0 | Funcionalidad nueva y compatible; el formato no cambia. |

### Verificación
- 0.14.0: `dotnet build` sin avisos y `dotnet test` con 1542 pruebas correctas (1439 en la 0.13.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- La aplicación arranca sin errores. Una prueba en un hilo STA crea la ventana del diálogo y dibuja el indicador.
- Pendiente: que el responsable pruebe a mano el diálogo, la ayuda emergente, Mayús + clic con una web, una carpeta de red, un documento de Office, un ejecutable y un vínculo interno a una rama plegada.

### Pendiente
- «Guardar como» en otra carpeta no reescribe las rutas relativas, que dejan de apuntar a su destino.
- Las URL escritas en el texto no se ven subrayadas.
- La comprobación de que existe una ruta de red no disponible puede tardar unos segundos (la hace Windows).
- El panel Propiedades no tiene una sección Vínculo: se gestiona desde el menú Insertar.

## Fase 14: impresión y exportación ✅

### Hecho (0.15.0)
- **Core, Layout y Persistence**: sin cambios. Imprimir y exportar no modifican el mapa, así que no hay comandos nuevos, y el formato sigue en la 1.5.
- **App** (`Export/`):
  - `MapSceneBuilder` dibuja el mapa o la selección en un `DrawingGroup` (`MapScene`) con los dibujantes del lienzo, sin selección ni cuadrícula y sin los descendientes de las ramas plegadas. También resuelve los vínculos (`ExportLinkTarget`).
  - `RasterExporter`: PNG, JPG, BMP y TIFF con `RenderTargetBitmap`, de 24 a 1200 PPP, con fondo transparente en PNG. El límite es de 20 000 píxeles por lado y 100 millones de píxeles.
  - `SvgExporter`: SVG propio que recorre el dibujo. El texto va como texto (o como trazados, si se elige) y los vínculos externos se pueden pulsar.
  - `PdfExporter`: PDF vectorial de una página A4 o A3 con PDFsharp. El mapa se ajusta a la página, el texto se puede buscar y los vínculos a webs, archivos y otros nodos se pueden pulsar.
  - Impresión: `PrintLayout` reparte el mapa en páginas, `PrintPageVisual` dibuja cada una (vista previa y `FixedDocument`) y `IMapPrinter` / `WpfMapPrinter` imprime con `PrintDialog`.
  - Archivo > Imprimir… (Ctrl+P): vista previa (`PrintPreviewViewModel`, `PrintPreviewWindow`) con papel, orientación, márgenes, ajustar a una página o escala manual, y encabezado y pie.
  - Archivo > Exportar… (Ctrl+E): diálogo (`ExportDialogViewModel`, `ExportWindow`) y guardado a través de un archivo temporal (`MapExporter.ExportToFile`). La sesión recuerda las últimas opciones de exportación e impresión.
- **Dependencia**: PDFsharp-WPF 6.2.4 (MIT), registrada en [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).

### Decisiones tomadas
Están detalladas en el [ADR 0006](adr/0006-exportacion-pdf.md). El plan lo llamaba 0003, pero ese número ya estaba ocupado.

| Decisión | Motivo |
|---|---|
| **PDFsharp fijado en la 6.2.4** | Es la última versión con licencia MIT. Desde la 6.5.0 la licencia es AGPL-3.0 o comercial. No se debe actualizar sin revisar la licencia. |
| Un único dibujo del mapa para todos los formatos | Lo exportado se ve igual que el lienzo, y las formas o estilos nuevos llegan solos. |
| El texto del SVG y del PDF se escribe como texto, en la posición que le dio WPF | Se puede buscar y copiar, y las líneas no se desplazan. |
| «Ajustar» reduce el mapa, pero no lo amplía por encima del tamaño real | Un mapa pequeño no sale con letra enorme. Para ampliarlo está la escala manual de la impresión. |
| Los vínculos exportados siguen las precauciones del ADR 0005, sin preguntar | No se exportan ejecutables ni esquemas raros. Las rutas se escriben absolutas (`file:///`). |
| Imprimir y exportar no son comandos de dominio | No cambian el mapa ni añaden pasos de deshacer. |
| Versión 0.15.0 | Funcionalidad nueva y compatible; el formato no cambia. |

### Verificación
- 0.15.0: `dotnet build` sin avisos y `dotnet test` con 1618 pruebas correctas (1542 en la 0.14.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- Las pruebas comprueban el tamaño en píxeles y los PPP de las imágenes en los cuatro formatos, la transparencia del PNG, que el SVG es XML válido con texto y vínculos, y que el PDF tiene la página elegida, la fuente incrustada y los vínculos. También exportan los mapas de ejemplo a todos los formatos y comprueban el reparto en páginas, los dos ViewModels y que las dos ventanas se crean.
- Se revisaron a ojo el PNG, el PDF y una página impresa de `samples/ejemplo.tmm` y de los archivos de compatibilidad (con grupos, iconos y discontinuos): coinciden con el lienzo. La aplicación arranca con PDFsharp.
- Pendiente: que el responsable pruebe a mano la impresión en una impresora real, los vínculos del PDF en Acrobat y en Edge, y el SVG en un navegador y en Inkscape.

### Pendiente
- Los vínculos a otro nodo no se exportan en el SVG; en el PDF sí.
- «Incluir la fecha» de la impresión no se recuerda de una impresión a la siguiente.
- La vista previa dibuja todas las páginas a la vez: con escalas extremas (hasta 500 páginas) puede ir lenta.
- PDFsharp 6.2 no recibirá más versiones MIT: un fallo grave obligaría a corregir una copia propia o a cambiar de biblioteca.
- La opacidad de los grupos de dibujo no pasa al PDF (el lienzo no la usa hoy).

## Fase 15: funciones futuras preparadas, sin activar ✅

### Hecho (0.16.0)
- **Core**: plantillas de nodo (`SGMM.Core.Templates`).
  - `NodeTemplate`: atributos (`TemplateAttribute`) y una estructura de `TemplateNode` con desplazamiento, clase, estilo, cambios locales, tamaño, icono y notas.
  - El texto y las notas admiten marcadores `{clave}`.
  - El mapa las guarda (`MindMap.NodeTemplates`, `MapSnapshot`). Comandos que se pueden deshacer: `AddNodeTemplateCommand`, `RemoveNodeTemplateCommand` e `InsertNodeTemplateCommand`. Sin interfaz.
- **Persistence**: formato `.tmm` 1.6 ([tmm-1.6.xsd](formato/tmm-1.6.xsd)), con el elemento opcional `<nodeTemplates>` en `map.xml` (`TemplatesXml`) y `Migrator15To16`. Prueba de compatibilidad con un archivo 1.5 real escrito por SGMM 0.15.0.
- **App, bibliotecas de formas**:
  - `ShapeLibrary` lee archivos `.sgmmshapes` (JSON) y crea `PathShape`; `ShapeRegistry.RegisterLibrary` las añade al registro. Formato en [bibliotecas-de-formas.md](formato/bibliotecas-de-formas.md).
  - Biblioteca de prueba de diagrama de flujo (inicio/fin, proceso, decisión y entrada/salida) incluida como recurso. Se registra al arrancar si está activada Herramientas > Opciones > Experimental.
- **App, validación de acceso**:
  - `IAccessValidator`, `NoOpAccessValidator` y `AccessValidation`, en `Services/Access/`.
  - `App.OnStartup` solo valida si el interruptor `SGMM.AccessValidation.Enabled` de `SGMM.runtimeconfig.json` está activado (hoy, `false`).
- **Corrección**: con el tema oscuro, los desplegables de Exportar y de la vista previa de impresión, los botones del diálogo de atajos y el submenú Abrir reciente perdían el estilo del tema. Sus estilos no tenían `BasedOn`.

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| ADR de la validación de acceso numerado **0007** ([ADR 0007](adr/0007-validacion-acceso.md)) | El plan proponía 0004, que ya usa el de imágenes e iconos. |
| La validación se activa con un interruptor de `runtimeconfig.json`, no con una preferencia | Lo decide quien despliega SGMM, y el usuario no puede desactivarlo. Se lee con `AppContext`, sin paquetes. |
| Con la validación activada, un fallo del validador deniega el acceso | Si se decide validar, no se abre sin una respuesta afirmativa. Un modo sin conexión lo decidirá la implementación real. |
| Forma de validar sin decidir; recomendación provisional: Entra ID con MSAL | Reutiliza las cuentas de TYPSA, pero necesita dos paquetes MIT que habría que aprobar. La alternativa sin paquetes es un servicio interno con la identidad de Windows. |
| Las plantillas se guardan con el mapa, y al insertarlas se crean nodos corrientes | Es lo más sencillo y no cambia nada más del modelo. El mapa no recuerda qué nodos salieron de una plantilla. |
| Los nodos de plantilla se llaman `<templateNode>`, con `dx`/`dy` | No se confunden con los `<node>` del mapa, que el esquema exige con Id único, y la posición es relativa. |
| Formas de biblioteca definidas por datos (contorno en el cuadrado unidad y zona del texto) | Una biblioteca es un archivo de datos, sin código que ejecutar, y se dibuja, imprime y exporta como las formas integradas. Los arcos se deforman al estirar el nodo. |
| Una biblioteca no puede sustituir una forma ya registrada | Un archivo no puede cambiar las formas integradas. |
| La biblioteca de flujo es experimental y vale al reiniciar | La lista de formas del editor se construye al arrancar. |
| Versión 0.16.0 y formato 1.6 | Funcionalidad nueva y compatible: los archivos anteriores se siguen abriendo. |

### Verificación
- 0.16.0: `dotnet build` sin avisos y `dotnet test` con 1707 pruebas correctas (1618 en la 0.15.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- Comprobado a ojo:
  - un mapa con las cuatro formas de flujo, insertado desde una plantilla y exportado a PNG: las formas y la sombra salen bien, y el atributo se sustituye;
  - la ventana Exportar con el tema oscuro y el desplegable abierto.
- La aplicación arranca y abre `ejemplo.tmm`.

### Pendiente
- Interfaz para crear, editar e insertar plantillas de nodo. Los nodos insertados no pasan por la disposición automática.
- Cargar bibliotecas de formas desde archivos del usuario (por ejemplo, una carpeta en `%APPDATA%`); hoy solo se usa la incluida.
- Elegir la validación de acceso real y escribir su validador. El camino asíncrono del arranque (validación activada) solo está probado con pruebas automáticas.
- ~~Los textos secundarios usan el gris fijo de Windows, con poco contraste en el tema oscuro~~: resuelto en la fase 16.

## Fase 16: revisión general y versión 1.0 ✅

### Hecho (1.0.0)
- **Rendimiento** (mapa de 2.000 nodos, medido con [tools/rendimiento](../tools/rendimiento/Program.cs); medianas en un equipo de desarrollo, incluido el trabajo de WPF):

  | Operación | Antes | Después |
  |---|---|---|
  | Guardar / abrir el `.tmm` (115 KB) | 22 / 24 ms | igual |
  | Calcular la disposición de mapa mental | < 1 ms | igual |
  | Abrir en el lienzo (primer dibujo) | 270-290 ms | igual |
  | Seleccionar un nodo (también moverse con las flechas) | 40-60 ms | **1 ms** |
  | Añadir un hijo / deshacer | 65-85 / 30 ms | 45-65 / 9-27 ms |
  | Editar el texto (mapa mental) | 18-29 ms | 14 ms |
  | Seleccionar todo | 160-250 ms | igual (se redibujan los 2.000 nodos con resalte) |

  Causa: cada cambio de selección repasaba todos los nodos y volvía a dibujar los 2.000 conectores, que es lo más caro para WPF (unos 25 ms). `MapCanvas.SyncSelection` actualiza solo los nodos que ganan o pierden el resalte, y los conectores solo si cambia su selección. Al cambiar el mapa, los conectores ya no se dibujan dos veces.
- **Recuperación automática** (`RecoveryStore`, `RecoverySession`):
  - Copia del mapa con cambios sin guardar cada 5 minutos (1-120, o desactivada, en Herramientas > Opciones) en `%LOCALAPPDATA%\TYPSA\SGMM\Recuperacion\<sesión>\`.
  - Cada ejecución tiene su carpeta y un archivo de bloqueo abierto mientras dura; al cerrar bien se borra. Si queda huérfana, el siguiente arranque pregunta (Sí / No / Cancelar) y abre la copia con cambios sin guardar (`UndoRedoStack.MarkUnsaved`, nuevo en Core) y con su archivo original.
- **Ayuda > Acerca de** (`AboutWindow`, `LegalNotices`): versión, entorno, licencia de SGMM y avisos de PDFsharp, Tabler Icons y .NET con sus licencias completas, incrustados en el ejecutable.
- **Publicación** ([docs/publicacion.md](publicacion.md)): `build/publish.ps1` compila, prueba y publica `SGMM.exe` (win-x64, autocontenido, un solo archivo, unos 60 MB), con zip y huellas SHA-256. Comprobado: el ejecutable publicado arranca, se cierra con código 0 y ofrece la recuperación de una copia huérfana.
- **Accesibilidad**:
  - Ctrl+Mayús+C (Edición > Seleccionar los conectores del nodo) lleva a los conectores con el teclado (pendiente aplazado en la fase 8).
  - F6 pasa del lienzo al panel lateral y viceversa.
  - Contraste (WCAG AA, 4,5:1): los textos secundarios usan `TextFillColorSecondaryBrush` del tema Fluent (antes, el gris de Windows: 3,2:1 en el tema oscuro), y el error de Exportar y el aviso de Estilos, los pinceles de estado del tema.
- **Revisión del código**: 0 avisos; con IDE0051, IDE0052, IDE0059, IDE0060 e IDE0005 activados y una búsqueda de referencias con Roslyn se quitaron ocho miembros sin uso y nueve `using` sobrantes. Sin TODO, código comentado ni recursos huérfanos.
- **Manual de usuario**: [docs/manual.md](manual.md).

### Decisiones tomadas
| Decisión | Motivo |
|---|---|
| **Sin instalador**: se distribuye solo `SGMM.exe` (decisión del responsable, 2026-12-28) | Lo más sencillo y sin dependencias nuevas. La comparación con Inno Setup y MSIX queda en [docs/publicacion.md](publicacion.md) por si se retoma. |
| La validación de acceso se decide al publicar (`publish.ps1 -ValidacionDeAcceso`) | En un ejecutable de un solo archivo, `SGMM.runtimeconfig.json` va dentro de `SGMM.exe` y ya no se puede editar. Actualizado el [ADR 0007](adr/0007-validacion-acceso.md). |
| La copia de recuperación va en `%LOCALAPPDATA%` y no junto al mapa | No ensucia las carpetas de proyecto (a menudo compartidas) ni deja copias con datos en la red. |
| Una carpeta por ejecución, con un archivo de bloqueo | Varias ventanas de SGMM a la vez no se pisan las copias, y una copia solo se ofrece cuando su ejecución ya no existe. |
| La recuperación se ofrece antes de abrir el archivo pasado al arrancar | Si se recupera, el mapa recuperado no se pierde por abrir otro; el archivo se puede abrir después. |
| Se recupera la copia más reciente; las demás, en los arranques siguientes | SGMM abre un mapa por ventana. |
| Al cambiar la selección se redibuja solo lo que cambia | Es lo más frecuente (clic, flechas) y lo que más se notaba con mapas grandes. El resto ya va por debajo de 100 ms. |
| Las propiedades informativas de los comandos de Core sin uso (`NodeId`, `ConnectorIds`…) se conservan | Son API pública coherente con el resto de comandos y no estorban. |
| Versión **1.0.0** | Se completan todas las fases del plan. El formato `.tmm` sigue en la 1.6. |

### Verificación
- 1.0.0: `dotnet build` sin avisos y `dotnet test` con 1752 pruebas correctas (1707 en la 0.16.0). Cada commit de la fase compila y pasa sus pruebas por separado.
- `build/publish.ps1` genera `SGMM.exe`. El ejecutable publicado arranca, muestra la ventana, se cierra con código 0 y sin dejar copias, y con una copia huérfana muestra la pregunta de recuperación.

### Pendiente
- El lienzo no expone los nodos a los lectores de pantalla (no tiene `AutomationPeer`): un usuario ciego no puede leer el mapa. Hace falta un proveedor de automatización propio.
- Seleccionar todo y plegar o desplegar ramas grandes tardan entre 100 y 250 ms con 2.000 nodos: los conectores son un único dibujo. Separarlos en capas (estáticos y en movimiento) aceleraría también el arrastre y la animación.
- Firmar `SGMM.exe` con un certificado de TYPSA para evitar el aviso de SmartScreen.
- Dos nombres para lo mismo: Formato > Clase de nodo > «Texto simple» y el tipo predeterminado «Texto plano».
- El tema claro u oscuro se guarda con el mapa: abrir el mapa de otra persona cambia el tema de toda la interfaz. Valorar si debe ser una preferencia del usuario.
- Siguen los pendientes de fases anteriores: interfaz de las plantillas de nodo, bibliotecas de formas desde archivos del usuario, validación de acceso real, los de imágenes, vínculos, impresión y disposición.
- Pruebas a mano del responsable (véase el resumen de la fase).

## Próximas fases
- El plan de `interaccion_con_claude.md` termina en la fase 16. Lo siguiente sale de la lista de pendientes.
