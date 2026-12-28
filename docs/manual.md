# Manual de usuario de SGMM

SGMM (Sistema de Gestión de Mapas Mentales) es la aplicación de TYPSA para crear mapas mentales, árboles, organigramas y diagramas sencillos. Este manual explica cómo hacer las tareas más habituales.

> Casi todo lo que se hace en el mapa se puede deshacer con **Ctrl+Z** y rehacer con **Ctrl+Y**.

## 1. Qué es SGMM y qué necesita

- **Sistema**: Windows 10 o Windows 11 de 64 bits.
- **Instalación**: no hay instalador. SGMM se distribuye como un único archivo, `SGMM.exe`. Cópielo en una carpeta de su equipo (por ejemplo, en *Documentos* o en el escritorio) y ábralo con doble clic. No necesita instalar nada más.
- **Archivos**: los mapas se guardan con la extensión `.tmm`. Un archivo `.tmm` lleva dentro todo lo necesario (estilos, imágenes e iconos), así que se puede enviar o copiar a otro equipo y se verá igual.
- **Uso**: SGMM es de uso interno exclusivo de TYPSA.

Para abrir un mapa al arrancar, también puede arrastrar el archivo `.tmm` sobre `SGMM.exe`.

## 2. Primeros pasos

### La ventana

| Zona | Para qué sirve |
|---|---|
| **Menús** | Archivo, Edición, Ver, Insertar, Formato, Disposición, Herramientas y Ayuda. Cada opción muestra su atajo de teclado. |
| **Barra de herramientas** | Nuevo, Abrir, Guardar, Deshacer, Rehacer, Hijo, Hermano, Borrar, Alejar, Acercar y Ajustar a la ventana. |
| **Lienzo** | La zona central, donde se dibuja y se edita el mapa. No tiene límites: se puede desplazar en cualquier dirección. |
| **Panel lateral** | A la derecha, con dos pestañas: **Propiedades** (tipo, formato, imagen e icono de lo seleccionado) e **Iconos** (biblioteca de iconos). Su ancho se cambia arrastrando el borde. |
| **Barra de estado** | Abajo: lo seleccionado, avisos del gesto en curso, el número de nodos y el zoom. |

El título de la ventana muestra el nombre del mapa. Un asterisco (`*`) indica que hay cambios sin guardar.

### Crear, abrir y guardar

