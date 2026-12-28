# Bibliotecas de formas (`.sgmmshapes`)

Versión del formato: **1** · Implementación: `src/SGMM.App/Shapes` (`ShapeLibrary`, `PathShape`, `ShapeRegistry.RegisterLibrary`)

Una biblioteca de formas añade **formas de contorno de nodo** al registro de la aplicación (`ShapeRegistry`) sin escribir código: cada forma es un contorno dibujado en un cuadrado unidad. No forma parte del mapa. Un `.tmm` solo guarda el identificador de la forma (`shape` en `<nodeType>` o en `<style>`), como con las integradas.

Estado actual: **experimental**. La aplicación incluye una biblioteca de prueba de diagrama de flujo, [diagrama-de-flujo.sgmmshapes](../../src/SGMM.App/Shapes/Libraries/diagrama-de-flujo.sgmmshapes). Se activa en Herramientas > Opciones > Experimental y vale al reiniciar. Todavía no se pueden cargar bibliotecas desde archivos del usuario.

## Ejemplo

```json
{
  "format": "sgmm.shapes",
  "version": 1,
  "name": "Diagrama de flujo (experimental)",
  "shapes": [
    {
      "id": "flujo.decision",
      "name": "Decisión",
      "outline": "M 0.5,0 L 1,0.5 L 0.5,1 L 0,0.5 Z",
      "content": [0.1875, 0.3125, 0.8125, 0.6875]
    }
  ]
}
```

JSON en UTF-8. Se admiten comentarios (`//` y `/* */`) y comas finales.

| Propiedad | Obligatoria | Significado |
|---|---|---|
| `format` | Sí | Siempre `sgmm.shapes`. |
| `version` | Sí | Versión del formato (entero). Una versión posterior a la que admite SGMM no se lee. |
| `name` | No | Nombre de la biblioteca; si falta, el nombre del archivo. |
| `shapes` | Sí | Lista de formas, en el orden en que se ofrecen. Hasta 200. |

Cada forma:

| Propiedad | Obligatoria | Significado |
|---|---|---|
| `id` | Sí | Identificador que se guarda en los mapas: letras ASCII, cifras, `.`, `_` y `-`; hasta 64 caracteres. Conviene un prefijo propio de la biblioteca (`flujo.`). |
| `name` | No | Nombre para el usuario; si falta, el `id`. |
| `outline` | Sí | Contorno en la sintaxis de trazados de WPF y SVG (`M`, `L`, `A`, `C`, `Q`, `Z`…), con números con punto decimal. Debe estar dentro del cuadrado de `0,0` a `1,1` y tener superficie. Al dibujarlo se estira hasta el tamaño del nodo. Hasta 8000 caracteres. |
| `content` | No | Zona del cuadrado donde va el texto (con sus márgenes): `[izquierda, arriba, derecha, abajo]`, entre 0 y 1, con lados de 0,1 como mínimo. Si falta, todo el cuadrado. Decide el tamaño del nodo: el contenido ocupa exactamente esa zona. |

## Cómo se dibuja

`PathShape` implementa `IShapeRenderer` a partir de esos datos:

- **Tamaño** (`GetOuterSize`): el del contenido dividido entre el ancho y el alto de `content`. Por ejemplo, con `[0.25, 0.25, 0.75, 0.75]` el nodo mide el doble que su texto.
- **Zona del texto** (`GetContentBounds`): `content` escalado al rectángulo del nodo.
- **Contorno** (`CreateOutline`): `outline` escalado al rectángulo del nodo. La sombra, el relleno, el borde, la impresión y la exportación (imagen, SVG y PDF) se dibujan igual que en las formas integradas.

Como el contorno se estira, los arcos se deforman con el nodo: un semicírculo del cuadrado unidad es una semielipse en un nodo apaisado. Para formas que deben mantener la proporción, hay que escribir una forma en código (`ShapeRenderer`).

## Registro y lectura tolerante

- `ShapeLibrary.Load` y `ShapeLibrary.LoadFile` leen una biblioteca, y `ShapeRegistry.RegisterLibrary` añade sus formas. Se registran al arrancar, antes de construir la lista de formas del editor de tipos de nodo.
- Una forma no válida (identificador, contorno o zona del contenido) se omite con un aviso, y se leen las demás. También se omiten las de identificador repetido.
- Una forma con el identificador de una ya registrada (por ejemplo, una integrada) se omite: una biblioteca no puede cambiar las formas que ya existen.
- La biblioteca entera solo se rechaza (`ShapeLibraryException`) si no es JSON, no es de este formato, no indica una versión válida, es de una versión posterior o pasa de 1 MB.
- Un mapa que usa una forma no registrada se abre igual: el nodo se dibuja como un rectángulo y conserva el identificador de su forma al guardar.

## Biblioteca de prueba de diagrama de flujo

| `id` | Forma | Zona del texto |
|---|---|---|
| `flujo.inicio-fin` | Terminador: rectángulo con los extremos redondeados | `[0.15, 0, 0.85, 1]` |
| `flujo.proceso` | Rectángulo | Todo el cuadrado |
| `flujo.decision` | Rombo | `[0.1875, 0.3125, 0.8125, 0.6875]`: la misma proporción que el rombo integrado |
| `flujo.entrada-salida` | Paralelogramo (datos) | `[0.2, 0, 0.8, 1]` |
