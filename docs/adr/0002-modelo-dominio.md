# ADR 0002: Modelo de dominio

- **Estado:** Aceptada
- **Fecha:** 2026-12-22
- **Decisores:** equipo de desarrollo de SGMM (TYPSA)

## Contexto

SGMM necesita un modelo de dominio en `SGMM.Core` que represente un mapa mental: nodos en árbol con un nodo central, conectores, grupos, elementos sueltos en el lienzo y una biblioteca de estilos. El modelo debe:

1. No depender de WPF ni de ninguna otra capa (CLAUDE.md, §1).
2. Cambiar solo mediante comandos que se pueden deshacer (CLAUDE.md, §3).
3. Mantener sus reglas de negocio sin depender de quien lo use.
4. Admitir en el futuro **nodos personalizados** (plantillas que generan una estructura de nodos) y **bibliotecas de formas** (diagrama de flujo, imagen y especializadas) sin rehacer lo existente.

## Decisión

### Estructura

| Espacio de nombres | Contenido |
|---|---|
| `SGMM.Core.Geometry` | `Point2D`, `Size2D` y `Rect2D`. Son propios, para no depender de los tipos de WPF. |
| `SGMM.Core.Model` | `MindMap`, `Node`, `Connector`, `Group`, `FreeElement` (`FreeIcon`, `FreeImage`), `MapMetadata` y los valores `NodeSize`, `LinkRef`, `IconRef`, `ImageRef` y `NodeRemoval`. |
| `SGMM.Core.Styles` | `StyleLibrary`, `NodeType`, `ConnectorType`, `GroupType`, `GeneralSettings`, `ColorRgba`, `ShapeRef` y `BuiltInStyleIds`. |

### `MindMap` es la raíz del agregado

Toda la estructura se consulta y se modifica a través de `MindMap`, que mantiene estas invariantes:

- Hay **un único nodo central** (`Root`), creado en `MindMap.Create`. Es el único nodo con `ParentId` nulo y **no se puede borrar** ni colgar de otro nodo.
- Los nodos forman un **árbol**. `Reparent` rechaza el propio nodo y sus descendientes como nuevo padre, así que nunca se crean ciclos. `CanReparent` permite consultarlo antes, por ejemplo para pintar el arrastre.
- El orden de los hijos es significativo, porque lo usará la disposición automática. `MindMap` guarda internamente la lista ordenada de hijos de cada nodo. `Node.ParentId` es la vista desde el hijo.
- **Cada nodo que no es el central tiene exactamente un conector jerárquico** (`IsHierarchical = true`) desde su padre. Lo crea `AddChild` y lo actualiza `Reparent`. Existe como objeto para poder guardar el estilo, la etiqueta y los puntos de control del enlace padre-hijo.
- Los conectores solo unen nodos que existen. Los **grupos nunca están vacíos**.
- **Borrado en cascada:** `RemoveNode` borra el subárbol completo, todos los conectores que tocan cualquiera de esos nodos (jerárquicos y libres) y los grupos que se quedan sin miembros. Los grupos que conservan algún miembro solo pierden los borrados. Devuelve un `NodeRemoval` con todo lo que ha salido del mapa: el futuro comando de borrado lo usará para deshacer.
- Los enlaces (`LinkRef`) de tipo `Node` son **referencias débiles**: si el nodo de destino se borra, el enlace queda roto (como un hipervínculo), no se borra.

### Las modificaciones son `internal`

Las consultas (`GetChildren`, `GetDescendants`, `GetPathToRoot`, `GetDepth`, `IsDescendantOf`, `CanReparent`…) son públicas. Las operaciones que modifican (`AddChild`, `AddConnector`, `AddGroup`, `AddFreeElement`, `RemoveNode`, `Reparent`) y los *setters* de las entidades son `internal`. Así, la regla 3 de CLAUDE.md la impone el compilador: la interfaz, Layout y Persistence **no pueden** modificar el modelo sin pasar por un comando de Core. Las pruebas acceden con `InternalsVisibleTo`.

### Identificadores

- Las entidades (mapa, nodo, conector, grupo y elemento libre) usan `Guid`.
- Los tipos visuales, las bibliotecas, las formas y los iconos usan **claves de texto** (`"nodo.estandar"`, `ShapeRef("basicas", "elipse")`). Son legibles en el archivo, estables entre versiones y permiten que bibliotecas distintas convivan sin coordinar `Guid`.

### Estilos por referencia

