# ADR 0001: Elección tecnológica: C# / .NET 10 / WPF

- **Estado:** Aceptada
- **Fecha:** 2026-12-22
- **Decisores:** equipo de desarrollo de SGMM (TYPSA)

## Contexto

SGMM es una aplicación de escritorio para uso interno de TYPSA, destinada a crear y editar mapas mentales y diagramas (en la línea de XMind, MindManager, Coggle o Visio). Sus requisitos condicionan la tecnología:

1. **Plataforma objetivo:** puestos Windows corporativos. No hacen falta macOS ni Linux.
2. **Lienzo interactivo de alto rendimiento:** cientos o miles de nodos, zoom, desplazamiento, arrastrar y soltar, selección múltiple, conectores y exportación a imagen.
3. **Mínimas dependencias externas,** todas con licencia permisiva (MIT, Apache 2.0, BSD o ISC).
4. **Mantenibilidad a largo plazo** por un equipo pequeño, con un único lenguaje y un único ecosistema.
5. **Despliegue sencillo** en el entorno corporativo y sin coste de licencias.
6. **Integración con Windows y Office** (portapapeles, impresión, arrastrar archivos, posible exportación a formatos de Office).

## Decisión

Se usará **C# sobre .NET 10 (LTS) con WPF** como tecnología de interfaz, organizada en capas (Core, Layout, Persistence, App) y con el patrón MVVM implementado sin librerías externas.

## Alternativas consideradas

### Electron (HTML/JS + Chromium + Node.js)
- **A favor:** gran ecosistema web, multiplataforma y muchas librerías de diagramas (por ejemplo, de grafos en JS).
- **En contra:**
  - Incluye un Chromium completo: instaladores de más de 100 MB y alto consumo de memoria por instancia.
  - Necesita un ecosistema npm con cientos de dependencias transitivas, lo que choca de frente con la regla de mínimas dependencias y complica auditar las licencias.
  - Dos lenguajes y dos procesos (main y renderer), y una superficie de seguridad mayor (Node, IPC).
  - Ser multiplataforma no aporta nada aquí.

### Tauri (Rust + WebView2)
- **A favor:** binarios mucho más ligeros que Electron porque usa el WebView del sistema, y tiene un buen modelo de seguridad.
- **En contra:**
  - Obliga a mantener **dos ecosistemas** (Rust para el backend y JS/TS para la interfaz, normalmente con npm) y a tener experiencia en ambos.
  - La interfaz sigue siendo web: el rendimiento de un lienzo con miles de elementos depende de Canvas/SVG dentro de WebView2.
  - El equipo y el entorno de TYPSA están más cerca de .NET que de Rust.

### Qt (C++ o Python)
- **A favor:** muy maduro, rendimiento excelente (QGraphicsView está pensado para diagramas) y multiplataforma.
- **En contra:**
  - **Licencia:** Qt se ofrece con LGPLv3/GPL o con licencia comercial de pago. LGPL no está en la lista de licencias permitidas (MIT, Apache 2.0, BSD o ISC) e impone condiciones de enlazado y redistribución.
  - C++ supone un coste de desarrollo y mantenimiento mayor (gestión de memoria, compilación) y PySide/PyQt añaden la complejidad de desplegar Python.
  - Necesita un toolchain y un empaquetado específicos.

### WinUI 3 (Windows App SDK)
- **A favor:** es el framework de interfaz nativo más moderno de Microsoft, con estilo Fluent, y usa C#/.NET igual que WPF.
- **En contra:**
  - Es menos maduro: tiene limitaciones e incidencias conocidas, menos controles y menos documentación y ejemplos para editores con lienzo personalizado.
  - No tiene un diseñador XAML integrado equivalente, y la experiencia en VS Code es más pobre.
  - El despliegue depende del runtime de Windows App SDK (empaquetado MSIX o *self-contained* con requisitos adicionales).
  - Las API de dibujo de bajo nivel y de exportación a imagen (equivalentes a `DrawingVisual` / `RenderTargetBitmap`) están menos asentadas.

### .NET MAUI
Se descarta de inmediato: está orientado a móvil y multiplataforma, y en Windows se apoya en WinUI 3, así que hereda sus inconvenientes sin aportar nada para este caso.

## Justificación de WPF

- **Madurez y estabilidad:** lleva casi 20 años en producción, es de código abierto (MIT) desde 2018 y Microsoft lo mantiene activamente en .NET 10.
- **Lienzo potente sin dependencias:** `Canvas`, `Visual`/`DrawingVisual`, transformaciones, `Geometry` y `Adorner` dan todo lo necesario para un editor de diagramas con aceleración por DirectX, sin librerías de terceros.
- **Exportación:** `RenderTargetBitmap` y la impresión (`PrintDialog`, XPS) están integradas.
- **MVVM nativo:** el enlace de datos, `ICommand` e `INotifyPropertyChanged` permiten MVVM sin librerías; basta con implementar `ObservableObject` y `RelayCommand`.
- **Un solo lenguaje (C#)** para todas las capas. Las capas Core, Layout y Persistence son `net10.0` puro y se pueden probar sin interfaz.
- **Despliegue sencillo:** un ejecutable de .NET (*framework-dependent* o *self-contained*), sin runtimes web.
- **Licencia:** .NET y WPF tienen licencia MIT.

## Consecuencias

- **Positivas:** muy pocas dependencias, buen rendimiento en Windows, separación clara entre dominio e interfaz, que se puede probar, y un ecosistema único.
- **Negativas:** la aplicación solo funciona en Windows. Si algún día hiciera falta un cliente multiplataforma, las capas Core, Layout y Persistence (sin WPF) se podrían reutilizar con otra interfaz, por ejemplo Avalonia (MIT).
- **Seguimiento:** revisar esta decisión si cambian los requisitos de plataforma o si WinUI 3 alcanza la madurez necesaria para lienzos personalizados.
