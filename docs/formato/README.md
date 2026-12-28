# Formato de archivo `.tmm` (TYPSA Mind Map)

Versión del formato: **1.6** · Esquema: [tmm-1.6.xsd](tmm-1.6.xsd) (los de la 1.0 a la 1.5, [tmm-1.0.xsd](tmm-1.0.xsd), [tmm-1.1.xsd](tmm-1.1.xsd), [tmm-1.2.xsd](tmm-1.2.xsd), [tmm-1.3.xsd](tmm-1.3.xsd), [tmm-1.4.xsd](tmm-1.4.xsd) y [tmm-1.5.xsd](tmm-1.5.xsd), se conservan como referencia) · Implementación: `src/SGMM.Persistence`

Las bibliotecas de estilos (`.tmmstyle`) se describen al final, en [Bibliotecas de estilos](#bibliotecas-de-estilos-tmmstyle). Las bibliotecas de formas (`.sgmmshapes`), que no forman parte del mapa, se describen en [bibliotecas-de-formas.md](bibliotecas-de-formas.md).

Un archivo `.tmm` es un **paquete ZIP** con partes XML legibles y, si las hay, imágenes incrustadas. Se puede abrir con cualquier programa de ZIP para inspeccionarlo o recuperar su contenido a mano.

## Contenido del paquete

| Entrada | Obligatoria | Contenido |
|---|---|---|
| `manifest.xml` | Sí | Versión del formato y aplicación que guardó el archivo. |
| `map.xml` | Sí | Título, metadatos, árbol de nodos, nodos libres, conexiones libres, grupos y plantillas de nodo. |
| `styles.xml` | No (*) | Paleta de estilos del mapa (tipos de nodo, conector y grupo) y ajustes generales. |
| `assets/…` | No | Adjuntos binarios (imágenes de los nodos y copia de los iconos usados), uno por entrada. |

(*) SGMM siempre la escribe. Si falta al leer, se usa la paleta predeterminada y se avisa.

Reglas comunes de las partes XML:

- Codificación UTF-8 sin BOM, con sangría de dos espacios y saltos de línea `\n`.
- Espacio de nombres propio: **`urn:typsa:sgmm:tmm`** (elementos cualificados; atributos sin espacio de nombres).
- El elemento raíz lleva el atributo **`schemaVersion="1.6"`**.
- Números con punto decimal (`xs:double`: `12.5`, `-0`, `1E-300`, `NaN`, `INF`), booleanos `true`/`false`, fechas ISO 8601 con zona (`xs:dateTime`) e identificadores GUID con guiones en minúsculas.
- Colores **`#RRGGBBAA`** en hexadecimal (AA es la opacidad; `FF` = opaco). Al leer también se admite `#RRGGBB`.
- Los nombres de las enumeraciones son fijos en el formato (`roundedRectangle`, `dashed`…) y no dependen del nombre de los valores en C#.
- Los retornos de carro de los textos se escriben como `&#xD;` y los saltos de línea de los atributos como `&#xA;`, para que se conserven exactamente.
- Los caracteres que XML 1.0 no admite (caracteres de control distintos del tabulador y los saltos de línea) se quitan al guardar.

## `manifest.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<manifest schemaVersion="1.6" xmlns="urn:typsa:sgmm:tmm">
  <format version="1.6" />
  <application name="SGMM" version="0.7.0" />
</manifest>
```

- `format/@version`: versión del **formato** (`MAYOR.MENOR`). Es la que decide si el archivo se puede abrir (véase *Versiones*).
- `application`: nombre y versión de SGMM que guardó el archivo. Es informativa.

## `map.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<map schemaVersion="1.6" id="408a6a2c-b261-4661-aff1-fade34b189c6" xmlns="urn:typsa:sgmm:tmm">
  <title>Proyecto</title>
  <metadata author="J. Pérez" created="2026-12-23T09:00:00+01:00" modified="2026-12-23T11:45:00+01:00" />
  <layout kind="mindMap" horizontalSpacing="50" verticalSpacing="25" />
  <node id="12061150-…" kind="standard" type="nodo.central" x="300" y="300">
    <text>Proyecto</text>
    <node id="1b80b7c1-…" kind="standard" type="nodo.principal" x="560" y="180">
      <text>Alcance</text>
      <links>
        <link kind="file" target="\\servidor\proyectos\alcance.docx" label="Documento de alcance" />
      </links>
      <branch id="74772a17-…" type="conector.rama" />
    </node>
    <node id="b1f07c5b-…" kind="standard" type="nodo.principal" x="560" y="420" layout="orgChart">
      <text>Riesgos</text>
      <icon key="aviso" />
      <style fill="#FFE6E6FF" bold="true" />
      <branch id="4a68d07a-…" type="conector.rama" />
    </node>
  </node>
  <floatingNodes>
    <node id="5e0c2d4f-…" kind="plainText" type="nodo.texto" x="80" y="520">
      <text>Pendiente de confirmar con el cliente</text>
    </node>
  </floatingNodes>
  <connectors>
    <connector id="7bd876e7-…" source="b1f07c5b-…" target="1b80b7c1-…" type="conector.libre" label="afecta a" />
  </connectors>
  <groups>
    <group id="ace57a0a-…" type="grupo.predeterminado" title="Fase 1">
      <member node="1b80b7c1-…" />
      <member node="b1f07c5b-…" />
    </group>
  </groups>
</map>
```

`<metadata>`: autor, fecha de creación y fecha de la última vez que se guardó (`modified`), en ISO 8601 con zona horaria. `TmmFile.Save` escribe en `modified` la hora del momento de guardar; el mapa en memoria no cambia (véase *Guardado seguro*).

### Árbol de nodos

El primer `<node>` dentro de `<map>` es el **nodo central**. Los hijos de cada nodo son sus elementos `<node>` anidados, **en orden**. Al estar anidado, el árbol no puede tener ciclos.

Desde la 1.3, `<floatingNodes>` (opcional, después del nodo central) contiene los **nodos libres**: nodos que no cuelgan de ningún otro, colocados donde se quiera en el lienzo (por ejemplo, un texto plano). Cada uno es un `<node>` con los mismos atributos y elementos que los demás, **sin `<branch>`**, y puede tener hijos anidados (que sí llevan rama). Un nodo libre con `<branch>` se lee sin ella y con un aviso.

Atributos de `<node>`:

| Atributo | Obligatorio | Significado |
|---|---|---|
| `id` | Sí | GUID del nodo. |
| `kind` | Sí | `standard` (con forma) o `plainText` (solo texto). |
| `type` | Sí | Id del estilo de nodo en la paleta (`styles.xml`). |
| `x`, `y` | Sí | Posición de la esquina superior izquierda en el lienzo. |
| `width`, `height` | No | Tamaño fijo (los dos, mayores que cero). Si no están, el tamaño es automático. |
| `collapsed` | No | `true` si los descendientes están plegados. Por defecto, `false`. |
| `layout` | No | Desde la 1.4: disposición propia de los descendientes del nodo (véase *Disposición*). Si falta, siguen la de su padre. El nodo central no la lleva. |

Elementos de `<node>`, en este orden:

| Elemento | Veces | Contenido |
|---|---|---|
| `<text>` | 1 | Texto del nodo (puede estar vacío; se conservan los espacios). |
| `<notes>` | 0–1 | Notas. |
| `<icon key="…" …/>` | 0–1 | Icono asociado (véase *Imágenes e iconos*). |
| `<image asset="…" …/>` | 0–1 | Desde la 1.5: imagen del nodo (véase *Imágenes e iconos*). |
| `<style …/>` | 0–1 | Cambios locales sobre su estilo: solo los atributos que cambian (los mismos que `nodeType`, salvo `id` y `name`). Un `<style/>` vacío es un cambio local sin propiedades. |
| `<links>` | 0–1 | Enlaces: `<link kind="url\|file\|node\|map" target="…" label="…"/>`. Con `kind="node"`, `target` es el GUID de otro nodo del mapa. |
| `<branch>` | 0–1 | Rama que une el nodo con su padre (obligatoria en todos salvo en el central y en los nodos libres). |
| `<node>` | 0–n | Hijos. |

### Imágenes e iconos

Desde la 1.5, un nodo puede mostrar una imagen y un icono además del texto. Un nodo «imagen» o «icono» es un nodo de texto simple con el texto vacío; uno libre en el lienzo, un nodo libre.

`<icon key="…" color="…" size="…" placement="…"/>`:

| Atributo | Obligatorio | Significado |
|---|---|---|
| `key` | Sí | Clave del icono: `biblioteca:nombre` (por ejemplo, `tabler:home`). Las claves sin `:` de versiones anteriores se conservan. |
| `color` | No | Color propio del icono. Si falta, se dibuja con el color del texto del nodo. |
| `size` | No | Lado del icono, de 8 a 512 (por defecto, 20). Fuera de rango se acota con un aviso. |
| `placement` | No | Posición respecto al texto: `left` (por defecto), `right`, `top` o `bottom`. |

`<image asset="…" naturalWidth="…" naturalHeight="…" width="…" height="…"/>` (después de `<icon>`):

| Atributo | Obligatorio | Significado |
|---|---|---|
| `asset` | Sí | Nombre del adjunto, relativo a `assets/` (por ejemplo, `images/3f2a9c0d1e4b5a6c.png`). Un nombre no válido descarta la imagen con un aviso; si el adjunto falta, se conserva la referencia, se avisa y se dibuja un hueco. |
| `naturalWidth`, `naturalHeight` | Sí | Tamaño original de la imagen (píxeles; en SVG, unidades del lienzo). |
| `width`, `height` | Sí | Tamaño con el que se dibuja (de 8 a 4000 por lado). Siguen la proporción natural: si no, se corrige el alto con un aviso. Si falta uno, se calcula con el otro. |

La imagen se dibuja encima y, debajo, el texto con el icono. SGMM guarda las imágenes en `assets/images/` con los 16 primeros caracteres de su huella SHA-256 como nombre (una imagen repetida se guarda una vez) y descarta al guardar las que ya no usa ningún nodo. Formatos: PNG, JPG, BMP, GIF (se ve el primer fotograma) y SVG básico.

De cada icono usado se guarda una copia en `assets/icons/<biblioteca>/<nombre>.svg` (trazados `path` en una caja de 24 × 24, con `currentColor`), para que el mapa se vea igual en un equipo que no tenga ese icono. El lector la usa solo si el catálogo de iconos de la aplicación no tiene la clave.

### Disposición

Desde la 1.4, `<layout kind="…" horizontalSpacing="…" verticalSpacing="…"/>` (obligatorio en lo que escribe SGMM, después de `<metadata>`) guarda la disposición automática del mapa y la separación mínima entre nodos, en unidades lógicas (entre 0 y 500):

| `kind` | Disposición |
|---|---|
| `free` | Libre: nada se recoloca solo. |
| `mindMap` | Mapa mental: ramas a izquierda y derecha del central. |
| `verticalTree` | Árbol vertical: cada hijo debajo de su padre. |
| `horizontalTree` | Árbol horizontal: los hijos a un lado, hacia fuera del central. |
| `orgChart` | Organigrama: de arriba abajo, con los niveles alineados. |
| `fishbone` | Espina de pez (diagrama de Ishikawa). |
| `radial` | Burbujas o radial: círculos concéntricos alrededor del padre. |

El atributo `layout` de `<node>` (con los mismos valores) da a una rama su propia disposición, que siguen todos sus descendientes salvo los que tengan otra. Sin `<layout>` (archivos anteriores a la 1.4), la disposición es `free` con las separaciones predeterminadas (50 y 25). Una disposición desconocida se lee como `free` (en el mapa) o se descarta (en un nodo), y una separación fuera de rango se acota; las dos cosas, con un aviso. Las posiciones `x` e `y` de los nodos siguen siendo las que valen: la disposición solo indica cómo las recalcula la aplicación al editar.

### Ramas y conexiones libres

- **Rama** (`<branch>`, dentro del nodo hijo): `id`, `type` (estilo de conector) y `label` opcional. El origen y el destino se deducen del anidamiento.
- **Conexión libre** (`<connectors>/<connector>`): `id`, `source`, `target`, `type` y `label` opcional.
- Las dos admiten `<style …/>` con cambios locales (cualquier atributo de `<connectorType>` salvo `id` y `name`) y `<controlPoints>` con elementos `<point x="…" y="…"/>`.
- Los puntos de control están en coordenadas del lienzo y su significado depende del trazado: en `straight`, puntos de paso; en `curved`, los puntos de control de la curva de Bézier (uno = cuadrática, dos = cúbica); en `orthogonal` y `orgChart`, el primero fija la posición del tramo central. Sin puntos de control, el recorrido es automático.

### Grupos

`<groups>/<group id="…" type="…" title="…">` con uno o más `<member node="GUID"/>`, en orden. `title` (desde la 1.3) es el título visible del grupo y se omite si no tiene; su aspecto lo decide el estilo de grupo.

**Un nodo pertenece como mucho a un grupo** (lo comprueba el esquema 1.3). Al leer un archivo con un nodo en varios grupos, se conserva en el primero, se quita de los demás (que se descartan si se quedan vacíos) y se avisa.

### Plantillas de nodo

Desde la 1.6, `<nodeTemplates>` (opcional, al final de `<map>`; solo se escribe si hay alguna) guarda las **plantillas de nodo** del mapa, al estilo de los patrones de Visio. Una plantilla es una estructura de nodos que se replica en el mapa cada vez que se inserta, con unos atributos cuyos valores se piden al insertarla. Esta versión de SGMM no tiene interfaz para crear ni insertar plantillas: el modelo (`NodeTemplate`, `InsertNodeTemplateCommand`) y el formato están preparados para cuando la tenga.

```xml
<nodeTemplates>
  <nodeTemplate id="riesgo" name="Riesgo">
    <description>Riesgo con su responsable y sus medidas.</description>
    <attributes>
      <attribute key="titulo" name="Título" default="Riesgo" />
      <attribute key="responsable" name="Responsable" />
    </attributes>
    <templateNode kind="standard" type="nodo.aviso" dx="0" dy="0">
      <text>{titulo}</text>
      <notes>Responsable: {responsable}</notes>
      <templateNode kind="standard" dx="180" dy="-40">
        <text>Probabilidad</text>
      </templateNode>
      <templateNode kind="standard" dx="180" dy="40">
        <text>Medidas</text>
      </templateNode>
    </templateNode>
  </nodeTemplate>
</nodeTemplates>
```

- `<nodeTemplate>`: `id` (letras ASCII, cifras, `.`, `_` y `-`; hasta 64 caracteres; único en el mapa) y `name`. Dentro, `<description>` opcional, `<attributes>` opcional y un único `<templateNode>` superior.
- `<attribute>`: `key` (con las mismas reglas que `id` y única en la plantilla), `name` visible y `default` opcional (vacío si falta). Hasta 50 por plantilla.
- `<templateNode>`: un nodo de la estructura. Lleva `kind`, `type` opcional (estilo de la paleta; si falta, o si al insertar no está en la paleta, el que corresponde a su posición), `dx` y `dy` (desplazamiento de su esquina superior izquierda respecto de la de su padre; en el superior, respecto del punto donde se inserta) y `width` y `height` opcionales. Dentro, en este orden: `<text>`, `<notes>`, `<icon>` y `<style>`, como en `<node>`, y sus hijos `<templateNode>`. No tiene `id` ni `<branch>`: los nodos insertados reciben Ids nuevos y ramas con el estilo predeterminado. Hasta 500 nodos por plantilla.
- El texto y las notas admiten marcadores **`{clave}`**, que al insertar se sustituyen por el valor del atributo (o por su valor predeterminado). `{{` y `}}` escriben una llave, y un marcador con una clave que no existe se deja tal cual.
- Al insertar se crean nodos corrientes: el mapa no recuerda de qué plantilla salieron, y cambiar o quitar la plantilla no cambia los nodos ya insertados.

Al leer se descartan, con un aviso, las plantillas sin `<templateNode>`, con un `id` o una clave no válidos, con atributos repetidos o con más de 500 nodos, y las que repiten el `id` de otra anterior. Si hay varios `<templateNode>` superiores, se conserva el primero.

## `styles.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<styles schemaVersion="1.6" xmlns="urn:typsa:sgmm:tmm">
  <settings background="#FFFFFFFF" menuTheme="system" selectionColor="#F28C28FF">
    <grid visible="false" spacing="20" color="#DCDCDCFF" snapToGrid="false" />
  </settings>
  <nodeTypes>
    <nodeType id="nodo.central" name="Central" shape="roundedRectangle" cornerRadius="10"
              fill="#005493FF" fillStyle="solid" fillEnd="#FFFFFFFF"
              borderColor="#003C6EFF" borderThickness="2" borderStyle="solid" shadow="true" padding="14"
              fontFamily="Segoe UI" fontSize="15" bold="true" italic="false" textColor="#FFFFFFFF" textAlign="center"
              minWidth="120" minHeight="48" maxWidth="320" />
    …
  </nodeTypes>
  <connectorTypes>
    <connectorType id="conector.rama" name="Jerárquico" color="#7F95B8FF" thickness="1.6" lineStyle="solid"
                   routing="curved" cornerRadius="6" startCap="none" startCapSize="10" endCap="none" endCapSize="10"
                   labelFontFamily="Segoe UI" labelFontSize="9" labelBold="false" labelItalic="false"
                   labelColor="#404040FF" labelBackground="#FFFFFFFF" />
    …
  </connectorTypes>
  <groupTypes>
    <groupType id="grupo.predeterminado" name="Grupo" shape="roundedRectangle" cornerRadius="10" fill="#E6F0FF80"
               borderColor="#648CC8FF" borderThickness="1" borderStyle="dashed" padding="12"
               titleFontFamily="Segoe UI" titleFontSize="12" titleBold="true" titleColor="#3C5A8CFF" />
  </groupTypes>
</styles>
```

Atributos de `<nodeType>` (y de `<style>` en los nodos, donde todos son opcionales):

| Atributo | Desde | Significado |
|---|---|---|
| `id`, `name` | 1.0 | Identificador (no cambia) y nombre visible. Solo en `<nodeType>`. |
| `shape` | 1.0 | Forma (véase más abajo). |
| `cornerRadius` | 1.1 | Radio de las esquinas de `roundedRectangle`. |
| `fill` | 1.0 | Color de fondo o, si hay degradado, color inicial. |
| `fillStyle`, `fillEnd` | 1.1 | Relleno sólido o degradado (vertical u horizontal) y color final del degradado. |
| `borderColor`, `borderThickness` | 1.0 | Color y grosor del borde (`0` = sin borde). |
| `borderStyle` | 1.1 | Borde continuo, discontinuo o punteado. |
| `shadow` | 1.1 | Sombra. |
| `padding` | 1.0 | Margen interior entre la forma y el texto. |
| `fontFamily`, `fontSize`, `bold`, `italic`, `textColor` | 1.0 | Letra (tamaño en puntos). |
| `textAlign` | 1.1 | Alineación del texto. |
| `minWidth`, `minHeight` | 1.1 | Tamaño mínimo del nodo. |
| `maxWidth` | 1.1 | Ancho máximo: si el texto no cabe, pasa a la línea siguiente y el nodo crece hacia abajo. |

Atributos de `<connectorType>` (y de `<style>` en ramas y conexiones libres, donde todos son opcionales):

| Atributo | Desde | Significado |
|---|---|---|
| `id`, `name` | 1.0 | Identificador (no cambia) y nombre visible. Solo en `<connectorType>`. |
| `color`, `thickness`, `lineStyle` | 1.0 | Color, grosor y patrón de la línea. |
| `routing` | 1.0 | Trazado: recto, curvo (Bézier), en ángulo u organigrama (`orgChart`, desde la 1.2). |
| `cornerRadius` | 1.2 | Radio de las esquinas de los trazados en ángulo y de organigrama (`0` = ángulo recto). |
| `startCap`, `endCap` | 1.0 | Terminación en el origen (en las ramas, el padre) y en el destino. |
| `startCapSize`, `endCapSize` | 1.2 | Tamaño de cada terminación. |
| `labelFontFamily`, `labelFontSize`, `labelBold`, `labelItalic`, `labelColor` | 1.2 | Letra de la etiqueta (tamaño en puntos). |
| `labelBackground` | 1.2 | Fondo de la etiqueta (transparente = sin fondo). |

Atributos de `<groupType>` (los grupos no admiten cambios locales):

| Atributo | Desde | Significado |
|---|---|---|
| `id`, `name` | 1.0 | Identificador y nombre visible. |
| `shape` | 1.0 | Contorno: `rectangle`, `roundedRectangle`, `ellipse` o `hull` (envolvente ajustada a los miembros, desde la 1.3). Otro valor se dibuja como un rectángulo. |
| `cornerRadius` | 1.3 | Radio de las esquinas de `roundedRectangle`. |
| `fill` | 1.0 | Fondo (con transparencia). |
| `borderColor`, `borderThickness`, `borderStyle` | 1.0 | Borde. |
| `padding` | 1.0 | Margen entre los miembros y el contorno. |
| `titleFontFamily`, `titleFontSize`, `titleBold`, `titleColor` | 1.3 | Letra del título del grupo (tamaño en puntos). |

Valores de las enumeraciones:

| Atributo | Valores |
|---|---|
| `shape` | Identificador abierto (véase *Formas*). Integradas: `rectangle`, `roundedRectangle`, `ellipse`, `circle`, `hexagon`, `diamond`, `parallelogram`, `capsule`, `underline`, `none` |
| `fillStyle` | `solid`, `verticalGradient`, `horizontalGradient` |
| `textAlign` | `left`, `center`, `right` |
| `lineStyle`, `borderStyle` | `solid`, `dashed`, `dotted` |
| `routing` | `straight`, `curved`, `orthogonal`, `orgChart` |
| `startCap`, `endCap` | `none`, `openArrow`, `closedArrow`, `circle`, `diamond`, `square` (en la 1.0 y la 1.1, `arrow` equivalía a `closedArrow`) |
| `menuTheme` | `system`, `light`, `dark` |

SGMM escribe todos los atributos de cada estilo. Al leer, los que faltan toman su valor predeterminado, de modo que una versión menor posterior puede añadir atributos nuevos sin romper los archivos antiguos.

Toda paleta contiene los estilos integrados `nodo.central` (Central), `nodo.principal` (Principal, hijos directos del central), `nodo.estandar` (Secundario, el resto de niveles), `nodo.texto` (Texto plano), `conector.rama` (Jerárquico, ramas), `conector.libre` (Relación, conexiones libres) y `grupo.predeterminado`. Si alguno falta al leer, se añade con sus valores predeterminados y se avisa. El usuario puede crear tantos tipos de nodo más como quiera; cada nodo apunta a uno por su `id`.

`settings/@selectionColor` (desde la 1.1) es el color con el que se resaltan los nodos seleccionados, y `menuTheme`, el tema claro u oscuro de la interfaz.

### Formas

`shape` no es una lista cerrada: es un identificador de 1 a 64 caracteres (letras ASCII, dígitos, `.`, `_` y `-`). Las formas integradas son las de la tabla anterior; las bibliotecas de formas que se añadan (diagrama de flujo, imágenes…) usarán identificadores con prefijo, como `flujo.decision`. Un archivo con una forma que este equipo no tiene se abre sin avisos: el nodo se dibuja como un rectángulo y conserva su forma al guardar. Un identificador mal escrito (por ejemplo, con espacios) se sustituye por el predeterminado y se avisa.

## `assets/`: imágenes incrustadas

- Cada adjunto es una entrada `assets/<nombre>`, por ejemplo `assets/logo.png` o `assets/fotos/obra-01.jpg`.
- Nombres válidos: hasta 200 caracteres, segmentos separados por `/` formados por letras ASCII, dígitos, `.`, `_` y `-`, sin segmentos vacíos ni `.` o `..`. Dos nombres que solo se diferencian en mayúsculas se consideran el mismo.
- Los formatos ya comprimidos (`.png`, `.jpg`, `.jpeg`, `.gif`, `.webp`) se guardan sin volver a comprimir.
- El formato conserva los adjuntos byte a byte (`TmmDocument.Assets`). Desde la 1.5, `<image asset="…">` hace referencia a ellos (véase *Imágenes e iconos*); los adjuntos que no son imágenes de nodos ni copias de iconos se conservan tal cual.

## Versiones

La versión del formato es `MAYOR.MENOR`:

| Versión del archivo | Qué hace SGMM |
|---|---|
| Igual a la actual (1.6) | Lo abre. |
| Menor posterior (1.7, 1.8…) | Lo abre con un aviso e ignora los datos que no reconoce. |
| Mayor posterior (2.0…) | No lo abre (`UnsupportedVersion`): hay que actualizar SGMM. |
| Anterior (1.5, 1.4, 1.3, 1.2, 1.1, 1.0, 0.9…) | Lo convierte con la cadena de migradores (`IFormatMigrator`) hasta la versión actual. Si falta un eslabón, no lo abre. |
| Ausente o mal escrita | No lo abre (`UnsupportedVersion`). |

Reglas para cambiar el formato:

- **Versión menor**: solo se añaden elementos o atributos **opcionales**. Se publica un XSD nuevo y se añade un migrador desde la versión anterior (el lector exige una cadena completa); puede limitarse a cambiar el número de versión o, como el de la 1.0 a la 1.1, actualizar valores predeterminados.
- **Versión mayor**: cambios incompatibles. Se publica un XSD nuevo, se añade un `IFormatMigrator` desde la versión anterior a `TmmReader.DefaultMigrators` y se añaden pruebas con archivos reales de la versión antigua. Según CLAUDE.md, un formato sin compatibilidad hacia atrás también obliga a subir la versión mayor de la aplicación.
- Un migrador transforma las partes XML (`TmmParts`) antes de interpretarlas y debe actualizar la versión del manifiesto y los `schemaVersion`.

### Historial del formato

| Versión | SGMM | Cambios |
|---|---|---|
| 1.0 | 0.3.0 | Primera versión. |
| 1.1 | 0.7.0 | Tipos de nodo completos (atributos marcados «1.1» en la tabla de `<nodeType>`), formas con identificador abierto, color de selección y tipo integrado `nodo.principal`. |
| 1.2 | 0.8.0 | Tipos de conector completos (atributos marcados «1.2» en la tabla de `<connectorType>`), trazado `orgChart` y terminaciones `openArrow`, `closedArrow`, `diamond` y `square`. |
| 1.4 | 0.12.0 | Disposición del mapa (`<layout>`) y disposición propia de las ramas (atributo `layout` de `<node>`). |
| 1.3 | 0.11.0 | Nodos libres (`<floatingNodes>`), título de los grupos (`title`), un solo grupo por nodo, contorno `hull` y estilos de grupo con radio de esquina y letra del título. |
| 1.5 | 0.13.0 | Imágenes en los nodos (`<image>`) y atributos `color`, `size` y `placement` de `<icon>`. |
| 1.6 | 0.16.0 | Plantillas de nodo (`<nodeTemplates>`). |

**Migración de la 1.0 a la 1.1** (`Migrator10To11`, sin avisos):

- Los tipos integrados `nodo.central`, `nodo.estandar` y `nodo.texto` que conservan exactamente los valores predeterminados de la 1.0 pasan a los de la 1.1 (`nodo.estandar` se llama ahora «Secundario»). Si el usuario los había cambiado, se respetan.
- Se añade `nodo.principal` después de `nodo.central`, si no existe.
- Los hijos directos del nodo central con `type="nodo.estandar"` (salvo los de texto simple) pasan a `nodo.principal`.

**Migración de la 1.1 a la 1.2** (`Migrator11To12`, sin avisos):

- Los tipos integrados `conector.rama` y `conector.libre` que conservan exactamente los valores predeterminados de la 1.1 pasan a los de la 1.2 (`conector.rama` se llama ahora «Jerárquico»; los dos toman el aspecto con el que ya se dibujaban en el lienzo). Si el usuario los había cambiado, se respetan.
- El valor `arrow` de `startCap` y `endCap` pasa a `closedArrow`, en los tipos de conector y en los `<style>` de ramas y conexiones libres.

**Migración de la 1.2 a la 1.3** (`Migrator12To13`, sin avisos): solo cambia los números de versión, porque la 1.3 únicamente añade datos opcionales. Si un nodo estaba en varios grupos (la 1.2 lo permitía), al abrir el archivo se conserva en el primero y se avisa (véase *Grupos*).

**Migración de la 1.3 a la 1.4** (`Migrator13To14`, sin avisos): solo cambia los números de versión. Un archivo 1.3 no tiene `<layout>`, así que se abre con la disposición libre y ningún nodo cambia de sitio.

**Migración de la 1.4 a la 1.5** (`Migrator14To15`, sin avisos): solo cambia los números de versión. Los iconos de los archivos anteriores conservan su clave y se dibujan con los valores por defecto (tamaño 20, a la izquierda, color del texto).

**Migración de la 1.5 a la 1.6** (`Migrator15To16`, sin avisos): solo cambia los números de versión. Un archivo 1.5 no tiene plantillas.

## Lectura tolerante

Si algo del archivo no se reconoce o no es coherente, SGMM lo ignora o lo corrige, conserva todo lo demás y devuelve un aviso por cada caso (`TmmLoadResult.Warnings`, con la parte y una descripción para el usuario). Ejemplos:

- Atributos o elementos desconocidos, también los de otros espacios de nombres: se ignoran.
- Valores no válidos (un color o un número mal escrito): se usa el valor predeterminado.
- Estilos que no están en la paleta: se usa el estilo integrado que corresponde.
- Conexiones, enlaces o miembros de grupo que apuntan a nodos que no existen: se descartan.
- Ids que faltan o están repetidos: se asigna uno nuevo.
- Nodos fuera del nodo central: se cuelgan de él.
- Entradas del ZIP desconocidas o adjuntos con nombre no válido: se ignoran.

El archivo **no se abre** (`TmmFormatException`) solo en estos casos:

| `Kind` | Causa |
|---|---|
| `Corrupt` | No es un ZIP o está dañado, una parte XML está mal formada o contiene una DTD, una parte no tiene el elemento raíz esperado en el espacio de nombres del formato, o `map.xml` no tiene nodo central. |
| `MissingPart` | Falta `manifest.xml` o `map.xml`. |
| `UnsupportedVersion` | Véase *Versiones*. |

## Guardado seguro

`TmmFile.Save` nunca escribe directamente sobre el archivo de destino:

1. Escribe el paquete completo en un temporal de la misma carpeta (`~<nombre>.<guid>.tmp`) y lo vuelca a disco.
2. Comprueba que el temporal es un ZIP legible con las tres partes.
3. Sustituye el destino por el temporal con un cambio de nombre dentro del mismo volumen, que el sistema de archivos hace de una sola vez.

Si algo falla antes del paso 3 (disco lleno, falta de permisos, error al escribir), el archivo original queda intacto y se borra el temporal.

Al escribir, `TmmFile.Save` pone en `<metadata modified>` la hora actual en UTC (con la sobrecarga que recibe un `TimeProvider`, la de ese reloj). No modifica el mapa en memoria: guardar no es un cambio del documento y no deja ningún paso en el historial de deshacer. `TmmWriter.Write`, en cambio, escribe el mapa tal cual.

## Validación

Las pruebas de `tests/SGMM.Persistence.Tests` validan contra [tmm-1.6.xsd](tmm-1.6.xsd) las tres partes que escribe SGMM, con mapas de varios tamaños. El esquema comprueba además la integridad referencial dentro de `map.xml`: Ids de nodo únicos, conexiones y miembros de grupo que apuntan a nodos existentes, Ids de conector y de grupo únicos, que ningún nodo esté en dos grupos, y Ids de plantilla y claves de atributo únicos.

Las bibliotecas `.tmmstyle` que escribe SGMM y los tres estilos de ejemplo se validan contra [tmmstyle-1.1.xsd](tmmstyle-1.1.xsd). El contenido de `<styles>` es ahora el tipo con nombre `stylesContent`, que comparten los dos esquemas; los documentos que cumplían `tmm-1.2.xsd` cumplen `tmm-1.3.xsd` salvo por el número de versión.

El XSD describe lo que **escribe** SGMM. El lector no valida contra él: es deliberadamente más tolerante (véase *Lectura tolerante*).

## Bibliotecas de estilos (`.tmmstyle`)

Versión del formato: **1.1** · Esquema: [tmmstyle-1.1.xsd](tmmstyle-1.1.xsd) (el de la 1.0, [tmmstyle-1.0.xsd](tmmstyle-1.0.xsd), se conserva como referencia) · Implementación: `TmmStyleFile` en `src/SGMM.Persistence`

Una biblioteca de estilos es un conjunto completo de tipos de nodo, de conector y de grupo más la configuración general, independiente de cualquier mapa. A diferencia de un `.tmm`, es **un único documento XML** (no un ZIP), con las mismas reglas comunes (UTF-8 sin BOM, `urn:typsa:sgmm:tmm`, colores `#RRGGBBAA`…) y el **mismo vocabulario que `styles.xml`**: su contenido es exactamente el de `<styles>`. El esquema `tmmstyle-1.1.xsd` incluye `tmm-1.3.xsd` y reutiliza su tipo `stylesContent`. La 1.1 (SGMM 0.11.0) añade los atributos nuevos de `<groupType>`; una biblioteca 1.0 se lee igual, con los valores predeterminados para lo que falta.

```xml
<?xml version="1.0" encoding="utf-8"?>
<styleLibrary formatVersion="1.1" name="Corporativo TYPSA" description="Rojo y gris corporativos…" xmlns="urn:typsa:sgmm:tmm">
  <settings background="#FFFFFFFF" menuTheme="system" selectionColor="#F28C28FF">
    <grid visible="false" spacing="20" color="#E6E6E6FF" snapToGrid="false" />
  </settings>
  <nodeTypes>…</nodeTypes>
  <connectorTypes>…</connectorTypes>
  <groupTypes>…</groupTypes>
</styleLibrary>
```

| Atributo de `<styleLibrary>` | Obligatorio | Significado |
|---|---|---|
| `formatVersion` | Sí | Versión del formato de bibliotecas, independiente de la del `.tmm`. |
| `name` | Sí | Nombre visible. Si falta al leer, se usa el del archivo y se avisa. |
| `description` | No | Descripción. |

- Las versiones se tratan como en los `.tmm`: una versión menor posterior se lee con un aviso; una mayor posterior, o una versión ausente o mal escrita, no se lee (`UnsupportedVersion`). Un XML mal formado, con DTD o con otra raíz no se lee (`Corrupt`).
- La lectura es tolerante, como la de `styles.xml`. Además se descartan, con aviso, los tipos sin `id` y los que repiten el `id` de otro anterior.
- A diferencia de la paleta de un mapa, una biblioteca **no está obligada** a tener los tipos integrados: puede contener solo los tipos que quiera cambiar o añadir.
- Si un día cambia el vocabulario de `styles.xml` (una versión nueva del `.tmm`), hay que publicar también una versión nueva de `.tmmstyle`.

### Aplicar una biblioteca a un mapa

Lo hace `ApplyStyleLibraryCommand` (`SGMM.Core`) en un único paso de deshacer:

1. La configuración general del mapa pasa a ser la de la biblioteca.
2. Cada tipo de la biblioteca se empareja con el tipo del mapa **del mismo nombre**, sin tener en cuenta las mayúsculas, las tildes ni los espacios de los extremos. Si no hay ninguno con su nombre y su `id` es el de un tipo integrado (`nodo.central`, `conector.rama`…), se empareja con ese tipo integrado. Cada tipo del mapa se empareja como mucho una vez.
3. El tipo emparejado toma todos los valores de la biblioteca (también el nombre) y **conserva su `id`**: los elementos que lo usan no cambian de tipo, solo de aspecto.
4. Los tipos sin pareja se añaden al mapa con su `id` o, si ya está en uso, con `<id>-2`, `<id>-3`…
5. Los tipos del mapa que no están en la biblioteca no cambian. Si la biblioteca repite un nombre, solo cuenta el primero.

El mapa guarda una copia de los estilos en su `styles.xml`: no depende de la biblioteca, que se puede borrar o cambiar sin afectar a los mapas a los que ya se aplicó.

### Dónde se guardan

| Procedencia | Ubicación | En SGMM |
|---|---|---|
| Mis estilos | `%APPDATA%\TYPSA\SGMM\styles\*.tmmstyle` | Se guardan, importan, renombran y borran desde Formato > Estilos. El archivo se llama como la biblioteca; al cambiar el nombre, cambia el del archivo. |
| Corporativa | Carpeta configurada en Formato > Estilos o, si no hay, la de la variable de entorno `SGMM_ESTILOS_CORPORATIVOS` | Solo lectura. |
| Ejemplos | Incluidos en la aplicación (`src/SGMM.App/Styles`) | Solo lectura. |

La carpeta corporativa configurada y la biblioteca predeterminada para los mapas nuevos se guardan en `%APPDATA%\TYPSA\SGMM\estilos.json`.
