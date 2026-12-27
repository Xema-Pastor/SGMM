# ADR 0006: Impresión y exportación (PDF con PDFsharp)

- **Estado:** Aceptada
- **Fecha:** 2026-12-27
- **Decisores:** responsable del proyecto y equipo de desarrollo de SGMM (TYPSA)

> El plan de la fase 14 proponía guardar esta decisión como `0003-exportacion-pdf.md`, pero el número 0003 ya lo usa el ADR de las disposiciones automáticas. Se guarda con el siguiente número libre.

## Contexto

La fase 14 activa Archivo > Imprimir (Ctrl+P) y Archivo > Exportar (Ctrl+E):

- Impresión con vista previa propia: tamaño de papel (A4, A3 y otros habituales), orientación, márgenes, «ajustar a una página» o escala manual repartida en varias páginas, y encabezado y pie opcionales con título, fecha y página. Con `PrintDialog` y `FixedDocument` de WPF.
- Imágenes PNG, JPG, BMP y TIFF con `RenderTargetBitmap`: PPP a elegir, fondo transparente en PNG, y todo el mapa o solo la selección.
- SVG con un exportador vectorial propio.
- PDF vectorial con PDFsharp (MIT), en A4 o A3 con ajuste automático y vínculos que se puedan pulsar.

Es la primera dependencia NuGet que se distribuye con la aplicación. CLAUDE.md §8 exige justificarla, registrarla en THIRD-PARTY-NOTICES.md y que su licencia sea MIT, Apache 2.0, BSD o ISC.

## Decisiones

### 1. Un único dibujo del mapa para todos los formatos

`MapSceneBuilder` dibuja el mapa en un `DrawingGroup` de WPF con los mismos dibujantes que el lienzo (`NodeRenderer`, `ConnectorRenderer`, `GroupRenderer` y los indicadores de `NodeVisual`), en el mismo orden: grupos, conectores y nodos. El resultado, `MapScene`, lleva además la zona que se exporta (el dibujo con un margen de 20 unidades), el color de fondo y las zonas de los nodos con vínculo, ya resueltas.

- La imagen y la impresión dibujan ese `Drawing` tal cual (`RenderTargetBitmap`, `PrintPageVisual`).
- El SVG y el PDF lo recorren y traducen cada pieza: `GeometryDrawing` (trazado, relleno, lápiz, degradado y discontinuo), `GlyphRunDrawing` (texto), `ImageDrawing` (mapa de bits o dibujo vectorial) y `DrawingGroup` (transformación y recorte).

Así lo exportado se ve igual que el lienzo sin duplicar la lógica de dibujo, y cualquier forma, estilo o indicador nuevo llega solo a todos los formatos. Las pruebas pintan los mapas de ejemplo en todos los formatos y se han comparado a ojo con el lienzo.

Se exporta lo que se ve: sin selección, cuadrícula ni tiradores, y sin los descendientes de las ramas plegadas (sí con el indicador de cuántos hay). «Solo la selección» exporta los nodos seleccionados, los conectores entre ellos y los grupos cuyos miembros visibles están todos seleccionados.

### 2. PDF: PDFsharp-WPF 6.2.4, la última versión con licencia MIT

Se usa el paquete `PDFsharp-WPF` (compilación de PDFsharp para WPF):

- La biblioteca base de .NET no escribe PDF. WPF imprime a XPS, y «Microsoft Print to PDF» rasteriza el texto, pierde los vínculos y no se puede usar sin diálogo.
- Acepta directamente los tipos de WPF que produce el lienzo: `XGraphicsPath` recibe un `PathGeometry`, `XFont` un `Typeface` y `XImage` un `BitmapSource`. No hace falta un resolvedor de fuentes: usa las de Windows y las incrusta (solo los caracteres usados).
- Tiene anotaciones de vínculo: `AddWebLink` para direcciones y `AddDocumentLink` para ir a un punto de la página.

**La versión queda fijada en la 6.2.4.** PDFsharp cambió de licencia en la 6.5.0 (diciembre de 2026) a una licencia dual AGPL-3.0 o comercial, que el proyecto no admite. La 6.2.4 (octubre de 2026) se publicó con licencia MIT y sigue siéndolo. `Directory.Packages.props` y THIRD-PARTY-NOTICES.md lo advierten. Cualquier actualización exige revisar antes la licencia.

Alternativas descartadas:

