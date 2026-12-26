# ADR 0003: Disposiciones automáticas

- **Estado:** Aceptada
- **Fecha:** 2026-12-26
- **Decisores:** responsable del proyecto y equipo de desarrollo de SGMM (TYPSA)

## Contexto

La fase 11 añade siete disposiciones: mapa mental, árbol vertical, árbol horizontal, organigrama, espina de pez, radial y libre. Tienen que cumplir estas condiciones:

- Los árboles usan Reingold-Tilford / Walker y ningún nodo se solapa con otro.
- Funcionan con nodos de tamaños distintos y respetan las ramas plegadas.
- Se aplican al mapa entero o solo a una rama.
- El mismo mapa da siempre el mismo resultado.
- El cambio de posiciones se anima y se deshace en un único paso.
- En las disposiciones automáticas, mover un nodo a mano o lo **fija** o **reordena a sus hermanos**. Había que elegir una de las dos.

## Decisiones

### 1. Mover un nodo en una disposición automática reordena a sus hermanos (no lo fija)

Al soltar un nodo, ocupa entre sus hermanos el lugar que corresponde al punto donde se suelta (`MapLayout.SiblingIndexForDrop`), y el mapa se recoloca. Qué cuenta como «antes» y «después» depende de la disposición de su padre:

| Disposición | Criterio |
|---|---|
| Mapa mental y árbol horizontal | De arriba abajo. |
| Árbol vertical y organigrama | De izquierda a derecha. |
| Espina de pez | Por la distancia a la cabeza. |
| Radial | En el sentido de las agujas del reloj. |

En el mapa mental, soltar una rama principal al otro lado del nodo central la cambia de lado.

**Por qué no fijar.** Un nodo fijado deja de seguir la disposición: rompe la garantía de que no hay solapes, porque el resto del árbol no le deja sitio. Además, añade un estado oculto que no se ve en el lienzo, y el usuario acaba preguntándose por qué un nodo no se mueve. Reordenar es lo que se espera en un árbol: el dibujo muestra el orden de los hijos, y arrastrar cambia ese orden. Si se suelta el nodo en su sitio, todo vuelve a su lugar con una transición y no se añade ningún paso de deshacer.

**Cómo colocar a mano una parte del mapa.** Se le pone a esa rama la disposición **Libre** (Disposición > Disposición de la rama > Libre). Sus hijos se quedan donde se sueltan, y el resto del mapa la trata como un bloque rígido que no se solapa con nada.

En la disposición libre, mover un nodo no recoloca nada, como hasta ahora.

### 2. La disposición pertenece al mapa y se guarda en el archivo

- `MindMap.Layout` (`LayoutSettings`) guarda el tipo y las separaciones horizontal y vertical, entre 0 y 500. Se guarda en `map.xml` (formato `.tmm` 1.4) y no en la configuración general, porque las bibliotecas de estilos sustituyen la configuración general y no deben cambiar cómo se coloca el mapa.
- `Node.BranchLayout` es la disposición propia de una rama. Con ella se aplica una disposición **solo a una rama**. El nodo central no la tiene, porque la suya es la del mapa.
- Los archivos anteriores a la 1.4 se abren con la disposición libre: **ningún nodo se mueve al abrirlos**.
- Los mapas nuevos también empiezan con la libre. Cambiar ese valor por defecto es una decisión de producto que queda abierta.

### 3. Se recoloca tras cada cambio, en el mismo paso de deshacer

Si el mapa o alguna rama tiene una disposición automática, `DocumentViewModel` recoloca los nodos después de cada comando, dentro de la misma transacción. Se mueven solo los nodos que cambian de sitio, con un único `MoveNodesCommand`. Por eso, al deshacer, vuelven a la vez el cambio y las posiciones de antes. Así se resuelven también los solapes pendientes de fases anteriores: al duplicar, al cambiar de tipo, al aplicar estilos o al escribir textos largos.

Elegir una disposición del mapa, cambiar la de una rama, cambiar la separación o usar «Reorganizar ahora» también es un solo paso de deshacer.

### 4. Algoritmos

- **Árboles (vertical, horizontal y organigrama).** Se usa Reingold-Tilford con contornos, para nodos de tamaños distintos. El espacio entre hermanos sigue a Walker: se toma la media de la colocación empaquetada hacia la izquierda y hacia la derecha, de modo que los subárboles pequeños quedan repartidos y no se amontonan a un lado. El organigrama alinea cada nivel en una misma fila. El árbol vertical, no: cada hijo empieza justo debajo de su padre.
- **Mapa mental.** Cada lado es un árbol horizontal. «Reorganizar ahora» y elegir la disposición reparten las ramas principales en el orden en que están, por el corte que más iguala las alturas de los dos lados; con un empate van más a la derecha. En el resto de los cambios, cada rama se queda en su lado, para que el mapa no salte. Una rama principal nueva va al lado con menos altura.
- **Espina de pez.** Las categorías se alternan arriba y abajo de la espina, con sus causas en filas sobre un hueso inclinado. Los huesos se empaquetan con contornos.
- **Radial.** Cada rama recibe un sector proporcional a sus hojas. El radio de cada anillo se calcula para que ningún nodo invada el sector de otro.
- **Libre.** Deja las posiciones como están. Solo coloca las ramas de dentro que tienen una disposición automática propia.
- **Plegados y ocultos.** Una rama plegada ocupa solo lo que ocupa su nodo. Sus descendientes ocultos se mueven con él, de modo que al desplegarla siguen en su sitio relativo.
- **Nodos libres.** Los nodos libres (sin padre) se quedan donde están, y sus hijos se colocan a su alrededor.
- **Determinismo.** El resultado depende solo de la estructura, de los tamaños y del lado de las ramas principales del mapa mental. No influyen el orden de la colección ni el azar. Aplicar dos veces la disposición da lo mismo (es idempotente).
- **Rendimiento.** Unos 5 ms para 500 nodos y unos 25 ms para 2000.

### 5. La animación es solo de la vista

El lienzo anima cada nodo desde donde se veía hasta su sitio nuevo: una salida cúbica de 250 ms, con los conectores y los grupos siguiéndolo. El modelo ya tiene las posiciones finales, y los clics se resuelven con ellas. Si Windows tiene desactivadas las animaciones, el cambio es inmediato.

## Consecuencias

- La capa Layout sigue dependiendo solo de Core. No se ha añadido ningún paquete NuGet.
- El formato pasa a la versión 1.4 (`<layout>` y el atributo `layout` de los nodos), con un migrador desde la 1.3 que no cambia nada más.
- En una disposición automática, la posición de un nodo deja de ser algo que se decide a mano. Quien quiera colocar a mano debe usar la disposición libre, en el mapa o en una rama.
- Los conectores libres con puntos de control no se recolocan al mover sus nodos con la disposición automática.
