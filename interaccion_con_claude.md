1. Base del proyecto, reglas y control de versiones
Vamos a crear desde cero el SGMM (Sistema de Gestión de Mapas Mentales), una aplicación de escritorio para uso interno de TYPSA, en la línea de XMind, MindManager, Coggle o Visio. No se va a comercializar.

Tecnología: C# con .NET 10 y WPF. Regla principal: el mínimo posible de dependencias externas. Solo se permiten librerías con licencia permisiva (MIT, Apache 2.0, BSD o ISC), y cada una se justifica por escrito.

Crea la solución SGMM.sln con esta estructura:
- src/SGMM.Core: biblioteca de clases con el modelo de dominio. Sin ninguna referencia a WPF.
- src/SGMM.Layout: algoritmos de disposición automática. Solo depende de Core.
- src/SGMM.Persistence: lectura y escritura del formato propio. Solo depende de Core.
- src/SGMM.App: la aplicación WPF.
- tests/SGMM.Core.Tests, tests/SGMM.Layout.Tests y tests/SGMM.Persistence.Tests, con xUnit.

Añade también:
- Directory.Build.props con Nullable activado, los avisos tratados como errores y una versión común para todos los proyectos.
- .gitignore para .NET y VS Code, y .editorconfig.
- Carpeta .vscode con launch.json y tasks.json para compilar, ejecutar y lanzar las pruebas.
- README.md con descripción, requisitos y cómo compilar.
- CHANGELOG.md en formato "Keep a Changelog".
- LICENSE con un aviso de software propietario de uso interno de TYPSA.
- THIRD-PARTY-NOTICES.md, por ahora solo con xUnit (dependencia de pruebas).
- docs/adr/0001-eleccion-tecnologica.md, que explique por qué WPF y no Electron, Tauri, Qt o WinUI.
- .github/workflows/ci.yml para compilar y lanzar las pruebas en windows-latest en cada push y pull request.
- docs/github.md con los pasos para crear más adelante el repositorio privado en GitHub y conectarlo. No lo crees ahora.

Crea un CLAUDE.md con las reglas permanentes del proyecto:
- arquitectura por capas
- patrón MVVM sin librerías externas (implementa nosotros RelayCommand y ObservableObject)
- todo cambio del modelo pasa por comandos que se pueden deshacer
- Conventional Commits en español
- actualizar CHANGELOG.md en cada cambio visible para el usuario
- versionado semántico
- pruebas obligatorias para Core, Layout y Persistence
- nunca añadir un paquete NuGet sin preguntarme primero y sin registrarlo en THIRD-PARTY-NOTICES.md

Por último, ejecuta git init con la rama main, haz el primer commit ("chore: estructura inicial del proyecto") y crea la etiqueta v0.0.1. Comprueba que dotnet build y dotnet test terminan sin errores.
2. Modelo de dominio
Lee CLAUDE.md. Implementa el modelo de dominio en SGMM.Core:

- MindMap: Id, título, metadatos (autor, fechas), el nodo central (único y obligatorio), la colección de nodos, conectores, grupos y elementos libres (iconos o imágenes que no pertenecen a ningún nodo), y una referencia a la biblioteca de estilos.
- Node: Id (Guid), ParentId (nulo solo en el nodo central), Kind (Standard o PlainText), Text, Position, Size (automático o fijo), NodeTypeId, una lista de enlaces (LinkRef), un icono asociado opcional, una imagen opcional, IsCollapsed, y Notes para el futuro.
- Connector: Id, origen, destino, ConnectorTypeId, una etiqueta opcional, IsHierarchical (enlace padre-hijo o conexión libre) y puntos de control.
- Group: Id, los Ids de sus miembros y GroupTypeId.
- Los tipos visuales NodeType, ConnectorType y GroupType, y GeneralSettings (fondo, cuadrícula, tema de menús). Por ahora solo como datos; los ampliaremos más adelante.

Reglas de negocio, con sus pruebas unitarias:
- Un mapa nuevo nace con un único nodo central.
- El nodo central no se puede borrar.
- Al borrar un nodo se borran todos sus descendientes, sus conectores y, si se quedan vacíos, sus grupos.
- Reparentar un nodo no puede crear ciclos.
- Consultas: hijos, descendientes, ruta hasta la raíz y profundidad.

Diseña el modelo para que en el futuro admita nodos personalizados (plantillas que generan una estructura de nodos) y bibliotecas de formas (de diagrama de flujo, de imagen y especializadas), sin implementarlos todavía. Documenta esos puntos de extensión en docs/adr/0002-modelo-dominio.md.
3. Formato de archivo propio
Lee CLAUDE.md. Implementa en SGMM.Persistence el formato propio con extensión .tmm (TYPSA Mind Map):