| Alternativa | Motivo |
|---|---|
| PDFsharp 6.5 o posterior | Licencia AGPL-3.0 o comercial. |
| Generador de PDF propio | Incrustar fuentes TrueType con subconjuntos y codificar el texto no compensa. |
| Imprimir a «Microsoft Print to PDF» | El PDF no es vectorial en el texto y no lleva vínculos. |
| QuestPDF, iText, Syncfusion… | Licencias comerciales o con restricciones, y no reciben geometrías de WPF. |

### 3. Cómo se traduce el texto

En SVG y PDF el texto se escribe **como texto**, para que se pueda buscar, seleccionar y copiar:

- WPF ya ha colocado cada carácter (`GlyphRun`). El SVG escribe la posición de cada carácter (`x="x1 x2 …"`), y el PDF escribe cada palabra en su posición. Así las líneas no se desplazan aunque PDFsharp mida el texto con otro interletraje.
- En el PDF, si PDFsharp no puede incrustar una fuente, ese texto se dibuja como trazados (se ve igual, pero no se puede buscar).
- En el SVG la fuente no se incrusta. Si el equipo que lo abre no la tiene, la sustituye. La opción «Convertir el texto en trazados» lo evita, a cambio de que no se pueda buscar.

### 4. Escala: ajustar sin ampliar

«Ajustar a una página» (impresión) y el ajuste automático del PDF **reducen** el mapa para que quepa, pero **no lo amplían** por encima del tamaño real (1 unidad del lienzo = 1/96 de pulgada, como al 100 % en pantalla). Un mapa de tres nodos no ocupa una hoja A3 con letra de 60 puntos. Para ampliarlo en la impresión está la escala manual.

La orientación automática pone la página en horizontal si el mapa es más ancho que alto. El mapa queda centrado en la página o, con la escala manual, en el conjunto de páginas. Para que una escala absurda no genere un trabajo enorme, se reduce hasta caber en 500 páginas como mucho.

### 5. Vínculos en los archivos exportados

`ExportLinkTarget.Resolve` aplica las precauciones del ADR 0005, pero sin poder preguntar al usuario:

- Las URL solo se exportan con los esquemas `http`, `https`, `mailto` y `ftp`.
- Los archivos y carpetas se exportan como `file:///…` con la ruta absoluta (las relativas se resuelven desde la carpeta del `.tmm`, porque el PDF puede guardarse en otra carpeta). Un mapa sin guardar no puede resolver las rutas relativas, que no se exportan.
- Los ejecutables no se exportan como vínculo.
- Los vínculos a otro nodo llevan, en el PDF, a la posición de ese nodo en la página. En el SVG no se exportan, y en ningún formato se exportan si el nodo de destino no está en lo exportado.

La zona que se pulsa es el rectángulo del nodo. La imagen y la impresión no llevan vínculos.

### 6. Imágenes: límites de tamaño

`RenderTargetBitmap` reserva toda la imagen en memoria (4 bytes por píxel). Se limita a 20 000 píxeles por lado y a 100 millones de píxeles (unos 400 MB). El diálogo muestra el tamaño en píxeles mientras se eligen los PPP (de 24 a 1200) y no deja exportar por encima del límite. Para imprimir en grande se recomienda PDF o SVG.

JPG, BMP y TIFF se guardan en color de 24 bits con el fondo pintado; solo el PNG (y el SVG) pueden tener el fondo transparente.

### 7. Separación entre la interfaz y la lógica

- `PrintLayout` (reparto en páginas) y `ExportLinkTarget` son lógica pura, con pruebas sin ventanas.
- `ExportDialogViewModel` y `PrintPreviewViewModel` no tocan controles. La impresión real pasa por `IMapPrinter` (`WpfMapPrinter`: `PrintDialog` y `FixedDocument`), que las pruebas sustituyen.
- `PrintPageVisual` dibuja una página (su parte del mapa, el encabezado y el pie). La vista previa y el documento que se imprime usan la misma pieza, así que lo que se ve es lo que sale.
- Imprimir y exportar no modifican el mapa: no hay comandos de dominio ni pasos de deshacer.

## Consecuencias

- La aplicación distribuye PDFsharp 6.2.4 y sus dependencias Microsoft.Extensions.Logging.Abstractions y Microsoft.Extensions.DependencyInjection.Abstractions (MIT), con la licencia en `licencias/pdfsharp-LICENSE.txt`.
- PDFsharp 6.2.x no recibirá más versiones con licencia MIT. Si apareciera un fallo grave, habría que corregirlo en una copia propia (la licencia MIT lo permite) o sustituir la biblioteca.
- La opacidad de los grupos de dibujo no se traslada al PDF (el lienzo no la usa hoy). Los degradados del PDF usan el primer y el último color.
- El formato de archivo no cambia.
