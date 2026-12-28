# ADR 0002: Modelo de dominio

- **Estado:** Aceptada (revisada)
- **Fecha:** 2026-12-22
- **Decisores:** responsable del proyecto y equipo de desarrollo de SGMM (TYPSA)

## Historial

| Fecha | Cambio |
|---|---|
| 2026-12-22 | Versión inicial, publicada en 0.1.0. |
| 2026-12-22 | Revisión tras las decisiones del responsable del proyecto: aplicación sencilla. Se eliminan los elementos sueltos (iconos e imágenes en el lienzo), las imágenes en nodos, las bibliotecas de formas y la biblioteca de estilos compartida. Se añaden una paleta de estilos propia de cada mapa y los cambios locales de estilo en nodos y conectores. Los enlaces a un nodo borrado se borran. Los grupos solo contienen nodos. |
| 2026-12-26 | Fase 7 (tipos de nodo): la forma de un tipo deja de ser una lista cerrada (`ShapeKind`) y pasa a ser un identificador abierto (`ShapeIds`), para poder añadir más adelante bibliotecas de formas sin tocar el modelo ni el formato. Los tipos de nodo amplían sus propiedades y aparece el tipo integrado «Principal». |
| 2026-12-26 | Fase 10 (grupos y texto plano): se revisa la decisión 1. El mapa admite **nodos libres**, sin padre ni rama, además del central. Un nodo solo pertenece a un grupo, y los grupos tienen título. |
| 2026-12-28 | Fase 15 (funciones futuras): el mapa guarda **plantillas de nodo** (`NodeTemplate`, espacio de nombres `SGMM.Core.Templates`): una estructura de nodos con atributos que se replica al insertarla, con `InsertNodeTemplateCommand`. Al insertarla se crean nodos corrientes, que no recuerdan su plantilla. Sin interfaz todavía. |

## Contexto

SGMM necesita un modelo de dominio en `SGMM.Core` que represente un mapa mental: nodos en árbol con un nodo central, conectores, grupos y los estilos con los que se dibujan. El modelo debe:

1. No depender de WPF ni de ninguna otra capa (CLAUDE.md, §1).
2. Cambiar solo mediante comandos que se pueden deshacer (CLAUDE.md, §3).
3. Mantener sus reglas de negocio sin depender de quien lo use.
4. Ser **sencillo**: SGMM es una herramienta de mapas mentales, no de diagramas de flujo.

## Decisiones de alcance

Las tomó el responsable del proyecto:

1. **Nodos libres, sin otros elementos sueltos.** Además del árbol del nodo central, el mapa puede tener nodos libres: no cuelgan de nadie, no tienen rama y se colocan en cualquier sitio del lienzo (por ejemplo, un texto plano). Un nodo libre puede tener hijos y se puede enlazar a otro nodo; un nodo con padre se puede desenlazar y pasa a ser libre. No hay iconos ni imágenes sueltos. Todo lo que se ve es un nodo, un conector o un grupo. (Revisado el 2026-12-26, fase 10: antes no había nodos flotantes.)
2. **Sin imágenes.** Un nodo puede llevar **un icono** que le da significado (prioridad, estado, aviso…), pero no imágenes.
3. **Sin diagramas de flujo, de momento.** Los conectores solo unen nodos. La forma de un tipo de nodo es un identificador abierto (`ShapeIds`): Core solo conoce las formas integradas (rectángulo, rectángulo redondeado, elipse, círculo, hexágono, rombo, paralelogramo, cápsula, subrayado y sin borde) y valida la sintaxis del identificador. Cómo se dibuja cada forma lo decide la aplicación con su registro de formas (`IShapeRenderer` y `ShapeRegistry` en `SGMM.App`), de modo que una biblioteca de formas futura (diagrama de flujo, imágenes) se añade registrando formas nuevas, sin cambiar el modelo ni el formato. (Revisado el 2026-12-26: antes era una lista cerrada, `ShapeKind`.)
4. **Estilos por mapa.** Cada mapa tiene su propia paleta de estilos y viaja con ella. No hay bibliotecas de estilos compartidas ni centralizadas.
5. **Estilo de paleta más cambios locales.** Cada nodo usa un estilo de la paleta y puede sobrescribir localmente cualquiera de sus propiedades.
6. **Las ramas tienen estilo propio.** El conector padre-hijo (rama) usa un estilo de conector de la paleta, independiente del estilo de los nodos que une, y también admite cambios locales.
7. **Las plantillas pertenecen al mapa** (véase *Plantillas*).
8. **Regla estricta:** el modelo solo se modifica desde Core.

## Decisión

### Estructura