Los nodos, conectores y grupos guardan solo el Id de su tipo (`NodeTypeId`…), y el mapa guarda el Id de su `StyleLibrary`. Cambiar un tipo cambia todos los elementos que lo usan, y varios mapas pueden compartir la biblioteca corporativa. `StyleLibrary.CreateDefault()` contiene todos los tipos de `BuiltInStyleIds`, que son los que asigna el modelo por defecto. Por ahora los tipos son solo datos (`record` inmutables).

## Puntos de extensión (no implementados)

### Bibliotecas de formas

- **`ShapeRef(LibraryId, ShapeId)`** es la forma de cualquier `NodeType` o `GroupType`. Hoy solo existe la biblioteca integrada `"basicas"` (rectángulo, rectángulo redondeado, elipse, cápsula y ninguna). Una biblioteca de diagrama de flujo aportará, por ejemplo, `ShapeRef("flujo", "decision")`, sin cambiar el modelo.
- Se definirá una abstracción `ShapeLibrary` (Id, nombre y formas con su geometría normalizada en coordenadas 0..1, sus puntos de anclaje para conectores y el área de texto) en Core. La App la traducirá a `Geometry` de WPF. Las bibliotecas de imagen describirán una forma como una referencia a un recurso gráfico en lugar de una geometría.
- Una forma suelta en el lienzo, que no pertenece al árbol, será un nuevo derivado de **`FreeElement`** (`FreeShape`). `FreeElement` es abstracta y solo Core puede derivar de ella (constructor `private protected`), así que la lista de derivados está controlada y Persistence podrá serializarla con un discriminador de tipo.
- Si un diagrama necesita nodos con forma que sí participen en el árbol (con conector jerárquico), se añadirá un valor a **`NodeKind`**. Por eso los valores del enum tienen número explícito y los lectores de archivos deberán tolerar valores desconocidos.

### Nodos personalizados (plantillas)

- Una plantilla (`NodeTemplate`) será **datos**: un subárbol de prototipos (texto, clase, tipo visual, tamaño, iconos, enlaces y posiciones relativas) con un Id y una versión. No será un tipo especial de nodo.
- **Instanciar una plantilla** creará nodos normales con un comando compuesto (un único paso de deshacer) que llamará a `AddChild` para cada prototipo. El resultado es un subárbol corriente: se puede editar, mover y borrar con las reglas de siempre, y `RemoveNode` lo borra entero en cascada.
- Si hace falta saber de qué plantilla procede un subárbol (para actualizarlo o para mostrar un distintivo), se añadirá a `Node` una propiedad opcional `TemplateOrigin(TemplateId, Version, InstanceId)`. Es aditiva y compatible con los archivos existentes.
- Las plantillas vivirán en bibliotecas con la misma filosofía que `StyleLibrary`: referencia por Id y claves de texto.

### Otros

- `Node.Notes` existe pero no se usa todavía.
- Cuando se implemente Persistence, hará falta una vía pública para reconstruir un mapa leído de un archivo, validando las invariantes (por ejemplo, una fábrica `MindMap.Restore(...)` o un constructor de mapas en Core). No se expondrán los *setters*.

## Alternativas consideradas

- **Solo `ParentId`, sin conectores jerárquicos como objetos:** es más simple, pero no hay dónde guardar el estilo, la etiqueta ni los puntos de control de cada enlace padre-hijo. Se descarta.
- **Entidades con *setters* públicos:** es más cómodo, pero permite saltarse la pila de deshacer desde la interfaz. Se descarta en favor de modificaciones `internal`.
- **Identificadores fuertemente tipados (`NodeId`, `GroupId`…):** evitan mezclar Ids, pero añaden mucho código repetitivo. Se pospone. Se puede introducir más adelante sin cambiar el formato de archivo.
- **Estilos copiados en cada nodo:** son independientes, pero cambiar un estilo obliga a recorrer todo el mapa y no se puede compartir una biblioteca corporativa. Se descarta.

## Consecuencias

- **Positivas:** las reglas de negocio están en un solo sitio y probadas. Es imposible modificar el modelo desde fuera de Core sin comandos. Se pueden añadir formas y plantillas sin cambios incompatibles.
- **Negativas:** hasta que existan los comandos, la App no puede modificar el mapa. `Nodes` no garantiza ningún orden: el orden significativo es el de `GetChildren`.
- **Siguiente paso:** comandos de dominio (`AddChildCommand`, `RemoveNodeCommand`, `ReparentCommand`, `CompositeCommand`…) y la pila de deshacer y rehacer, usando estas operaciones internas.
