# ADR 0005: Vínculos

- **Estado:** Aceptada
- **Fecha:** 2026-12-27
- **Decisores:** responsable del proyecto y equipo de desarrollo de SGMM (TYPSA)

## Contexto

La fase 13 activa Insertar > Vínculo con estos requisitos:

- Tipos de vínculo: URL de internet, carpeta local o de red (se abre en el Explorador de Windows), archivo (se abre con su aplicación predeterminada) y vínculo interno a otro nodo del mapa.
- Diálogo Insertar vínculo (Ctrl+L) para elegir archivo o carpeta, con ruta relativa al `.tmm` o absoluta.
- Un indicador en el nodo y, al pasar el ratón, la ruta.
- Mayús + clic abre el vínculo; un clic normal sigue seleccionando.
- Se abre con `Process.Start` y `UseShellExecute`. Si la ruta no existe, se avisa.
- Confirmación antes de abrir ejecutables (`.exe`, `.bat`, `.ps1`…).
- Detección automática de las URL escritas en el texto.

El modelo ya tenía enlaces desde la 0.1.0 (`Node.Links`, una lista de `LinkRef` con las clases `Url`, `File`, `Node` y `Map`) y el formato `.tmm` los guarda desde la 1.0, pero no había forma de crearlos ni de abrirlos.

## Decisiones

### 1. El formato no cambia: una carpeta es una ruta que termina en separador

`LinkKind.File` sirve para archivos y carpetas. Una carpeta se guarda con un separador al final (`\\servidor\obras\`, `..\Informes\`), y `LinkTargets.IsFolder` lo reconoce sin consultar el disco. Así el indicador y la ayuda emergente saben qué es cada vínculo sin acceder a una unidad de red, que puede tardar, y el formato sigue en la 1.5: los archivos que guarda esta versión se abren con la 0.13.0.

Un archivo `.tmm` se guarda como `LinkKind.Map`, que ya existía, y se abre igual que cualquier archivo.

### 2. Un comando para la lista de enlaces del nodo; la interfaz edita el primero

`SetNodeLinksCommand` sustituye la lista entera de un nodo, como un paso de deshacer, y comprueba que los vínculos internos apuntan a un nodo que existe y que no es el propio nodo. La interfaz trabaja con el **primer** enlace, que es el que se abre. Si un archivo trae más (el modelo y el formato admiten varios), se conservan al editar. Quitar el vínculo los quita todos.

### 3. Las URL escritas en el texto no se guardan como enlaces

`LinkTargets.EffectiveLink` devuelve el primer enlace del nodo o, si no tiene ninguno, la primera URL de su texto (`http://`, `https://` o `www.`, sin la puntuación que la sigue). El vínculo se calcula al dibujar y al abrir, no se guarda.

- Si se borra la URL del texto, el vínculo desaparece. No queda un enlace oculto que haya que quitar aparte.
- No hace falta un comando extra al escribir, ni un paso de deshacer que el usuario no ha pedido.
- Un enlace insertado tiene prioridad sobre las URL del texto.

### 4. Rutas relativas a la carpeta del `.tmm`

Una ruta relativa se resuelve desde la carpeta del archivo del mapa (`LinkTargets.ResolvePath`). El diálogo propone la ruta relativa si el mapa ya está guardado. Si el archivo está en otra unidad o en otro servidor, se guarda la absoluta. Con un mapa sin guardar no se pueden crear rutas relativas, y al abrir una relativa se pide guardar el mapa.

### 5. Seguridad al abrir

- **Ejecutables**: se pide confirmación antes de abrir los archivos que pueden ejecutar código. La lista incluye `.exe`, `.com`, `.bat`, `.cmd`, `.ps1`, `.vbs`, `.js`, `.wsf`, `.msi`, `.scr`, `.hta`, `.jar`, `.reg`, `.lnk` y `.url`, entre otros.
- **Direcciones**: se abren sin preguntar las de `http`, `https`, `mailto` y `ftp`. Las demás (`file:`, protocolos de otras aplicaciones…) piden confirmación.
- **Existencia**: antes de abrir un archivo o una carpeta, se comprueba que existe. Si no existe, se avisa con la ruta completa.
- La apertura pasa por `ILinkLauncher`, para probar todo esto sin abrir nada.

### 6. Interacción en el lienzo

- El indicador es un círculo con un eslabón (icono «link» de Tabler Icons) sobre la esquina superior derecha del nodo. No cambia el tamaño del nodo, así que las disposiciones automáticas no lo tienen en cuenta.
- Al dejar el puntero sobre un nodo con vínculo, una ayuda emergente muestra el destino completo (la ruta absoluta, la URL o el texto del nodo de destino) y recuerda «Mayús + clic».
- Con Mayús pulsada, el puntero es una mano sobre los nodos con vínculo. Mayús + clic abre el vínculo sin cambiar la selección.
- Un vínculo interno selecciona el nodo de destino y lo trae a la vista. Si está dentro de una rama plegada, la despliega como un paso de deshacer.

## Consecuencias

- La 0.14.0 no cambia el formato de archivo.
- Si se mueve el `.tmm` sin los archivos vinculados, o se usa «Guardar como» en otra carpeta, las rutas relativas dejan de apuntar a su destino. Al abrirlas, se avisa de que no se encuentran.
- Las URL del texto no se ven subrayadas, aunque el nodo lleva el indicador.