| Espacio de nombres | Contenido |
|---|---|
| `SGMM.Core.Geometry` | `Point2D`, `Size2D` y `Rect2D`. Son propios, para no depender de los tipos de WPF. |
| `SGMM.Core.Model` | `MindMap`, `Node`, `Connector`, `Group`, `MapMetadata`, y los valores `NodeKind`, `NodeSize`, `LinkRef`, `IconRef`, `NodeRemoval` y `RemovedLink`. |
| `SGMM.Core.Styles` | `StylePalette`, `NodeType` y `NodeStyleOverride`, `ConnectorType` y `ConnectorStyleOverride`, `GroupType`, `GeneralSettings`, `ShapeIds`, `ColorRgba` y `BuiltInStyleIds`. |
| `SGMM.Core.Templates` | `NodeTemplate`, `TemplateNode` y `TemplateAttribute`: plantillas de nodo que se guardan con el mapa (`MindMap.NodeTemplates`) y se insertan con `InsertNodeTemplateCommand`. |

### `MindMap` es la raíz del agregado

Toda la estructura se consulta y se modifica a través de `MindMap`, que mantiene estas invariantes:

- **Un único nodo central** (`Root`, con `IsRoot`), creado en `MindMap.Create`. **No se puede borrar** y no se puede colgar de otro nodo.
- **Nodos libres.** Los nodos sin padre que no son el central (`IsFloating`) están en `FloatingNodes`, en orden. Se crean con `AddFloatingNode` (comando `AddFloatingNodeCommand`), se enlazan a un padre con `AttachFloating` (comando `ReparentNodeCommand`, que crea la rama) y un nodo con padre pasa a ser libre con `Detach` (comando `DetachNodesCommand`, que quita la rama). Los nodos forman así un bosque: todo nodo llega al central o a un nodo libre.
- **Árbol sin ciclos.** `Reparent` rechaza como nuevo padre el propio nodo y sus descendientes. `CanReparent` permite consultarlo antes, por ejemplo para pintar el arrastre.
- **Orden de los hijos.** Es significativo, porque lo usará la disposición automática. `MindMap` guarda internamente la lista ordenada de hijos de cada nodo. `Node.ParentId` es la vista desde el hijo.
- **Una rama por nodo con padre.** Cada nodo que tiene padre tiene exactamente un conector jerárquico (`IsHierarchical = true`), que va de su padre a él. Lo crea `AddChild` y lo actualiza `Reparent`. Existe como objeto para guardar el estilo, los cambios locales, la etiqueta y los puntos de control de esa rama.
- **Conectores y grupos solo de nodos.** Los conectores solo unen nodos que existen. Los grupos solo contienen nodos y **nunca están vacíos**. Un nodo pertenece como mucho a un grupo: al agrupar nodos que ya están en un grupo, ese grupo se funde en el nuevo (`GroupNodesCommand`).
- **Enlaces a nodos siempre válidos.** Un `LinkRef` de clase `Node` siempre apunta a un nodo que existe. Al borrar un nodo, se borran los enlaces de otros nodos que apuntaban a él. Los enlaces externos (URL, archivo u otro mapa) no se comprueban.
- **Estilos en la paleta.** Todo estilo al que se refiere un nodo, conector o grupo existe en la paleta del mapa. `AddChild`, `AddConnector` y `AddGroup` lo comprueban.

**Borrado en cascada.** `RemoveNode` borra:

- el subárbol completo;
- todos los conectores que tocan cualquiera de esos nodos;
- los enlaces de los nodos restantes que apuntaban a nodos borrados;
- los grupos que se quedan sin miembros.

Los grupos que conservan algún miembro solo pierden los borrados. Devuelve un `NodeRemoval` con todo lo que ha salido del mapa (incluida la posición de cada enlace borrado): el comando de borrado (`DeleteNodesCommand`, desde la fase 5) lo usa para deshacer con `MindMap.RestoreRemoval`. Para dejar el mapa idéntico, `NodeRemoval` guarda también, en propiedades internas, la posición original de cada conector y grupo, y los miembros que tenía cada grupo afectado.

### Las modificaciones son `internal`

Las consultas (`GetChildren`, `GetDescendants`, `GetPathToRoot`, `GetDepth`, `IsDescendantOf`, `CanReparent`, `GetEffectiveStyle`…) son públicas. Las operaciones que modifican (`AddChild`, `AddConnector`, `AddGroup`, `AddLink`, `RemoveNode`, `Reparent` y las de `StylePalette`) y los *setters* de las entidades son `internal`. Así, la regla 3 de CLAUDE.md la impone el compilador: la interfaz, Layout y Persistence **no pueden** modificar el modelo sin pasar por un comando de Core. Las pruebas acceden con `InternalsVisibleTo`.

### Reconstrucción: `MapSnapshot`, `ToSnapshot` y `Restore`

Persistence necesita crear un mapa completo a partir de un archivo sin acceder a los *setters*. Para eso Core ofrece una descripción inmutable del mapa (`MapSnapshot`, con `NodeSnapshot`, `BranchSnapshot`, `ConnectorSnapshot` y `GroupSnapshot`):