| Tarea | Cómo |
|---|---|
| Mapa nuevo | **Archivo > Nuevo** (Ctrl+N). Empieza con un nodo central y con el estilo predeterminado (véase [Estilos](#estilos-bibliotecas)). |
| Abrir un mapa | **Archivo > Abrir…** (Ctrl+O) y elija un archivo `.tmm`. |
| Abrir uno reciente | **Archivo > Abrir reciente**: los 10 últimos. Los que ya no existen se quitan de la lista. |
| Guardar | **Archivo > Guardar** (Ctrl+S). La primera vez pide nombre y carpeta. |
| Guardar con otro nombre | **Archivo > Guardar como…** (Ctrl+Mayús+S). |
| Salir | **Archivo > Salir** (Alt+F4). |

Si hay cambios sin guardar, SGMM pregunta antes de cerrar, abrir otro mapa o crear uno nuevo.

Al abrir un archivo de una versión anterior de SGMM, se convierte solo. Si el archivo tiene algún problema, SGMM abre lo que puede y muestra un aviso con lo que ha corregido.

### Moverse por el lienzo

| Acción | Cómo |
|---|---|
| Desplazarse | Arrastrar con el botón central del ratón, o mantener **Espacio** y arrastrar. |
| Desplazarse en vertical u horizontal | Rueda del ratón; **Mayús + rueda** para horizontal. |
| Zoom | **Ctrl + rueda** (se centra en el puntero), **Ver > Acercar** (Ctrl++) y **Ver > Alejar** (Ctrl+-). Del 10 % al 400 %. |
| Ver todo el mapa | **Ver > Ajustar a la ventana** (Ctrl+0). |
| Tamaño real | **Ver > Tamaño real (100 %)**. |

## 3. Trabajar con nodos

### Crear nodos

| Tarea | Cómo |
|---|---|
| Nodo hijo | Seleccione un nodo y pulse **Tab** (o **Insertar > Nodo hijo**, o el botón **Hijo**). |
| Nodo hermano | Seleccione un nodo y pulse **Enter** (o **Insertar > Nodo hermano**, o el botón **Hermano**). |
| Texto libre | Doble clic en una zona vacía del lienzo, o **Insertar > Texto** (aparece en el centro de la ventana). Es un texto sin forma ni borde, sin rama, que se coloca donde se quiera. |

Al crear un nodo, se empieza a escribir su texto directamente.

### Editar el texto

- Doble clic en el nodo, o selecciónelo y pulse **F2** (**Edición > Editar texto**).
- **Enter** confirma. **Mayús + Enter** añade una línea. **Esc** cancela.
- **Tab** confirma y crea un hijo del nodo, para seguir escribiendo.
- Hacer clic fuera del cuadro también confirma.

### Seleccionar

- **Clic** en un nodo lo selecciona. **Ctrl + clic** lo añade o lo quita de la selección.
- Arrastrar desde una zona vacía dibuja un **rectángulo de selección**.
- **Edición > Seleccionar todo** (Ctrl+A).
- **Esc** vacía la selección.

### Navegar con el teclado

Con un nodo seleccionado, las **flechas** llevan al nodo de arriba, de abajo, de la izquierda o de la derecha (**Ver > Ir a**). El lienzo se desplaza para que el nodo se vea.

- **Ctrl+Mayús+C** (**Edición > Seleccionar los conectores del nodo**) selecciona las líneas del nodo: la que lo une con su padre, las de sus hijos y sus conexiones libres. Después se pueden cambiar en el panel **Propiedades** o borrar con **Supr** (solo las conexiones libres).
- **F6** lleva el teclado del lienzo al panel lateral, y del panel al lienzo. En el lienzo, Tab crea un nodo hijo, así que no sirve para salir de él.
- Las etiquetas del panel tienen una letra subrayada: **Alt + esa letra** lleva directamente a su control (por ejemplo, Alt+N al tipo de nodo).
- En los cuadros de número o de texto del panel, **Intro** aplica lo escrito y vuelve al lienzo, y **Esc** lo descarta.

### Mover y reordenar

- Arrastre un nodo para moverlo. Se mueve con todos sus descendientes.
- Con una disposición automática (véase el [apartado 7](#7-disposición-automática)), arrastrar un nodo lo cambia de lugar entre sus hermanos.

### Cambiar de padre (reconectar)

- **Alt + arrastrar** el nodo sobre su nuevo padre. El destino se resalta en verde si es válido y en rojo si no (por ejemplo, un nodo no puede colgar de uno de sus propios descendientes).
- O bien **Edición > Reconectar a…** (Ctrl+R) y haga clic en el nuevo padre. **Esc** o un clic fuera de los nodos cancela.
- **Edición > Desenlazar** separa los nodos de su padre: quedan libres en el lienzo, con sus descendientes. Para volver a enlazarlos, Alt + arrastrar sobre un nodo.

### Plegar y desplegar ramas

- Seleccione el nodo y pulse **Espacio** (**Ver > Plegar o desplegar rama**). Los descendientes se ocultan y aparece un círculo con el número de nodos ocultos.
- Clic en ese círculo para desplegar la rama.

### Duplicar y borrar

- **Edición > Duplicar** (Ctrl+D) copia los nodos seleccionados con todos sus descendientes.
- **Edición > Borrar** (Supr) borra los nodos seleccionados y sus descendientes. Si son más de 10 nodos, SGMM pide confirmación. El nodo central no se puede borrar.

### Nodo estándar o texto simple

**Formato > Clase de nodo** convierte los nodos seleccionados en **Nodo estándar** (con forma y borde) o en **Texto simple** (solo el texto).

## 4. Conectores y conexiones libres

Hay dos clases de conectores:

- **Ramas**: unen cada nodo con su padre. Se crean y se borran con los nodos.
- **Conexiones libres**: relacionan dos nodos cualesquiera, aunque estén en ramas distintas.

| Tarea | Cómo |
|---|---|
| Crear una conexión libre | **Ctrl + arrastrar** desde el **borde** de un nodo hasta otro nodo. Con Ctrl pulsado, el cursor cambia a una cruz sobre el borde. |
| Seleccionar un conector | Clic en la línea o en su etiqueta. Ctrl + clic añade otro. Con el teclado: seleccione el nodo y pulse **Ctrl+Mayús+C**. |
| Poner una etiqueta | Doble clic en la línea y escriba la etiqueta en el panel **Propiedades** (cuadro **Etiqueta**). Intro la aplica. |
| Cambiar el recorrido | Seleccione una conexión libre y arrastre sus puntos de control. |
| Volver al recorrido automático | **Formato > Restablecer recorrido del conector**, o el botón **Restablecer recorrido** del panel. |
| Borrar una conexión libre | Selecciónela y pulse **Supr**. |

## 5. Grupos

Un grupo rodea varios nodos con un contorno y, si se quiere, un título. Cada nodo puede estar en un solo grupo.

| Tarea | Cómo |
|---|---|
| Agrupar | Seleccione los nodos y pulse **Ctrl+G** (**Edición > Agrupar**). Si alguno ya estaba en un grupo, ese grupo se une al nuevo. |
| Desagrupar | Seleccione el grupo y pulse **Ctrl+Mayús+G** (**Edición > Desagrupar**). Los nodos no cambian. |
| Seleccionar el grupo | Clic en un nodo del grupo, en su fondo o en su título. Se mueve y se borra entero. |
| Trabajar dentro del grupo | Doble clic en un nodo del grupo para seleccionar sus nodos uno a uno. **Esc** o un clic fuera sale del grupo. |
| Sacar nodos de un grupo | Entre en el grupo, seleccione los nodos y use **Edición > Quitar del grupo**. |
| Poner un título | Con el grupo seleccionado, escriba en **Título** en el panel **Propiedades**. Vacío, el grupo no tiene título. |

## 6. Formato

El aspecto del mapa se basa en **tipos**: cada nodo, conector y grupo tiene un tipo, y al cambiar el tipo cambian a la vez todos los elementos que lo usan. Además, se puede retocar un elemento suelto (véase [Formato de la selección](#formato-de-la-selección)).

### Tipos de nodo

**Formato > Tipos de nodo…** abre el editor. Los tipos predeterminados son **Central**, **Principal** (hijos del nodo central), **Secundario** (el resto) y **Texto plano**.

- Botones **Nuevo**, **Duplicar**, **Borrar** y **Restablecer** (devuelve un tipo predeterminado a sus valores originales). Los tipos predeterminados no se pueden borrar; al borrar uno propio, sus nodos pasan a «Secundario».
- Propiedades: forma (rectángulo, rectángulo redondeado, elipse, círculo, hexágono, rombo, paralelogramo, cápsula, subrayado o sin borde), radio de las esquinas, borde, sombra, relleno sólido o degradado, márgenes interiores, fuente, tamaño, color, negrita, cursiva, alineación, tamaño mínimo y ancho máximo.
- Si el texto supera el ancho máximo, pasa a la línea siguiente.
- La **vista previa** muestra el resultado; puede escribir un texto de ejemplo largo para ver el ajuste de línea.
- **Aceptar** aplica todos los cambios como un único paso de deshacer.

Para cambiar el tipo de los nodos seleccionados: desplegable **Tipo de nodo** del panel **Propiedades**, o **Formato > Aplicar tipo**.

### Tipos de conector

**Formato > Tipos de conector…** funciona igual. Los predeterminados son **Jerárquico** (ramas) y **Relación** (conexiones libres).

- Trazado: recto, curvo, en ángulo u organigrama.
- Línea: color, grosor y patrón (continuo, discontinuo o punteado).
- Terminaciones de inicio y de fin: ninguna, flecha abierta, flecha cerrada, círculo, rombo o cuadrado, con su tamaño.
- Etiqueta: fuente, tamaño, negrita, cursiva, color y fondo.

Para aplicarlo: desplegable del panel **Propiedades** o **Formato > Aplicar tipo de conector**. Si hay nodos seleccionados (y no conectores), el tipo se aplica a sus ramas. Las ramas nuevas toman el tipo de la rama de su padre.

### Tipos de grupo

**Formato > Tipos de grupo…**: forma del contorno (rectángulo, rectángulo redondeado, elipse o envolvente ajustada, que sigue el contorno de los nodos), margen, fondo (admite transparencia), borde y aspecto del título. El predeterminado se llama **Grupo**. El tipo de un grupo se cambia en el panel **Propiedades**.

### Configuración general

**Formato > Configuración general…**:

- **Lienzo**: color de fondo y cuadrícula (mostrarla, separación y color).
- **Interfaz**: tema (**Como Windows**, **Claro** u **Oscuro**) y color de selección.
- **Valores predeterminados** devuelve los valores de fábrica.

La configuración general se guarda **con el mapa**, incluido el tema. Por eso, al abrir un mapa, la interfaz puede cambiar a claro u oscuro.

### Estilos (bibliotecas)

Una biblioteca de estilos reúne los tipos de nodo, de conector y de grupo y la configuración general, para reutilizarlos en otros mapas. **Formato > Estilos…** muestra:

- **Ejemplos incluidos**: Corporativo TYPSA, Clásico y Alto contraste.
- **Mis estilos**: las bibliotecas propias.
- **Carpeta corporativa**: bibliotecas comunes de TYPSA en una carpeta compartida (botón **Cambiar…**). Son de solo lectura.

| Tarea | Cómo |
|---|---|
| Aplicar un estilo al mapa | Selecciónelo y pulse **Aplicar al mapa** (o doble clic). Los tipos con el mismo nombre se sustituyen y se añaden los que falten; no se borra nada. Se puede deshacer. |
| Guardar el estilo del mapa actual | Escriba nombre y descripción en **Guardar el estilo actual del mapa** y pulse **Guardar en Mis estilos**. |
| Elegir el estilo de los mapas nuevos | Marque la biblioteca como predeterminada (estrella ★). |
| Compartir un estilo | **Exportar…** guarda un archivo `.tmmstyle`; **Importar…** lo copia en Mis estilos. |
| Renombrar o borrar | **Propiedades…** y **Borrar** (solo en Mis estilos). |

El estilo se copia en el mapa al aplicarlo: aunque después se borre o cambie la biblioteca, el mapa no cambia.

### Formato de la selección

En el panel **Propiedades**, la sección **Formato de la selección** retoca solo los elementos seleccionados, sin cambiar su tipo:

- **Nodos**: forma, relleno, borde, grosor del borde, color y tamaño de letra, negrita y cursiva.
- **Conectores**: color, grosor, patrón y terminaciones de origen y destino.

Los números se aplican con **Intro** o al salir del cuadro. **Quitar cambios de formato** devuelve los elementos al aspecto de su tipo.

## 7. Disposición automática

El menú **Disposición** coloca los nodos de forma automática.

- **Disposición del mapa**: Libre, Mapa mental, Árbol horizontal, Árbol vertical, Organigrama, Espina de pez o Radial (burbujas). Los mapas nuevos empiezan en **Libre**, donde cada nodo queda donde se pone.
- Con una disposición automática, el mapa se recoloca solo tras cada cambio y los movimientos se animan. Arrastrar un nodo lo cambia de lugar entre sus hermanos.
- **Disposición de la rama**: da a los hijos de los nodos seleccionados una disposición propia, distinta de la del mapa. Para colocar a mano una parte del mapa, póngale a esa rama la disposición **Libre**.
- **Reorganizar ahora** (Ctrl+Mayús+R): vuelve a colocar todo el mapa y reparte las ramas del mapa mental entre los dos lados.
- **Separación entre nodos…**: espacio horizontal y vertical entre nodos.

Los textos e imágenes libres no se mueven con la disposición.

## 8. Imágenes, iconos y vínculos

### Imágenes

Formatos admitidos: PNG, JPG, BMP, GIF y SVG.

| Tarea | Cómo |
|---|---|
| Imagen en un nodo | **Insertar > Imagen en el nodo…** (Ctrl+Mayús+I), o arrastre el archivo sobre el nodo. |
| Imagen como nodo hijo | **Insertar > Imagen como nodo hijo…**. |
| Imagen suelta | **Insertar > Imagen libre…**, o arrastre el archivo a una zona vacía del lienzo. |
| Cambiar el tamaño | Arrastre el tirador de la esquina de la imagen, o escriba el **Ancho** en el panel **Propiedades** (sección **Imagen**). El alto sigue la proporción. |
| Otras acciones | En la sección **Imagen** del panel: **Tamaño original**, **Cambiar…** y **Quitar**. |

Las imágenes se guardan dentro del `.tmm`. El tamaño máximo se configura en **Herramientas > Opciones** (véase el [apartado 10](#10-opciones)).

### Iconos

La pestaña **Iconos** del panel lateral (**Insertar > Iconos…**) tiene unos 250 iconos.

1. Busque por nombre o palabra clave, en español o en inglés (por ejemplo, «casa», «alerta» o «user»), o elija una categoría.
2. Seleccione el icono y pulse:
   - **Asociar al nodo**: lo pone en los nodos seleccionados.
   - **Como nodo hijo**: crea un hijo que solo muestra el icono.
   - **Libre**: icono suelto en el centro de la ventana.

   Doble clic en un icono lo asocia a los nodos seleccionados o, si no hay ninguno, lo inserta libre.

En **Propiedades > Icono** se cambian el tamaño, la posición respecto al texto y el color (o se usa el del texto del nodo). **Quitar el icono** lo elimina.

**Descargar biblioteca completa…** descarga de internet el resto de la colección de iconos (Tabler Icons). Los mapas guardan una copia de los iconos que usan, así que se ven igual en equipos sin la biblioteca completa.

### Vínculos

Un nodo puede abrir una página web, una carpeta, un archivo u otro nodo del mapa.

1. Seleccione el nodo y use **Insertar > Vínculo…** (Ctrl+L).
2. Elija **Página web**, **Carpeta**, **Archivo** o **Nodo del mapa** y escriba la dirección o pulse **Examinar…**. Para un nodo, búsquelo en la lista.
3. Si el mapa ya está guardado, puede marcar **Guardar la ruta relativa al archivo del mapa**: así los vínculos siguen funcionando si mueve la carpeta del proyecto entera.

Los nodos con vínculo muestran un eslabón en la esquina. Al pasar el ratón por encima, se ve el destino.

- **Abrir**: **Mayús + clic** en el nodo, o **Insertar > Abrir vínculo**. Un vínculo a otro nodo lo selecciona y despliega su rama.
- **Quitar**: **Insertar > Quitar vínculo**.
- Las direcciones web escritas en el texto del nodo también se abren con Mayús + clic.

Por seguridad, SGMM pide confirmación antes de abrir un programa o un tipo de vínculo poco habitual.

## 9. Imprimir y exportar

### Imprimir

**Archivo > Imprimir…** (Ctrl+P) abre una vista previa donde se eligen:

- **Papel**: tamaño (A4, A3, A5, A2, Carta, Legal o Tabloide) y orientación.
- **Márgenes** en milímetros.
- **Escala**: **Ajustar a una página** o una escala manual. Si el mapa no cabe, se reparte en varias páginas.
- **Encabezado y pie**: título, fecha y número de página.

**Imprimir…** abre el diálogo de Windows para elegir la impresora y las páginas.

### Exportar

**Archivo > Exportar…** (Ctrl+E) guarda el mapa entero o **solo la selección** en otro formato:

| Formato | Uso |
|---|---|
| **PNG** | Imagen para documentos y presentaciones. Admite fondo transparente. |
| **JPG** | Imagen comprimida, más ligera. |
| **BMP** / **TIFF** | Imagen sin comprimir / para imprenta. |
| **SVG** | Dibujo vectorial que se amplía sin perder calidad. Opción de convertir el texto en trazados. |
| **PDF** | Documento vectorial de una página A4 o A3. El texto se puede buscar y los vínculos se pueden pulsar. |

En las imágenes se elige la **resolución** (96 PPP es el tamaño de pantalla; 300 PPP, calidad de imprenta).

Lo impreso y lo exportado se ve como el lienzo, sin la selección ni la cuadrícula. Las ramas plegadas salen plegadas.

## 10. Opciones

**Herramientas > Opciones…** guarda preferencias para su usuario, válidas para todos los mapas:

- **Imágenes**: tamaño máximo de una imagen (en MB) y lado con el que se insertan (las más grandes se reducen; después se pueden redimensionar).
- **Recuperación automática**: cada cuántos minutos se guarda una copia de recuperación, o desactivarla (véase el [apartado 11](#11-recuperación-automática)).
- **Experimental**: **Formas de diagrama de flujo** (inicio/fin, proceso, decisión y entrada/salida). Con esta opción, las formas aparecen en el editor de tipos de nodo. El cambio se aplica la próxima vez que abra SGMM. Son funciones en pruebas: pueden cambiar o desaparecer en versiones futuras.

## 11. Recuperación automática

Mientras un mapa tiene cambios sin guardar, SGMM guarda una **copia de recuperación** cada 5 minutos. El intervalo se cambia, o la función se desactiva, en **Herramientas > Opciones**, apartado **Recuperación automática**.

- La copia va a una carpeta de su usuario (`%LOCALAPPDATA%\TYPSA\SGMM\Recuperacion`). **No sustituye a su archivo**.
- Si SGMM se cierra de forma inesperada (corte de luz, bloqueo del equipo o fin de tarea), al volver a abrirlo pregunta si quiere recuperar el mapa:
  - **Sí** abre la copia;
  - **No** la borra;
  - **Cancelar** la conserva y vuelve a preguntar la próxima vez.
- El mapa recuperado se abre **con cambios sin guardar**. Si ya tenía archivo, **Archivo > Guardar** lo sustituye por lo recuperado; si prefiere conservar las dos versiones, use **Guardar como…**.
- Si tenía varias ventanas de SGMM abiertas, cada una guarda su propia copia, y SGMM las ofrece de una en una en los arranques siguientes.
- Al cerrar SGMM con normalidad, las copias de recuperación se borran.

La recuperación es una red de seguridad: **guarde a menudo** (Ctrl+S) de todos modos.

## 12. Atajos de teclado

Estos son los atajos por defecto. Se pueden cambiar en **Ayuda > Atajos de teclado…** (Ctrl+Mayús+L): busque el comando, haga clic en **Nuevo atajo**, pulse la combinación y elija **Asignar** o **Añadir como alternativo**. SGMM avisa si la combinación ya la usa otro comando. **Restablecer** y **Restablecer todos** vuelven a los atajos por defecto.

| Comando | Atajo |
|---|---|
| **Archivo** | |
| Nuevo | Ctrl+N |
| Abrir | Ctrl+O |
| Guardar | Ctrl+S |
| Guardar como | Ctrl+Mayús+S |
| Imprimir | Ctrl+P |
| Exportar | Ctrl+E |
| Salir | Alt+F4 (no se puede cambiar) |
| **Edición** | |
| Deshacer | Ctrl+Z |
| Rehacer | Ctrl+Y o Ctrl+Mayús+Z |
| Editar texto | F2 |
| Borrar | Supr |
| Duplicar | Ctrl+D |
| Reconectar a… | Ctrl+R |
| Agrupar | Ctrl+G |
| Desagrupar | Ctrl+Mayús+G |
| Seleccionar todo | Ctrl+A |
| **Insertar** | |
| Nodo hijo | Tab |
| Nodo hermano | Enter |
| Vínculo | Ctrl+L |
| Imagen en el nodo | Ctrl+Mayús+I |
| **Ver y navegación** | |
| Acercar | Ctrl++ |
| Alejar | Ctrl+- |
| Ajustar a la ventana | Ctrl+0 |
| Plegar o desplegar rama | Espacio |
| Ir al nodo de arriba, abajo, izquierda o derecha | Flechas |
| Seleccionar los conectores del nodo | Ctrl+Mayús+C |
| Pasar del lienzo al panel lateral y viceversa | F6 |
| **Disposición** | |
| Reorganizar ahora | Ctrl+Mayús+R |
| **Ayuda** | |
| Atajos de teclado | Ctrl+Mayús+L |

Otros comandos sin atajo por defecto (Quitar del grupo, Desenlazar, Texto, Iconos, Tamaño real, Clase de nodo, los editores de tipos, Configuración general, Estilos, Separación entre nodos y Acerca de) pueden recibir uno en la misma ventana.

Mientras se escribe en un cuadro de texto, solo funcionan los atajos con Ctrl, Alt o teclas de función; Tab, Enter, Supr, Espacio y las flechas escriben o mueven el cursor.

### Gestos del ratón

| Gesto | Resultado |
|---|---|
| Doble clic en un nodo | Editar el texto |
| Doble clic en una zona vacía | Texto libre en ese punto |
| Doble clic en un conector | Escribir su etiqueta en el panel |
| Alt + arrastrar sobre otro nodo | Reconectar |
| Ctrl + arrastrar desde el borde de un nodo | Conexión libre |
| Mayús + clic en un nodo con vínculo | Abrir el vínculo |
| Ctrl + rueda | Zoom |
| Botón central o Espacio + arrastrar | Desplazar el lienzo |

## 13. Problemas frecuentes y límites conocidos

- **La interfaz cambió a claro u oscuro al abrir un mapa.** El tema se guarda con cada mapa. Cámbielo en **Formato > Configuración general…** y guarde el mapa.
- **Los vínculos dejan de funcionar tras «Guardar como» en otra carpeta.** Las rutas relativas no se recalculan. Vuelva a crear el vínculo o guarde el mapa en la carpeta original.
- **Un vínculo a una unidad de red tarda en abrirse o avisa de que no existe.** Compruebe que la unidad está conectada; Windows puede tardar unos segundos en responder.
- **Un archivo reciente ha desaparecido de la lista.** SGMM quita los que no encuentra, también los de una unidad de red desconectada. Ábralo con **Archivo > Abrir…**.
- **Las imágenes hacen que el archivo pese mucho.** SGMM no reduce las fotos al insertarlas. Redúzcalas antes, o baje el tamaño máximo en **Herramientas > Opciones**.
- **No se puede pegar una imagen desde el portapapeles.** Guárdela antes como archivo e insértela o arrástrela.
- **Un GIF animado se ve quieto, y algunos SVG se ven incompletos.** Solo se dibuja el SVG básico (sin texto ni degradados).
- **No hay grupos dentro de otros grupos.**
- **En el SVG exportado, los vínculos a otros nodos no se pueden pulsar** (en el PDF, sí).
- **Las formas de diagrama de flujo se ven como rectángulos.** Active la opción experimental en **Herramientas > Opciones** y vuelva a abrir SGMM.
- **SGMM se cerró de repente.** Vuelva a abrirlo: le ofrecerá recuperar el mapa (véase el [apartado 11](#11-recuperación-automática)).

## 14. Acerca de y licencias

**Ayuda > Acerca de SGMM** muestra:

- La **versión** de SGMM y el entorno (versión de .NET y de Windows). Indíquelos siempre al comunicar un problema.
- Pestaña **Licencia**: SGMM es software propiedad de TYPSA, de **uso interno exclusivo**. No se debe distribuir fuera de la empresa.
- Pestaña **Componentes de terceros**: los componentes de código abierto que lleva SGMM (PDFsharp para el PDF, Tabler Icons para los iconos, y .NET y WPF), con sus licencias completas.

Los textos se pueden seleccionar y copiar.