- El archivo es un ZIP (System.IO.Compression, sin dependencias) que contiene manifest.xml (versión del formato y de la aplicación), map.xml (nodos, conectores y grupos), styles.xml (tipos de nodo, de conector y de grupo, y configuración general) y la carpeta assets/ con las imágenes incrustadas.
- XML legible, con espacio de nombres propio y atributo de versión del esquema. Usa System.Xml.Linq.
- Escribe un XSD en docs/formato/tmm-1.0.xsd y valida contra él en las pruebas.
- Prevé la migración entre versiones: una interfaz IFormatMigrator, aunque por ahora solo exista la 1.0.
- Guardado seguro: escribe primero en un archivo temporal y después reemplaza el original, para no perder datos si falla.
- Lectura tolerante: si el archivo tiene datos que no reconoce, avisa y conserva lo que sí reconoce.

Pruebas:
- Ida y vuelta (guardar, abrir y comparar) con mapas de varios tamaños.
- Archivo dañado.
- Versión de formato desconocida.
- Imágenes incrustadas.

Describe el formato en docs/formato/README.md.
4. Ventana principal y lienzo de edición
Lee CLAUDE.md. Construye en SGMM.App la interfaz básica con MVVM:

- Ventana principal con un menú (Archivo, Edición, Ver, Insertar, Formato, Disposición, Ayuda), una barra de herramientas, el lienzo central, un panel lateral derecho de propiedades (vacío por ahora) y una barra de estado con el zoom y el número de nodos.
- Lienzo infinito: desplazamiento con el botón central o con espacio y arrastrar, zoom con Ctrl+rueda centrado en el puntero, y "Ajustar a la ventana".
- Dibujo eficiente de nodos y conectores. Usa elementos visuales ligeros (DrawingVisual o controles propios); el mapa debe moverse con fluidez con 500 nodos.
- Selección con clic, selección múltiple con Ctrl+clic y selección por rectángulo.
- Mover nodos arrastrando; al mover un nodo se mueven también sus descendientes.
- Edición de texto en el propio nodo con doble clic o F2. Enter confirma y Esc cancela.
- Crear un nodo hijo con Tab y un hermano con Enter.
- Archivo > Nuevo, Abrir, Guardar, Guardar como, una lista de archivos recientes y un aviso de cambios sin guardar.

Usa por ahora un estilo único fijo; los tipos visuales llegan más adelante. Añade un mapa de ejemplo en samples/.
5. Deshacer/rehacer, borrado y reconexión
Lee CLAUDE.md. Implementa:

1. Un sistema de comandos con deshacer y rehacer (patrón Command) en Core. Todo cambio del modelo pasa por él: crear, borrar, mover, editar texto, reparentar, cambiar el tipo, etc. Los comandos se pueden agrupar en transacciones (por ejemplo, mover 10 nodos es un solo paso de deshacer). Ctrl+Z y Ctrl+Y. Marca el documento como modificado cuando corresponda.
2. Borrar con Supr: elimina el nodo y sus descendientes, y pide confirmación si son más de N nodos.
3. Reconectar nodos de dos maneras:
   a) arrastrando un nodo sobre otro con un modificador (Alt), con una vista previa resaltada del nuevo padre;
   b) con el comando "Reconectar a..." y la selección del nuevo padre.
   En ambos casos se impiden los ciclos.
4. Conexiones libres entre dos nodos cualesquiera (no jerárquicas): se crean con Ctrl+arrastrar desde el borde de un nodo.

Añade pruebas de todos los comandos y de deshacer/rehacer encadenados.
6. Atajos de teclado
Lee CLAUDE.md. Centraliza los atajos de teclado:

- Un registro de comandos con nombre, categoría y atajo por defecto.
- El mapa de atajos se guarda en %APPDATA%\TYPSA\SGMM\keymap.xml.
- Ventana Ayuda > Atajos de teclado, con buscador y la posibilidad de cambiar atajos detectando conflictos.
- Atajos por defecto parecidos a XMind y MindManager: Tab (hijo), Enter (hermano), F2 (editar), Supr (borrar), Ctrl+G y Ctrl+Mayús+G (agrupar y desagrupar), Ctrl+L (insertar enlace), Ctrl+P (imprimir), Ctrl+E (exportar), Ctrl+0 (ajustar a la ventana), Ctrl+más y Ctrl+menos (zoom), flechas (navegar entre nodos), Espacio (plegar y desplegar ramas) y Ctrl+D (duplicar).
- Cada opción de menú muestra su atajo.
7. Tipos de nodo y configuración general
Lee CLAUDE.md. Implementa el sistema de tipos de nodo y la configuración general:

- NodeType: nombre, forma (rectángulo, rectángulo redondeado con radio, elipse o círculo, hexágono, rombo, paralelogramo, cápsula, subrayado y sin borde), color y grosor del borde, estilo del borde (continuo, discontinuo o punteado), color de fondo (sólido o degradado), sombra, márgenes interiores, fuente, tamaño, color, negrita, cursiva y alineación del texto, y tamaño mínimo y máximo con ajuste de línea.
- Se pueden crear tantos tipos como se quiera. Cada nodo apunta a un tipo, y al cambiar el tipo se actualizan todos los nodos que lo usan.
- Tipos por defecto: Central, Principal, Secundario y Texto plano.
- Las formas se dibujan a través de una interfaz IShapeRenderer con un registro de formas. Así añadiremos después bibliotecas de formas (diagrama de flujo, imágenes) sin tocar el código existente.
- GeneralSettings: fondo del lienzo (color o cuadrícula), tema claro u oscuro de la interfaz y color de selección.
- Editor de tipos (Formato > Tipos de nodo): lista de tipos, propiedades y vista previa en vivo. Desde el panel lateral se cambia el tipo de los nodos seleccionados.
- Todo cambio de estilo se puede deshacer.
8. Tipos de conector
Lee CLAUDE.md. Implementa los tipos de conector siguiendo el mismo patrón que los tipos de nodo:

- ConnectorType: trazado (recto, curvo Bézier, ortogonal o en ángulo con radio de esquina, o "organigrama"), color, grosor, patrón (continuo, discontinuo o punteado), terminaciones de inicio y fin (ninguna, flecha abierta, flecha cerrada, círculo, rombo o cuadrado) con su tamaño, y estilo de la etiqueta.
- Tipos por defecto: Jerárquico y Relación.
- Las conexiones libres se pueden editar arrastrando sus puntos de control.
- Editor de tipos de conector con vista previa en vivo, y asignación desde el panel lateral.
9. Bibliotecas de estilos reutilizables
Lee CLAUDE.md. Haz que las opciones de visualización se puedan guardar y reutilizar:

- Formato .tmmstyle (XML): un conjunto completo de tipos de nodo, conector y grupo más la configuración general.
- Formato > Estilos: guardar el estilo actual como biblioteca, aplicar una biblioteca al mapa (al aplicarla, se emparejan los tipos por nombre), importar, exportar y marcar una como predeterminada para los mapas nuevos.
- Carpeta de bibliotecas del usuario en %APPDATA%\TYPSA\SGMM\styles. Prevé también una carpeta corporativa compartida (configurable por ruta), para un estilo común de TYPSA.
- Incluye 3 estilos de ejemplo: Corporativo TYPSA, Clásico y Alto contraste.
- Pruebas de ida y vuelta del formato .tmmstyle.
10. Grupos y nodos de texto plano
Lee CLAUDE.md. Implementa:

1. Grupos:
   - Ctrl+G agrupa la selección y Ctrl+Mayús+G desagrupa.
   - Un grupo se selecciona, se mueve y se borra como un único objeto. Doble clic entra en el grupo para editar sus miembros.
   - GroupType: forma del contorno (rectángulo, redondeado, elipse o envolvente ajustada), color de fondo con transparencia, color, grosor y estilo del borde, título opcional y margen.
   - Editor de tipos de grupo, como los de nodos y conectores.
   - Se guarda en .tmm.
2. Nodos de texto plano:
   - Texto sin forma ni borde, que puede estar libre en el lienzo o enlazado a un nodo.
   - Se insertan con Insertar > Texto, o con doble clic en una zona vacía del lienzo.
11. Disposiciones automáticas
Lee CLAUDE.md. Implementa en SGMM.Layout, sin dependencias externas, estas disposiciones:

- Mapa mental (ramas equilibradas a izquierda y derecha)
- Árbol vertical
- Árbol horizontal
- Organigrama (jerarquía de arriba abajo)
- Espina de pez (diagrama de Ishikawa)
- Burbujas o radial
- Libre