- `MindMap.ToSnapshot()` describe un mapa existente.
- `MindMap.Restore(snapshot, repairs)` crea un mapa **nuevo** y comprueba todas las invariantes. No modifica ningún mapa existente, así que no es un comando ni pasa por la pila de deshacer.
- Los nodos de la descripción están **anidados** (cada uno lleva sus hijos y su rama), de modo que la jerarquía no puede tener ciclos ni nodos huérfanos.
- **Modo estricto** (`repairs` nulo): cualquier incoherencia lanza `ArgumentException`. **Modo tolerante**: corrige lo que puede (estilos que no están en la paleta, Ids repetidos, ramas que faltan, enlaces, conexiones y miembros de grupo que apuntan a nodos que no existen…) y describe cada corrección en `repairs`. La lectura de archivos usa el modo tolerante y muestra las correcciones como avisos.
- Los recorridos son iterativos: admite árboles de cualquier profundidad.

### Estilos: paleta del mapa y cambios locales

```
StylePalette (una por mapa)               Elemento
├─ NodeTypes       ◄── NodeTypeId ─────── Node      + StyleOverride (NodeStyleOverride?)
├─ ConnectorTypes  ◄── ConnectorTypeId ── Connector + StyleOverride (ConnectorStyleOverride?)
└─ GroupTypes      ◄── GroupTypeId ────── Group
MindMap.Settings: GeneralSettings (fondo, cuadrícula y tema de menús)
```

- **La paleta es del mapa.** Un mapa nuevo recibe la paleta inicial, con los estilos de `BuiltInStyleIds`, que siempre existen. El usuario puede añadir estilos o modificarlos; cambiar un estilo afecta a todos los elementos que lo usan.
- **Cambios locales.** Un `NodeStyleOverride` o `ConnectorStyleOverride` tiene todas sus propiedades opcionales: las que tienen valor sustituyen a las del estilo y las nulas se heredan. El estilo con el que se dibuja un elemento lo da `MindMap.GetEffectiveStyle(...)`, que combina el estilo de la paleta con los cambios locales.
- **Ramas independientes de los nodos.** El estilo de una rama no depende del estilo de los nodos que une.
- **Grupos sin cambios locales.** No los pidió el responsable del proyecto. Se pueden añadir igual que en nodos y conectores si hacen falta.

### Identificadores

- Las entidades (mapa, nodo, conector y grupo) usan `Guid`.
- Los estilos de la paleta y los iconos usan **claves de texto** (`"nodo.estandar"`, `"prioridad.alta"`). Son legibles en el archivo y estables entre versiones.

## Plantillas (no implementadas)

- Una plantilla es **datos**: un subárbol de prototipos (texto, clase, estilo, cambios locales, tamaño, icono y posiciones relativas) con un Id y un nombre. No es un tipo especial de nodo.
- **Pertenece a un mapa y viaja con él.** Persistence decidirá si se guarda dentro del archivo del mapa o en un archivo que lo acompaña. Es un detalle interno que el usuario no ve. No se prevé compartir ni centralizar plantillas.
- Como la plantilla y el mapa comparten la paleta, los estilos que usa la plantilla siempre existen.
- **Usar una plantilla** crea nodos normales con un comando compuesto (un único paso de deshacer) que llama a `AddChild` por cada prototipo. El resultado es un subárbol corriente: se edita, se mueve y se borra con las reglas de siempre. Los nodos creados no quedan vinculados a la plantilla.

## Pendiente

- Comandos de dominio y pila de deshacer y rehacer (fase 5 del plan).
- Borrar estilos de la paleta: se hará como comando, que deberá impedir borrar un estilo de `BuiltInStyleIds` o uno en uso (o reasignar sus elementos).
- `Node.Notes` existe pero no se usa todavía.

## Alternativas consideradas

- **Solo `ParentId`, sin ramas como objetos:** es más simple, pero no hay dónde guardar el estilo, los cambios locales, la etiqueta ni los puntos de control de cada rama. Se descarta, porque el responsable quiere ramas con estilo propio.
- **Biblioteca de estilos compartida entre mapas:** permite un estilo corporativo común, pero hace que un mapa dependa de algo externo para verse bien. Se descarta por decisión del responsable: cada mapa lleva su paleta.
- **Estilos copiados por completo en cada nodo:** sin paleta, cambiar el aspecto de todos los nodos de un tipo obliga a tocarlos uno a uno. Se descarta en favor de paleta más cambios locales.
- **Enlaces a nodos que quedan rotos:** se conservan para avisar al usuario, pero dejan referencias inválidas en el modelo. Se descarta: se borran, y deshacer el borrado los recupera.
- **Entidades con *setters* públicos:** es más cómodo, pero permite saltarse la pila de deshacer desde la interfaz. Se descarta.
- **Identificadores fuertemente tipados (`NodeId`, `GroupId`…):** se pospone. Se pueden introducir sin cambiar el formato de archivo.

## Consecuencias

- **Positivas:** el modelo es pequeño y está cerrado a lo que necesita un mapa mental. Las reglas de negocio están en un solo sitio y probadas. Cada mapa es autocontenido, con sus estilos y en el futuro sus plantillas. Es imposible modificar el modelo desde fuera de Core sin comandos.
- **Negativas:** hasta que existan los comandos, la App no puede modificar el mapa. No hay estilo corporativo compartido: si se quiere uno, habrá que partir de un mapa o de una paleta inicial común. `Nodes` no garantiza ningún orden: el orden significativo es el de `GetChildren`.
