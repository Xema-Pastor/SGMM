# ADR 0004: Imágenes e iconos

- **Estado:** Aceptada
- **Fecha:** 2026-12-26
- **Decisores:** responsable del proyecto y equipo de desarrollo de SGMM (TYPSA)

## Contexto

En la revisión del alcance de la 0.2.0 se quitaron las imágenes y los iconos sueltos. La fase 12 los recupera con estos requisitos:

- Imágenes PNG, JPG, BMP, GIF y SVG básico. Se pueden poner en un nodo, como nodo propio o libres en el lienzo.
- Las imágenes se incrustan en `assets/` dentro del `.tmm`, se redimensionan manteniendo la proporción y tienen un límite de tamaño configurable.
- Biblioteca de iconos Tabler Icons (MIT): unos 200 iconos incluidos como datos de trazado SVG convertidos a geometría de WPF, y descarga del resto desde jsDelivr a `%APPDATA%\TYPSA\SGMM\icons`.
- Panel de iconos con buscador y categorías. Un icono puede ir asociado a un nodo (en una posición configurable), ser un nodo o estar libre. Su color y su tamaño se pueden cambiar.
- Una interfaz `IIconProvider` para añadir otras bibliotecas.

## Decisiones

### 1. Un «nodo imagen» o «nodo icono» es un nodo normal sin texto

Core no tiene tipos de elemento nuevos. Un nodo tiene, además del texto, una imagen (`Node.Image`, un `NodeImage`) y un icono (`Node.Icon`, un `IconRef`).

- Una imagen o un icono **como nodo** es un nodo de texto simple con el texto vacío.
- **Libre en el lienzo** es un nodo libre, como los textos libres de la 0.11.0.

Así funcionan sin código nuevo la selección, el arrastre, el borrado, la duplicación, los grupos, las conexiones, las disposiciones automáticas y el deshacer. Un nodo con imagen o icono puede quedarse sin texto. Si se le quita la imagen o el icono y se queda vacío, recibe un texto en el mismo paso de deshacer.

### 2. El tamaño de la imagen va en el modelo y mantiene la proporción

`NodeImage` guarda el nombre del adjunto, el tamaño natural y el tamaño con el que se dibuja. `WithWidth` recalcula el alto con la proporción natural y acota cada lado entre 8 y 4000. Por eso un nodo se mide sin leer la imagen: las disposiciones y la medida siguen siendo puras y rápidas. Al leer un archivo, un tamaño que no mantiene la proporción se corrige con un aviso.

### 3. Las imágenes se guardan con un nombre sacado de su contenido

Al insertar una imagen, se añade a los adjuntos del documento como `images/<16 primeros caracteres de su SHA-256>.<ext>`. Una imagen repetida se guarda una sola vez, y deshacer y rehacer no necesitan volver a leer el archivo. Al guardar se descartan las imágenes que ya no usa ningún nodo. Los adjuntos que SGMM no conoce se conservan.

El límite de tamaño se aplica al archivo antes de leerlo y es una preferencia del usuario (`%APPDATA%\TYPSA\SGMM\preferencias.json`), no del mapa: protege el tamaño de los `.tmm` que se crean en ese equipo.

### 4. SVG y trazados con un intérprete propio, sin dependencias

WPF no lee SVG. `SvgPathParser` convierte el atributo `d` en un `PathGeometry`. `SvgImageReader` dibuja el SVG «básico», es decir:

- Formas: `path`, `rect`, `circle`, `ellipse`, `line`, `polyline`, `polygon` y grupos.
- Atributos: relleno, trazo, opacidades, transformaciones y `viewBox`.

Lo que no entiende (texto, degradados, `use`, filtros) lo cuenta y no lo dibuja. El XML se lee sin DTD ni entidades externas, para que un SVG no pueda leer otros archivos del equipo. No se ha añadido ningún paquete NuGet.

### 5. Los iconos se identifican con la clave `biblioteca:nombre`

`IconRef.Key` (por ejemplo, `tabler:home`) es lo único que se guarda del dibujo. Cada biblioteca implementa `IIconProvider`, y `IconCatalog` las reúne y busca en ellas. Para añadir otra biblioteca (por ejemplo, una corporativa) basta con registrar un proveedor nuevo con otro prefijo, sin tocar Core ni el formato.

Los iconos son datos puros (`IconDefinition`, `IconShape`), sin tipos de WPF. La vista los convierte en geometrías congeladas, con caché, y los dibuja con trazo redondeado del grosor de Tabler (2 en una caja de 24) y el color del icono. Si el icono no tiene color propio, usa el del texto del nodo.

### 6. Una copia de cada icono usado viaja en el archivo

Al guardar, cada icono usado se escribe como SVG en `assets/icons/<biblioteca>/<nombre>.svg`. Al abrir, esa copia se usa solo si el catálogo no tiene la clave. Así, un mapa hecho con la biblioteca completa se ve igual en un equipo que solo tiene el subconjunto incluido, o que no tiene la biblioteca.

### 7. Subconjunto incluido y descarga verificada

- **Incluido.** Hay 250 iconos, algo más que los «unos 200» del enunciado, elegidos para mapas de proyecto y obra y con palabras clave en español. Se incrustan como recurso (`tabler-subset.json`). Los genera `tools/tabler/GenerarSubconjunto.cs` a partir del paquete npm.
- **Descargado.** La descarga trae tres archivos de la versión fijada 3.62.0: los trazados de todos los iconos de contorno, los metadatos y la licencia. Se descargan de `https://cdn.jsdelivr.net/npm/@tabler/icons@3.62.0/`, en lugar de miles de archivos `.svg` sueltos. Cada uno se comprueba con su huella SHA-256 antes de guardarlo, y una carpeta por versión evita mezclar versiones.
- **Licencia.** Se comprobaron antes de usar la CDN la licencia (MIT, en el `LICENSE` y el `package.json` del paquete) y la ruta.
- **Marcas.** Los iconos de la categoría «Brand» (logotipos de marcas comerciales) no se incluyen en el subconjunto, porque la licencia MIT no da derecho a usar las marcas.

### 8. Disposición del contenido del nodo

La imagen va arriba, centrada. Debajo va el texto con el icono a su izquierda, a su derecha, encima o debajo. El icono a un lado reduce el ancho de ajuste del texto, para que el nodo no pase de su ancho máximo. Si una imagen o un icono no se encuentra, se dibuja un hueco con un aspa en lugar de fallar.

## Consecuencias

- El formato pasa a la 1.5 (`<image>` y atributos `color`, `size` y `placement` de `<icon>`). Es compatible hacia atrás: `Migrator14To15` solo cambia la versión.
- Las imágenes muy grandes hacen más pesados los `.tmm`. El límite configurable lo controla, pero no se reducen las imágenes al insertarlas.
- Un GIF animado se ve quieto, en su primer fotograma, y un SVG complejo puede verse incompleto.
- Los iconos de marcas sí llegan con la descarga completa. Si hace falta, se pueden filtrar en `TablerIconProvider.ParseFullSet`.