Requisitos:
- Para los árboles usa el algoritmo de Reingold-Tilford / Walker, sin solapamientos.
- Interfaz ILayoutAlgorithm con parámetros de separación horizontal y vertical.
- Funciona con nodos de tamaños distintos y respeta las ramas plegadas.
- La disposición puede aplicarse al mapa entero o solo a una rama.
- El cambio de posiciones se anima suavemente y se deshace en un único paso.
- En modo libre, mover un nodo a mano no recoloca nada. En los modos automáticos, mover un nodo lo fija o reordena a sus hermanos (decide la opción más intuitiva y explícala).
- Pruebas: ningún nodo se solapa con otro y el resultado es siempre el mismo para el mismo mapa.
12. Imágenes e iconos
Lee CLAUDE.md. Implementa imágenes e iconos:

1. Imágenes desde el PC (PNG, JPG, BMP, GIF y SVG básico): se insertan en un nodo, como nodo propio o libres en el lienzo. Se incrustan en assets/ dentro del .tmm, se pueden redimensionar manteniendo la proporción y tienen un límite de tamaño configurable.
2. Biblioteca de iconos: usa Tabler Icons (licencia MIT). Incluye en la aplicación un subconjunto inicial de unos 200 iconos como datos de trazado SVG convertidos a geometría de WPF, y añade la opción de descargar el resto desde la CDN jsDelivr y guardarlos en %APPDATA%\TYPSA\SGMM\icons. Registra la licencia en THIRD-PARTY-NOTICES.md.
3. Panel de iconos con buscador y categorías. Un icono puede estar asociado a un nodo (con posición configurable), ser un nodo en sí mismo o estar libre en el lienzo. El color y el tamaño son editables.
4. Prevé la interfaz IIconProvider para poder añadir otras bibliotecas más adelante.

Antes de usar la CDN, confirma que la licencia y la ruta son correctas y avísame si algo no cuadra.
13. Vínculos
Lee CLAUDE.md. Implementa los vínculos en el texto de los nodos:

- Tipos de vínculo: URL de internet, carpeta local o de red (se abre en el Explorador de Windows), archivo (Office, PDF, etc.; se abre con su aplicación predeterminada) y vínculo interno a otro nodo del mapa.
- Diálogo Insertar vínculo (Ctrl+L) para elegir archivo o carpeta, con opción de ruta relativa al .tmm o ruta absoluta.
- El nodo muestra un indicador de que tiene un vínculo, y al pasar el ratón por encima aparece la ruta.
- Mayús+clic abre el vínculo. Un clic normal sigue siendo seleccionar.
- Se abre con Process.Start y UseShellExecute. Si la ruta no existe, se avisa al usuario.
- Seguridad: confirmación antes de abrir ejecutables (.exe, .bat, .ps1, etc.).
- Detecta automáticamente las URL que se escriben en el texto.
14. Impresión y exportación
Lee CLAUDE.md. Implementa la impresión y la exportación:

1. Impresión (Ctrl+P): vista previa propia con tamaño de papel (A4, A3 y otros habituales), orientación, márgenes, "ajustar a una página" o escala manual con división en varias páginas, y encabezado y pie opcionales con título, fecha y página. Usa PrintDialog y FixedDocument de WPF.
2. Exportación (Ctrl+E):
   - PNG, JPG, BMP y TIFF con RenderTargetBitmap: elección de PPP, fondo transparente en PNG, y todo el mapa o solo la selección.
   - SVG con un exportador vectorial propio.
   - PDF vectorial con PDFsharp (licencia MIT): es la única dependencia nueva, así que regístrala en THIRD-PARTY-NOTICES.md y justifícala en docs/adr/0003-exportacion-pdf.md. Debe admitir tamaño de página A4 o A3 con ajuste automático, y los vínculos deben poder pulsarse dentro del PDF.
3. Pruebas: el PDF se genera sin errores y la imagen tiene el tamaño esperado.
15. Preparar las funciones futuras (sin activarlas)
Lee CLAUDE.md. Prepara los puntos de extensión para las funciones futuras, sin activarlas:

1. Validación de acceso TYPSA: una interfaz IAccessValidator con una implementación NoOpAccessValidator que siempre permite el acceso, y un punto de llamada al arrancar la aplicación desactivado por configuración. Documenta en docs/adr/0004-validacion-acceso.md las opciones posibles (Microsoft Entra ID/MSAL, servicio interno de TYPSA, licencia vinculada al equipo). No añadas ningún paquete.
2. Nodos personalizados al estilo de las plantillas de Visio: define NodeTemplate (atributos y una estructura de nodos que se replica al insertarla) en el modelo y en el formato, sin interfaz.
3. Bibliotecas de formas: verifica que IShapeRenderer permite registrar formas nuevas desde un archivo de biblioteca. Añade una biblioteca de prueba de diagrama de flujo (inicio/fin, proceso, decisión, entrada/salida) oculta tras una opción experimental.
16. Revisión general y versión 1.0
Lee CLAUDE.md. Prepara la versión 1.0:

