# Publicación y distribución

SGMM se distribuye como un **único ejecutable autocontenido** para Windows x64 (`SGMM.exe`). No tiene instalador: se copia y se ejecuta. El equipo no necesita tener .NET instalado, porque el runtime de .NET y WPF van dentro del ejecutable.

## Generar la publicación

Desde la raíz del repositorio, en PowerShell:

```powershell
.\build\publish.ps1
```

El script:

1. Compila la solución en Release (sin avisos) y ejecuta todas las pruebas. Si algo falla, no publica.
2. Publica `src/SGMM.App` con `dotnet publish`: `win-x64`, autocontenido, en un solo archivo, con las bibliotecas nativas de WPF dentro y comprimido.
3. Comprueba que solo queda `SGMM.exe` y la carpeta `licencias`, sin bibliotecas sueltas.
4. Deja en `artifacts\publicacion\` (ignorada por git):
   - `SGMM-<versión>-win-x64\SGMM.exe` y `licencias\` (licencias de PDFsharp y Tabler Icons);
   - `SGMM-<versión>-win-x64.zip`, con lo mismo;
   - `SGMM-<versión>-win-x64.sha256`, con la huella SHA-256 del ejecutable y del zip.

La versión se toma de `Directory.Build.props`. Antes de publicar una versión, súbala allí, actualice `CHANGELOG.md` y cree la etiqueta (véase [CLAUDE.md](../CLAUDE.md)).

| Parámetro | Efecto |
|---|---|
| `-Salida <carpeta>` | Otra carpeta de salida. |
| `-SinPruebas` | No compila ni ejecuta las pruebas antes (solo para probar el script). |
| `-ValidacionDeAcceso` | Publica con la validación de acceso activada. Hoy el validador no comprueba nada: no la active hasta que exista la implementación real ([ADR 0007](adr/0007-validacion-acceso.md)). |

El ejecutable ocupa unos 60 MB. Al arrancar por primera vez, .NET extrae las bibliotecas nativas de WPF a una carpeta temporal del usuario, así que el primer arranque tarda un poco más.

## Instalar SGMM en un equipo

1. Copie `SGMM.exe` (o el contenido del zip) a una carpeta del equipo o de la red, por ejemplo `C:\Programas\SGMM\`. Si quiere que el usuario no pueda sustituirlo, use una carpeta en la que no pueda escribir.
2. Opcional: cree un acceso directo en el escritorio o en el menú Inicio.
3. Opcional: para abrir los `.tmm` con doble clic, use «Abrir con» > «Elegir otra aplicación» > `SGMM.exe` y marque «Usar siempre esta aplicación».

Para actualizar, sustituya `SGMM.exe` por el nuevo con SGMM cerrado. Para desinstalar, borre el ejecutable y, si se quiere, los datos del usuario (tabla siguiente).

Windows puede mostrar un aviso de SmartScreen la primera vez, porque el ejecutable no está firmado. Firmarlo con un certificado de TYPSA lo evitaría.

## Datos que guarda SGMM en el equipo

| Carpeta | Contenido |
|---|---|
| `%APPDATA%\TYPSA\SGMM\` | Preferencias (`preferencias.json`), archivos recientes (`recientes.json`), atajos de teclado, bibliotecas de estilos del usuario e iconos descargados. |
| `%LOCALAPPDATA%\TYPSA\SGMM\Recuperacion\` | Copias de recuperación de los mapas con cambios sin guardar. Se borran al cerrar SGMM con normalidad. |

## Instalador: decisión

El plan de la fase 16 pedía proponer un instalador MSIX o Inno Setup. El responsable decidió el 2026-12-28 **no usar instalador** por ahora y distribuir solo el ejecutable. Las opciones quedan comparadas por si se retoma:

| | Inno Setup | MSIX | Solo el ejecutable (elegido) |
|---|---|---|---|
| Resultado | `setup.exe` clásico | Paquete `.msix` | `SGMM.exe` |
| Accesos directos y asociación `.tmm` | Sí | Sí (en el manifiesto) | A mano |
| Aparece en «Aplicaciones instaladas» | Sí | Sí | No |
| Actualización automática | No | Sí, con un `.appinstaller` en una carpeta de red | No |
| Firma | Opcional (sin ella, aviso de SmartScreen) | **Obligatoria**, con un certificado en el que confíen los equipos | Opcional |
| Permisos de administrador | No hacen falta (instalación por usuario) | No hacen falta | No hacen falta |
| Herramientas | Compilador Inno Setup (gratuito; dependencia externa que habría que aprobar) | Windows SDK (MakeAppx y SignTool) | Ninguna |
| Otros | — | Redirige lo que la aplicación escribe en `%APPDATA%` a una carpeta del paquete; buena integración con Intune | — |
