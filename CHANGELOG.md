# Registro de cambios

Todos los cambios relevantes de este proyecto se documentan en este archivo.

El formato se basa en [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/)
y el proyecto sigue el [Versionado Semántico](https://semver.org/lang/es/).

## [Sin publicar]

## [1.0.0] - 2026-12-28

Primera versión para uso en producción. Cierra el plan de desarrollo (fase 16: revisión general). El formato `.tmm` no cambia (sigue en la 1.6).

### Añadido

- Manual de usuario: [docs/manual.md](docs/manual.md).
- Recuperación automática: mientras un mapa tiene cambios sin guardar, SGMM guarda cada 5 minutos una copia de recuperación en una carpeta temporal del usuario (`%LOCALAPPDATA%\TYPSA\SGMM\Recuperacion`). Si SGMM se cierra de forma inesperada, al volver a abrirlo pregunta si se recupera el mapa, que se abre con cambios sin guardar. La copia no sustituye al archivo del usuario y se borra al guardar o al cerrar SGMM con normalidad. El intervalo se cambia o se desactiva en Herramientas > Opciones > Recuperación automática. Varias ventanas de SGMM abiertas a la vez tienen cada una su copia.
- Ventana Ayuda > Acerca de: versión, entorno de ejecución, licencia de SGMM (uso interno exclusivo de TYPSA) y avisos con las licencias completas de los componentes de terceros que se distribuyen (PDFsharp, Tabler Icons, .NET y WPF). Los textos van dentro del ejecutable. Sustituye al mensaje breve que había.
- Publicación con `build/publish.ps1`: genera `SGMM.exe` para Windows x64, autocontenido (no necesita .NET instalado) y en un solo archivo, con un zip y sus huellas SHA-256. SGMM se distribuye sin instalador, copiando el ejecutable. Véase [docs/publicacion.md](docs/publicacion.md).
- Edición > Seleccionar los conectores del nodo (Ctrl+Mayús+C): selecciona las líneas que unen los nodos seleccionados con su padre, sus hijos y sus conexiones libres. Así se llega a un conector con el teclado para cambiar su formato o su etiqueta en el panel, o borrarlo.
- F6 lleva el teclado del lienzo al panel lateral y del panel al lienzo. Los dos atajos se pueden cambiar en Ayuda > Atajos de teclado.

### Cambiado

- Con mapas grandes, seleccionar nodos y moverse por el mapa con las flechas es mucho más rápido: con 2.000 nodos, seleccionar un nodo pasa de unos 40 ms a menos de 2 ms. Al cambiar la selección solo se redibujan los nodos cuyo resalte cambia, y los conectores solo si cambia su propia selección. Cada cambio del mapa dibuja los conectores una vez en lugar de dos.

### Corregido

- Contraste: con el tema oscuro, los textos de ayuda de las ventanas (Opciones, Exportar, editores de tipos, Atajos y Estilos) eran grises sobre fondo oscuro, con un contraste de 3,2:1. Ahora usan el color de texto secundario del tema, con un contraste de 6,1:1 en el tema claro y de 10,1:1 en el oscuro. También se ven bien en los dos temas el mensaje de error de Exportar (antes, 2,9:1 en el oscuro) y el aviso de Estilos (antes, 2,2:1 en el claro).

## [0.16.0] - 2026-12-28

### Añadido

- Herramientas > Opciones tiene un apartado «Experimental» con una biblioteca de prueba de formas de diagrama de flujo: inicio/fin, proceso, decisión y entrada/salida. Al activarla, las formas aparecen en el editor de tipos de nodo; el cambio se aplica al reiniciar SGMM. Sin la opción, los nodos que usan esas formas se dibujan como rectángulos y conservan su forma al guardar.
- Bibliotecas de formas (`.sgmmshapes`): archivos JSON que definen formas de nodo nuevas sin programar, con su contorno y la zona del texto. Véase [docs/formato/bibliotecas-de-formas.md](docs/formato/bibliotecas-de-formas.md). Por ahora solo se usa la biblioteca de prueba incluida.
- Plantillas de nodo, preparadas en el modelo y en el formato pero todavía sin interfaz: una estructura de nodos con atributos (por ejemplo, «responsable») que se replica al insertarla. El texto puede llevar marcadores `{clave}`, que se sustituyen por el valor de cada atributo. Se guardan con el mapa.
- Punto de extensión para la validación de acceso TYPSA, desactivado: hoy SGMM arranca como siempre. Las opciones para activarlo (Microsoft Entra ID, servicio interno de TYPSA o licencia vinculada al equipo) se comparan en el [ADR 0007](docs/adr/0007-validacion-acceso.md).

### Cambiado

- El formato `.tmm` pasa a la versión 1.6 (esquema [tmm-1.6.xsd](docs/formato/tmm-1.6.xsd)), con el elemento opcional `<nodeTemplates>`. Los archivos de versiones anteriores se abren sin avisos. Las versiones anteriores de SGMM abren los archivos 1.6 con un aviso y pierden las plantillas al guardar.

### Corregido

- Con el tema oscuro, los desplegables de Exportar y de la vista previa de impresión se veían en blanco con el texto blanco. También salían con el aspecto claro los botones del diálogo de atajos y el submenú Archivo > Abrir reciente.

## [0.15.0] - 2026-12-27

### Añadido

- Archivo > Imprimir… (Ctrl+P) abre una vista previa propia. En ella se eligen el papel (A4, A3, A5, A2, Carta, Legal o Tabloide), la orientación (automática, vertical u horizontal) y los márgenes en milímetros. El mapa se puede ajustar a una página (se reduce, pero no se amplía por encima del tamaño real) o imprimir a una escala manual, repartido en las páginas que hagan falta. El encabezado (título editable y fecha) y el pie (número de página) son opcionales. «Imprimir…» abre el diálogo de Windows con el papel y la orientación ya elegidos, y deja imprimir solo algunas páginas.
- Archivo > Exportar… (Ctrl+E) guarda el mapa entero o solo la selección:
  - Como imagen PNG, JPG, BMP o TIFF, a la resolución elegida (de 24 a 1200 PPP). El diálogo muestra el tamaño en píxeles. El PNG puede tener el fondo transparente.
  - Como dibujo vectorial SVG, con el texto como texto o convertido en trazados, y con los vínculos a webs y archivos que se pueden pulsar.
  - Como PDF vectorial de una página A4 o A3 (orientación automática, vertical u horizontal y margen a elegir). El mapa se ajusta solo a la página. El texto se puede buscar y copiar, y los vínculos se pueden pulsar: los de webs y archivos abren su destino, y los de otro nodo llevan a él.
- Lo impreso y lo exportado se ve igual que el lienzo, sin la selección ni la cuadrícula. Las ramas plegadas salen plegadas, con su indicador.
- Primera dependencia que se distribuye con la aplicación: PDFsharp-WPF 6.2.4 (licencia MIT), solo para el PDF. Véanse THIRD-PARTY-NOTICES.md y el [ADR 0006](docs/adr/0006-exportacion-pdf.md).

## [0.14.0] - 2026-12-27

### Añadido

- Vínculos en los nodos: a una página web, a una carpeta local o de red (se abre en el Explorador de Windows), a un archivo (se abre con su aplicación predeterminada) o a otro nodo del mapa.
- Insertar > Vínculo… (Ctrl+L): diálogo para elegir la clase de vínculo, con «Examinar…» para buscar el archivo o la carpeta. Si el mapa ya está guardado, la ruta se guarda relativa a la carpeta del `.tmm` (se puede elegir la absoluta). Con un nodo que ya tiene vínculo, el diálogo lo edita.
- Insertar > Abrir vínculo e Insertar > Quitar vínculo.
- Mayús + clic en un nodo abre su vínculo. Un vínculo a otro nodo lo selecciona y lo trae a la vista, y despliega la rama si estaba plegada. Un clic normal sigue seleccionando.
- Los nodos con vínculo llevan un eslabón en la esquina superior derecha. Al dejar el puntero encima, una ayuda muestra el destino completo. Con Mayús pulsada, el puntero es una mano.
- Las direcciones web escritas en el texto de un nodo (`https://…`, `http://…` o `www.…`) se detectan solas y se abren igual que un vínculo.
- Si el archivo o la carpeta de un vínculo no existe, se avisa con la ruta. Antes de abrir un archivo que puede ejecutar programas (`.exe`, `.bat`, `.ps1`, `.vbs`, `.lnk`…) o una dirección que no es una página web normal, se pide confirmación.
- En `SGMM.Core`, el comando `SetNodeLinksCommand` y la clase `LinkTargets` (detección de URL, rutas relativas al mapa, carpetas y ejecutables).

## [0.13.0] - 2026-12-26

### Añadido

- Imágenes en los mapas. Admite PNG, JPG, BMP, GIF (primer fotograma) y SVG básico. Desde el menú Insertar se pueden poner en los nodos seleccionados, como nodo hijo que solo muestra la imagen, o libres en el lienzo. También se puede arrastrar el archivo sobre un nodo o sobre una zona vacía. La imagen se ve encima del texto del nodo y se guarda dentro del archivo `.tmm`.
- Las imágenes se redimensionan manteniendo la proporción, con el tirador de la esquina o con el ancho del panel Propiedades. Otros botones del panel devuelven la imagen a su tamaño original, la cambian por otro archivo o la quitan.
- Herramientas > Opciones…: el tamaño máximo de las imágenes que se insertan (5 MB por defecto) y el tamaño con el que se insertan (240 puntos de lado mayor). Se guarda para el usuario.
- Panel de iconos (pestaña Iconos del panel lateral, o Insertar > Iconos…) con 250 iconos de Tabler Icons. Tiene buscador en español y en inglés, sin tener en cuenta las tildes, y categorías. Un icono se puede asociar a los nodos seleccionados, insertar como nodo hijo o insertar libre en el lienzo. Con doble clic, se asocia o se inserta.
- El icono de un nodo tiene color propio o el del texto, tamaño y posición respecto al texto (a la izquierda, a la derecha, encima o debajo). Se cambian en la sección Icono del panel Propiedades.
- Botón «Descargar biblioteca completa…» del panel de iconos: descarga los más de 5.000 iconos de Tabler Icons desde jsDelivr y los guarda en `%APPDATA%\TYPSA\SGMM\icons`. Cada archivo se comprueba antes de usarlo.
- El archivo guarda una copia de cada icono usado, para que el mapa se vea igual en un equipo que no tenga la biblioteca completa.
- Formato de archivo `.tmm` 1.5: imágenes de los nodos y color, tamaño y posición de los iconos. Los archivos de versiones anteriores se siguen abriendo.
- Atajo Ctrl+Mayús+I para insertar una imagen en el nodo.
- En `SGMM.Core`, `NodeImage`, `Node.Image`, las propiedades `Color`, `Size` y `Placement` de `IconRef` y los comandos `SetNodeImageCommand` y `SetNodeIconCommand`. `AddChildNodeCommand` y `AddFloatingNodeCommand` admiten imagen e icono.

### Cambiado

- Un nodo con imagen o icono se puede dejar sin texto.

## [0.12.0] - 2026-12-26

### Añadido

- Menú Disposición: siete formas de colocar el mapa. Son mapa mental (ramas a izquierda y derecha del nodo central), árbol horizontal, árbol vertical, organigrama, espina de pez (diagrama de Ishikawa), radial (burbujas) y libre. Los nodos de tamaños distintos y las ramas plegadas se colocan sin solaparse, y el mismo mapa queda siempre igual.
- En una disposición automática, el mapa se recoloca solo después de cada cambio: crear, borrar o duplicar nodos, escribir, plegar o cambiar estilos. Cada cambio, con su recolocación, se deshace en un solo paso.
- Arrastrar un nodo en una disposición automática lo cambia de lugar entre sus hermanos según dónde se suelte. En el mapa mental, soltar una rama al otro lado del nodo central la cambia de lado. En la disposición libre, el nodo se queda donde se suelta, como hasta ahora.
- Disposición > Disposición de la rama: una disposición propia para los hijos de los nodos seleccionados (por ejemplo, una espina de pez dentro de un mapa mental, o una rama libre para colocarla a mano).
- Disposición > Reorganizar ahora (Ctrl+Mayús+R): vuelve a colocar el mapa y reparte las ramas del mapa mental entre los dos lados.
- Disposición > Separación entre nodos…: separación horizontal y vertical que deja la disposición automática.
- Los cambios de posición se animan con una transición corta, salvo que las animaciones de Windows estén desactivadas.
- Formato de archivo `.tmm` 1.4: guarda la disposición del mapa y la de cada rama. Los archivos de versiones anteriores se abren con la disposición libre, así que ningún nodo se mueve al abrirlos.
- En `SGMM.Core`, la disposición del mapa (`MindMap.Layout`, `LayoutSettings`) y de las ramas (`Node.BranchLayout`), con los comandos `SetLayoutSettingsCommand` y `SetBranchLayoutCommand`. En `SGMM.Layout`, la interfaz `ILayoutAlgorithm`, los siete algoritmos y `MapLayout`, que los combina en todo el mapa.

### Cambiado

- Un hermano nuevo de una rama situada a la izquierda del nodo central se crea a la izquierda; antes iba siempre a la derecha.

## [0.11.0] - 2026-12-26

### Añadido

- Grupos: Edición > Agrupar (Ctrl+G) rodea los nodos seleccionados con un contorno, y Edición > Desagrupar (Ctrl+Mayús+G) lo quita sin tocar los nodos. Un nodo solo puede estar en un grupo: si se agrupan nodos que ya estaban en otro grupo, ese grupo se funde en el nuevo, en un solo paso de deshacer.
- Un grupo se selecciona, se mueve y se borra como un único objeto: un clic en cualquiera de sus nodos, en su fondo o en su título lo selecciona entero, y el rectángulo de selección también lo toma entero. Con doble clic se entra en el grupo para seleccionar y editar sus nodos uno a uno; Esc o un clic fuera del grupo salen de él. Edición > Quitar del grupo saca del grupo los nodos seleccionados.
- Cada grupo puede tener un título, que se escribe en el panel Propiedades, donde también se elige su tipo.
- Formato > Tipos de grupo…: editor de tipos de grupo con vista previa. Cada tipo define la forma del contorno (rectángulo, rectángulo redondeado, elipse o envolvente ajustada a los nodos), el fondo con transparencia, el color, el grosor y el patrón del borde, el margen y la fuente, el tamaño, el color y la negrita del título.
- Nodos de texto libres: Insertar > Texto, o doble clic en una zona vacía del lienzo, crea un texto sin forma ni borde que no depende de ningún nodo. Se enlaza a un nodo con Alt + arrastrar sobre él, y Edición > Desenlazar vuelve a dejar libre cualquier nodo con sus descendientes.
- Formato de archivo `.tmm` 1.3: guarda los nodos libres, el título de los grupos y las nuevas propiedades de los tipos de grupo (radio de las esquinas y aspecto del título). Los archivos de versiones anteriores se siguen abriendo. Las bibliotecas de estilos pasan a la versión 1.1 del formato `.tmmstyle`.
- En `SGMM.Core`, los nodos libres (`MindMap.FloatingNodes`) y los comandos `AddFloatingNodeCommand`, `DetachNodesCommand`, `GroupNodesCommand`, `UngroupCommand`, `RemoveFromGroupCommand`, `SetGroupTitleCommand`, `SetGroupTypeCommand` y `RemoveGroupTypeCommand`. En `SGMM.Layout`, el cálculo del contorno de los grupos (`GroupOutline`).

### Cambiado

- Al abrir un archivo en el que un nodo está en varios grupos, el nodo se queda solo en el primero y se avisa del cambio.

## [0.10.0] - 2026-12-26

### Añadido

- Panel Propiedades > Formato de la selección: cambia el aspecto de los nodos seleccionados (forma, relleno, color y grosor del borde, color y tamaño del texto, negrita y cursiva) o de los conectores seleccionados (color, grosor, patrón y terminaciones) sin cambiar su tipo. Cada cambio se aplica a todos los seleccionados y se deshace en un paso. El botón «Quitar cambios de formato» devuelve los elementos al aspecto de su tipo.
- En `SGMM.Core`, los comandos `SetNodeStyleOverrideCommand` y `SetConnectorStyleOverrideCommand`, que cambian los cambios locales de estilo de varios nodos o conectores en un solo paso de deshacer.
- Formato > Estilos > Propiedades…: cambia el nombre y la descripción de una biblioteca de Mis estilos. Si era la predeterminada para los mapas nuevos, lo sigue siendo. Los ejemplos y las bibliotecas corporativas no se pueden cambiar.

### Cambiado

- Al crear un nodo, su rama toma el tipo de conector de la rama de su padre, en lugar de ser siempre «Jerárquico». Así una rama con un tipo propio conserva su aspecto al crecer. Los hijos del nodo central siguen usando «Jerárquico».

### Corregido

- Al guardar un mapa no se actualizaba su fecha de modificación. Ahora el archivo guarda la fecha y hora en que se guardó.

## [0.9.0] - 2026-12-26

### Añadido

- Bibliotecas de estilos reutilizables (archivos `.tmmstyle`): un conjunto completo de tipos de nodo, de conector y de grupo más la configuración general, que se puede aplicar a cualquier mapa.
- Formato > Estilos…: lista de bibliotecas con vista previa, guardar el estilo actual del mapa en Mis estilos, aplicar una biblioteca al mapa (también con doble clic), importar, exportar, borrar y marcar una como predeterminada para los mapas nuevos.
- Al aplicar una biblioteca, cada tipo sustituye al tipo del mapa con el mismo nombre (sin distinguir mayúsculas ni tildes) y los que el mapa no tiene se añaden. Los nodos y conectores conservan su tipo y cambian de aspecto. Se deshace en un solo paso.
- Las bibliotecas del usuario se guardan en `%APPDATA%\TYPSA\SGMM\styles`. También se puede configurar una carpeta corporativa compartida, cuyas bibliotecas se ofrecen como solo lectura; si no se configura, se usa la de la variable de entorno `SGMM_ESTILOS_CORPORATIVOS`.
- Tres estilos de ejemplo incluidos: Corporativo TYPSA, Clásico y Alto contraste.
- En `SGMM.Core`, la biblioteca de estilos (`StyleLibrary`) y los comandos `ApplyStyleLibraryCommand`, `AddGroupTypeCommand` y `UpdateGroupTypeCommand`. En `SGMM.Persistence`, la lectura y escritura de bibliotecas (`TmmStyleFile`) y su esquema `tmmstyle-1.0.xsd`.

### Corregido

- En el tema oscuro, las opciones de los desplegables de Formato > Tipos de conector (trazado, patrón, terminaciones y fuente) no se veían. Ahora tienen el mismo aspecto que los de Formato > Tipos de nodo.

## [0.8.0] - 2026-12-26

### Añadido

- Tipos de conector completos: trazado (recto, curvo Bézier, en ángulo con radio de esquina u organigrama), color, grosor, patrón (continuo, discontinuo o punteado), terminaciones de inicio y de fin (ninguna, flecha abierta, flecha cerrada, círculo, rombo o cuadrado) con su tamaño, y fuente, tamaño, negrita, cursiva, color y fondo de la etiqueta. Las ramas y las conexiones libres se dibujan con su tipo.
- Formato > Tipos de conector…: editor con la lista de tipos del mapa, sus propiedades y una vista previa en vivo con una etiqueta de ejemplo. Se pueden crear, duplicar y borrar tipos (las ramas de un tipo borrado pasan a «Jerárquico» y las conexiones libres, a «Relación») y devolver los tipos predeterminados a sus valores. Todos los cambios del editor forman un único paso de deshacer.
- Tipos de conector predeterminados: Jerárquico (ramas) y Relación (conexiones libres, discontinua y con flecha).
- Selección de conectores: clic en la línea o en su etiqueta (Ctrl + clic añade o quita de la selección). Doble clic lleva a escribir su etiqueta.
- Panel lateral Propiedades: tipo del conector seleccionado o, si hay nodos seleccionados, de sus ramas; etiqueta del conector y botón para restablecer su recorrido. También Formato > Aplicar tipo de conector y Formato > Restablecer recorrido del conector. Todo se puede deshacer.
- Las conexiones libres seleccionadas muestran sus puntos de control, que se arrastran para cambiar el recorrido (puntos de paso en las rectas, forma de la curva en las curvas y posición del tramo central en las de ángulo y organigrama).
- Las conexiones libres seleccionadas se borran con Supr (también Edición > Borrar).
- En `SGMM.Core`, comandos para crear, modificar y borrar tipos de conector (`AddConnectorTypeCommand`, `UpdateConnectorTypeCommand`, `RemoveConnectorTypeCommand`), cambiar el tipo, la etiqueta y los puntos de control de los conectores (`SetConnectorTypeCommand`, `SetConnectorLabelCommand`, `SetConnectorControlPointsCommand`) y borrar conexiones libres (`DeleteFreeConnectorsCommand`). En `SGMM.Layout`, el cálculo del trazado de los conectores (`ConnectorRouter`).

### Cambiado

- Formato de archivo 1.2: nuevos atributos opcionales en los tipos de conector, trazado de organigrama y nuevas terminaciones. Los archivos 1.0 y 1.1 se abren sin avisos y se convierten: los tipos de conector predeterminados que no se habían cambiado toman el aspecto nuevo (el mismo con el que ya se dibujaban) y la flecha pasa a «flecha cerrada». Las versiones anteriores de SGMM abren los archivos 1.2 con un aviso.
- El tipo de conector «Rama» se llama ahora «Jerárquico».
- Al mover a la vez los dos nodos de una conexión, sus puntos de control se mueven con ellos.

### Corregido

- En el tema oscuro (también con «Como Windows» si Windows está en modo oscuro), los iconos y los textos de la barra de herramientas salían casi negros y no se veían. Ahora usan el color de texto del tema; los botones desactivados se ven atenuados.

## [0.7.0] - 2026-12-26

### Añadido

- Tipos de nodo completos: forma (rectángulo, rectángulo redondeado con su radio, elipse, círculo, hexágono, rombo, paralelogramo, cápsula, subrayado o sin borde), color, grosor y estilo del borde (continuo, discontinuo o punteado), fondo sólido o degradado (vertical u horizontal), sombra, márgenes interiores, fuente, tamaño, color, negrita, cursiva y alineación del texto, y tamaño mínimo y ancho máximo. Si el texto no cabe en el ancho máximo, pasa a la línea siguiente.
- Formato > Tipos de nodo…: editor con la lista de tipos del mapa, sus propiedades y una vista previa en vivo con un texto de ejemplo. Se pueden crear, duplicar y borrar tipos (los nodos de un tipo borrado pasan a «Secundario») y devolver los tipos predeterminados a sus valores. Al cambiar un tipo cambian todos los nodos que lo usan. Todos los cambios del editor forman un único paso de deshacer.
- Tipos predeterminados: Central, Principal (hijos del nodo central), Secundario (el resto de niveles) y Texto plano. Los nodos nuevos y los que se reconectan toman el tipo de su nivel.
- Panel lateral Propiedades: muestra el tipo de los nodos seleccionados y permite cambiarlo; también Formato > Aplicar tipo. Se puede deshacer.
- Formato > Configuración general…: color de fondo del lienzo, cuadrícula (separación y color), tema claro u oscuro de la interfaz (o el de Windows) y color con el que se resaltan los nodos seleccionados. Se guarda con el mapa y se puede deshacer.
- Selector de color con paleta rápida, código hexadecimal (`#RRGGBB` o `#RRGGBBAA`) y el selector de colores de Windows.
- Las formas se dibujan con un registro de formas, preparado para añadir bibliotecas de formas en versiones posteriores. Un archivo con una forma que este equipo no tiene se abre igual: el nodo se dibuja como un rectángulo y conserva su forma al guardar.
- En `SGMM.Core`, comandos para cambiar el tipo de los nodos (`SetNodeTypeCommand`), crear, modificar y borrar tipos (`AddNodeTypeCommand`, `UpdateNodeTypeCommand`, `RemoveNodeTypeCommand`) y cambiar la configuración general (`SetGeneralSettingsCommand`).

### Cambiado

- Formato de archivo 1.1: nuevos atributos opcionales en los tipos de nodo y color de selección en la configuración. Los archivos 1.0 se abren sin avisos y se convierten: los tipos predeterminados que no se habían cambiado toman el aspecto nuevo y los hijos del nodo central pasan al tipo Principal. Las versiones anteriores de SGMM abren los archivos 1.1 con un aviso.
- La interfaz usa el tema Fluent de Windows (claro, oscuro o el de Windows).
- El antiguo submenú Formato > Tipo de nodo se llama ahora Formato > Clase de nodo (nodo estándar o texto simple).
- El tipo «Estándar» se llama ahora «Secundario».

## [0.6.0] - 2026-12-23

### Añadido

- Ventana Ayuda > Atajos de teclado (Ctrl+Mayús+L): lista de todos los comandos por categoría con su atajo, buscador (por nombre, categoría o atajo, sin distinguir mayúsculas ni tildes) y cambio de atajos. Al pulsar una combinación se avisa si ya la usa otro comando y, si se asigna, se le quita a ese comando. También se pueden añadir atajos alternativos, quitar los de un comando y volver a los de por defecto. Los cambios se aplican al aceptar.
- Los atajos cambiados se guardan en `%APPDATA%\TYPSA\SGMM\keymap.xml`. Solo se guardan los que difieren de los de por defecto.
- Atajos por defecto parecidos a los de XMind y MindManager: Tab (hijo), Enter (hermano), F2 (editar), Supr (borrar), Ctrl+D (duplicar), Ctrl+0 (ajustar a la ventana), Ctrl+más y Ctrl+menos (zoom, también con el teclado numérico), flechas (navegar entre nodos) y Espacio (plegar y desplegar). Ctrl+G, Ctrl+Mayús+G, Ctrl+L, Ctrl+P y Ctrl+E quedan reservados para agrupar, desagrupar, insertar un vínculo, imprimir y exportar, que llegarán en versiones posteriores; sus opciones ya aparecen, desactivadas, en los menús.
- Edición > Duplicar (Ctrl+D): copia los nodos seleccionados con todos sus descendientes y los coloca debajo del original. Se copian también sus estilos, enlaces y conexiones internas.
- Ver > Plegar o desplegar rama (Espacio): oculta o vuelve a mostrar los descendientes de los nodos seleccionados. Un nodo plegado muestra un círculo con el número de nodos ocultos; al pulsarlo, la rama se despliega. Mantener Espacio y arrastrar sigue desplazando el lienzo.
- Ver > Ir a (flechas): izquierda y derecha suben al padre o bajan al hijo según el lado del mapa, y arriba y abajo pasan al hermano o, si no hay, al nodo más cercano. El lienzo se desplaza para que se vea el nodo elegido.
- En `SGMM.Core`, comandos para duplicar nodos (`DuplicateNodesCommand`) y plegar o desplegar ramas (`SetCollapsedCommand`), y la consulta `MindMap.IsHidden`. En `SGMM.Layout`, la navegación con flechas (`NodeNavigation`).

### Cambiado

- Todos los atajos de teclado están en un único registro de comandos y cada opción de menú muestra su atajo actual, también después de cambiarlo.
- Al crear un hijo de un nodo plegado, o al reconectar nodos a él, la rama se despliega en el mismo paso de deshacer.
- Seleccionar todo (Ctrl+A) solo selecciona los nodos visibles.

## [0.5.0] - 2026-12-23

### Añadido

- Borrar los nodos seleccionados con Supr (también en Edición > Borrar y en la barra de herramientas). Se borran con todos sus descendientes, sus conexiones y los enlaces que apuntaban a ellos. Si el borrado afecta a más de 10 nodos, se pide confirmación. Después queda seleccionado el padre.
- Reconectar nodos a otro padre de dos maneras: con Alt + arrastrar sobre el nuevo padre, que se resalta en verde si la reconexión es válida y en rojo si no; o con Edición > Reconectar a… (Ctrl+R) y un clic en el nuevo padre (Esc cancela). Los nodos se mueven con su subárbol y se colocan junto al nuevo padre. No se permite colgar un nodo de sí mismo ni de sus descendientes.
- Conexiones libres entre dos nodos cualesquiera, con Ctrl + arrastrar desde el borde de un nodo hasta otro. Se ve la línea mientras se arrastra y no se repite una conexión que ya existe.
- Formato > Tipo de nodo: convertir los nodos seleccionados en texto simple o en nodos estándar.
- Todo lo anterior se puede deshacer y rehacer, y marca el documento como modificado.
- En `SGMM.Core`, comandos para borrar nodos (`DeleteNodesCommand`), reconectarlos (`ReparentNodeCommand`), crear conexiones libres (`AddFreeConnectorCommand`) y cambiar su clase (`SetNodeKindCommand`). Transacciones en el historial (`UndoRedoStack.BeginTransaction`): varios comandos forman un único paso de deshacer.

### Cambiado

- Al cambiar el texto del nodo central cambia también el título del mapa.

## [0.4.0] - 2026-12-23

### Añadido

- Ventana principal con menú (Archivo, Edición, Ver, Insertar, Formato, Disposición y Ayuda), barra de herramientas, lienzo, panel de propiedades (vacío por ahora) y barra de estado con el número de nodos, la selección y el zoom.
- Lienzo infinito: desplazamiento con el botón central, con Espacio + arrastrar o con la rueda (Mayús + rueda en horizontal), zoom con Ctrl + rueda centrado en el puntero, Acercar, Alejar, Tamaño real y Ajustar a la ventana (Ctrl+0).
- Dibujo ligero de nodos y ramas, fluido con mapas de 500 nodos. Por ahora todos los nodos usan un estilo fijo.
- Selección con clic, Ctrl + clic y rectángulo de selección; Seleccionar todo (Ctrl+A).
- Mover nodos arrastrándolos: se mueven con todos sus descendientes.
- Edición del texto en el propio nodo con doble clic o F2: Enter confirma, Esc cancela y Mayús + Enter añade una línea.
- Crear un nodo hijo con Tab y un hermano con Enter. El nodo nuevo se coloca junto a su padre sin taparse con los demás y queda listo para escribir.
- Deshacer y rehacer (Ctrl+Z, Ctrl+Y) de la creación de nodos, los cambios de texto y los movimientos.
- Archivo > Nuevo, Abrir, Guardar, Guardar como y Abrir reciente (los 10 últimos archivos; los que ya no existen se quitan de la lista). Antes de cerrar, abrir otro mapa o crear uno nuevo, se pregunta si se quieren guardar los cambios.
- Al abrir un archivo con partes que no se reconocen, se muestra la lista de avisos de la lectura tolerante.
- Mapas de ejemplo en `samples/`: `ejemplo.tmm` y `rendimiento-500-nodos.tmm`.
- En `SGMM.Core`, sistema de comandos que se pueden deshacer: historial de deshacer y rehacer con punto de guardado (`UndoRedoStack`), comandos compuestos (`CompositeCommand`) y los comandos para crear un nodo hijo (`AddChildNodeCommand`), cambiar su texto (`SetNodeTextCommand`) y moverlo con sus descendientes (`MoveNodesCommand`).
- En `SGMM.Layout`, colocación inicial de los nodos nuevos junto a su padre (`NewNodePlacement`).

## [0.3.0] - 2026-12-23

### Añadido

- Formato de archivo propio `.tmm` (TYPSA Mind Map), versión 1.0: un paquete ZIP con `manifest.xml`, `map.xml`, `styles.xml` y la carpeta `assets/` para imágenes incrustadas. Las partes son XML legibles con espacio de nombres propio. Se describe en `docs/formato/README.md` y en el esquema `docs/formato/tmm-1.0.xsd`.
- Guardado seguro: se escribe primero un archivo temporal y solo se sustituye el original si el temporal se ha escrito y comprobado bien.
- Lectura tolerante: lo que el archivo tiene y no se reconoce, o no es coherente, se ignora o se corrige con un aviso, y se conserva el resto del mapa.
- Avisos claros cuando un archivo está dañado, le falta una parte obligatoria o es de una versión del formato que no se puede abrir.
- Preparada la migración entre versiones del formato (`IFormatMigrator`).
- Reconstrucción de un mapa completo a partir de su descripción (`MindMap.ToSnapshot` y `MindMap.Restore`), comprobando todas las reglas del modelo.

### Corregido

- Caracteres mal codificados en los comentarios y en los mensajes de error de `MindMap` (por ejemplo, «sÃ­ mismo» en lugar de «sí mismo»).

## [0.2.0] - 2026-12-22

### Añadido

- Cambios locales de estilo: cada nodo y cada conector (también las ramas) pueden sobrescribir propiedades de su estilo sin cambiar la paleta.
- Consulta del estilo con el que se dibuja un nodo o un conector (`GetEffectiveStyle`).
- Forma hexagonal para nodos y grupos.

### Cambiado

- Cada mapa tiene su propia paleta de estilos (`MindMap.Palette`) y sus ajustes generales (`MindMap.Settings`), en lugar de hacer referencia a una biblioteca de estilos compartida.
- Al borrar un nodo también se borran los enlaces de otros nodos que apuntaban a él.
- Los grupos solo pueden contener nodos.
- Los enlaces se crean con `LinkRef.ToNode` o `LinkRef.ToExternal`.
- ADR 0002 revisado con las decisiones de alcance del responsable del proyecto.

### Eliminado

- Iconos e imágenes sueltos en el lienzo (`FreeElement`, `FreeIcon`, `FreeImage`).
- Imagen dentro de los nodos. Los nodos conservan el icono.
- Bibliotecas de formas (`ShapeRef`) y forma de cápsula. La forma pasa a ser una lista cerrada (`ShapeKind`).
- Biblioteca de estilos compartida (`StyleLibrary`).

## [0.1.0] - 2026-12-22

### Añadido

- Modelo de dominio en `SGMM.Core`: mapa (`MindMap`) con un nodo central único, nodos, conectores jerárquicos y libres, grupos, iconos e imágenes sueltos, y biblioteca de estilos (`StyleLibrary`) con tipos de nodo, conector y grupo y ajustes generales.
- Reglas de negocio del mapa: el nodo central no se puede borrar; al borrar un nodo se borran sus descendientes, sus conectores y los grupos que se quedan vacíos; al cambiar un nodo de padre no se pueden crear ciclos.
- Consultas de hijos, descendientes, ruta hasta el nodo central y profundidad.
- ADR 0002 sobre el modelo de dominio y sus puntos de extensión (bibliotecas de formas y nodos personalizados).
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

[Sin publicar]: https://github.com/Xema-Pastor/SGMM/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.16.0...v1.0.0
[0.16.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.15.0...v0.16.0
[0.15.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.14.0...v0.15.0
[0.14.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.13.0...v0.14.0
[0.13.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.12.0...v0.13.0
[0.12.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.11.0...v0.12.0
[0.11.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.10.0...v0.11.0
[0.10.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.9.0...v0.10.0
[0.9.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.8.0...v0.9.0
[0.8.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.7.0...v0.8.0
[0.7.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.6.0...v0.7.0
[0.6.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.5.0...v0.6.0
[0.5.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/Xema-Pastor/SGMM/compare/v0.0.1...v0.1.0
[0.0.1]: https://github.com/Xema-Pastor/SGMM/releases/tag/v0.0.1