- Revisa el código: avisos, código muerto, accesibilidad (navegación con teclado y contraste) y rendimiento con un mapa de 2.000 nodos (mide los tiempos y optimiza lo que haga falta).
- Recuperación automática: autoguardado cada N minutos en una carpeta temporal y recuperación tras un cierre inesperado.
- Ventana Acerca de con la versión, el aviso de licencia interna y los avisos de terceros.
- Publicación con dotnet publish (win-x64, autocontenido y en un solo archivo) y un script build/publish.ps1. Propón también un instalador MSIX o Inno Setup y explícame las ventajas de cada uno antes de implementarlo.
- Manual de usuario breve en docs/manual.md.
- Actualiza CHANGELOG.md, sube la versión a 1.0.0 y crea la etiqueta v1.0.0.
Prompt de cierre (al terminar cada fase)
Cierra esta fase:
- Ejecuta dotnet build y dotnet test y corrige cualquier fallo.
- Actualiza CHANGELOG.md en la sección [Unreleased] y la documentación afectada.
- Haz commits atómicos con Conventional Commits en español.
- Si la fase completa una funcionalidad, sube la versión menor y crea la etiqueta.
- Hazme un resumen de lo hecho, de lo que queda pendiente y de lo que debo probar a mano.
Prompt para conectar GitHub (cuando exista el repositorio)
Ya he creado el repositorio privado en GitHub: <URL>. Conéctalo como origin, sube main y todas las etiquetas, y comprueba que el workflow de CI se ejecuta. Propón también una protección de la rama main y el flujo de trabajo con ramas feature/* y pull requests.




Cómo hacerlo en la práctica:

Escribe /clear entre fases. No hace falta cerrar VS Code: el contexto se vacía y el proyecto sigue igual.
Deja una nota de estado al cerrar cada fase. Añade esta línea al prompt de cierre: «Actualiza docs/estado.md con un resumen breve: qué está hecho, decisiones tomadas y qué queda pendiente.» Así la siguiente sesión arranca con contexto sin tener que releer medio proyecto.
Si una fase se alarga mucho, usa /compact. Resume la conversación y libera espacio sin perder el hilo. Si quieres ver cuánto contexto llevas, usa /context.
Mantén CLAUDE.md corto. Se carga en todas las sesiones, así que cada línea de más se paga siempre. Las reglas van ahí; los detalles, en docs/.
Junta fases pequeñas si quieres. Hay pares que comparten contexto y caben bien en una sola sesión: la 2 y la 3 (modelo y formato de archivo), la 5 y la 6 (comandos y atajos) y la 8 y la 9 (conectores y estilos). Las demás conviene hacerlas por separado, sobre todo la 4, la 7, la 11, la 12 y la 14, que son las más grandes.
Corrige los fallos en la misma sesión. Si algo falla dentro de una fase, arréglalo antes del /clear, mientras Claude aún tiene el contexto. Arreglarlo después obliga a releerlo todo.

En resumen: una fase (o una pareja de fases pequeñas) por sesión, cerrar con el prompt de cierre más la nota de estado, /clear, y a por la siguiente.





Antes del /clear. Va dentro del prompt de cierre, mientras Claude todavía recuerda lo que ha hecho en la fase. Si haces primero el /clear, ese contexto se pierde y el resumen saldría vacío o inventado.

El orden en cada fase sería este:

Lanzas el prompt de la fase.
Revisas y corriges lo que haga falta.
Lanzas el prompt de cierre, que ya incluye la frase de docs/estado.md.
Escribes /clear.
Lanzas el prompt de la fase siguiente.

Te dejo el prompt de cierre con la frase ya incluida:

Cierra esta fase:
- Ejecuta dotnet build y dotnet test y corrige cualquier fallo.
- Actualiza CHANGELOG.md en la sección [Unreleased] y la documentación afectada.
- Actualiza docs/estado.md con un resumen breve: qué está hecho, decisiones tomadas y qué queda pendiente.
- Haz commits atómicos con Conventional Commits en español.
- Si la fase completa una funcionalidad, sube la versión menor y crea la etiqueta.
- Hazme un resumen de lo hecho, de lo que queda pendiente y de lo que debo probar a mano.

Para que la sesión siguiente lea esa nota, empieza cada prompt de fase con «Lee CLAUDE.md y docs/estado.md» en lugar de solo «Lee CLAUDE.md».