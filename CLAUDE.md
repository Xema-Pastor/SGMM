# CLAUDE.md: reglas permanentes del proyecto SGMM

SGMM (Sistema de Gestión de Mapas Mentales) es una aplicación de escritorio WPF de uso interno de TYPSA. Está hecha en C# con .NET 10. Idioma del proyecto: **español** (documentación, mensajes de commit, textos de la interfaz y nombres de las pruebas).

## Comandos

```powershell
dotnet build SGMM.sln                  # compilar (0 avisos: los avisos son errores)
dotnet test --solution SGMM.sln        # pruebas (xUnit v3 sobre Microsoft Testing Platform)
dotnet run --project src/SGMM.App      # ejecutar la aplicación
```

## 1. Arquitectura por capas

```
SGMM.App  ──►  SGMM.Layout  ──►  SGMM.Core
    │                               ▲
    └──────►  SGMM.Persistence  ────┘
```

- **SGMM.Core** (`net10.0`): modelo de dominio, comandos y pila de deshacer y rehacer. **No referencia nada**: ni WPF, ni `System.Windows`, ni otras capas, ni paquetes NuGet.
- **SGMM.Layout** (`net10.0`): algoritmos de disposición automática. **Solo** depende de Core.
- **SGMM.Persistence** (`net10.0`): lectura y escritura del formato propio. **Solo** depende de Core. Usar `System.Text.Json` / `System.IO.Compression` del framework antes que cualquier librería.
- **SGMM.App** (`net10.0-windows`, WPF): presentación. Es la única capa que conoce WPF.
- Las dependencias van siempre hacia dentro (hacia Core). Nunca se añaden referencias circulares ni de Core hacia afuera.
- Los tipos geométricos que necesiten Core y Layout (punto, tamaño, rectángulo) se definen en Core. No se usan los de WPF.

## 2. MVVM sin librerías externas

- Implementación propia en `src/SGMM.App/Mvvm/`: `ObservableObject` (INotifyPropertyChanged + `SetProperty`) y `RelayCommand` / `RelayCommand<T>`.
- **Prohibido** usar CommunityToolkit.Mvvm, Prism, ReactiveUI, Caliburn u otras similares.
- Las vistas (`*.xaml.cs`) no tienen lógica, salvo la estrictamente visual (por ejemplo, gestos del lienzo que se traducen a llamadas al ViewModel).
- Los ViewModels viven en `src/SGMM.App/ViewModels/` y no manipulan controles WPF.

## 3. Todo cambio del modelo pasa por comandos que se pueden deshacer

- Cualquier modificación del documento (crear, borrar o mover nodos, cambiar texto o estilos, reorganizar…) se hace con un **comando de dominio** definido en Core con `Execute()` y `Undo()`, y se ejecuta a través de la pila de deshacer y rehacer (`UndoRedoStack` o similar en Core).
- Nunca se muta el modelo directamente desde la interfaz, desde Layout ni desde los ViewModels.
- Las operaciones compuestas se agrupan en un comando compuesto (un único paso de deshacer).
- La disposición automática que cambie posiciones también se aplica como comando que se puede deshacer.
- Cada comando nuevo lleva pruebas de `Execute` → `Undo` → `Redo` que comprueban que el modelo vuelve exactamente al estado anterior.

## 4. Conventional Commits en español

Formato: `tipo(ámbito opcional): descripción en minúsculas y en imperativo`

- Tipos: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
- Ámbitos habituales: `core`, `layout`, `persistence`, `app`, `ci`, `docs`.
- Cambios incompatibles: `feat!:` o el pie `BREAKING CHANGE:`.
- Ejemplos: `feat(core): añadir comando para crear nodo hijo`, `fix(layout): corregir solapamiento en disposición radial`.

## 5. CHANGELOG.md

- Se actualiza en **cada cambio visible para el usuario**, en la sección `[Sin publicar]`, con las categorías de Keep a Changelog: `Añadido`, `Cambiado`, `Obsoleto`, `Eliminado`, `Corregido`, `Seguridad`.
- Al publicar una versión, `[Sin publicar]` pasa a `[X.Y.Z] - AAAA-MM-DD`.

## 6. Versionado semántico

- La versión está **solo** en `Directory.Build.props` (`Version`, `AssemblyVersion`, `FileVersion`).
- MAYOR: cambios incompatibles (incluido el formato de archivo sin compatibilidad hacia atrás). MENOR: funcionalidad nueva compatible. PARCHE: correcciones.
- Cada versión publicada lleva su etiqueta git anotada `vX.Y.Z`.

## 7. Pruebas obligatorias

- Todo código nuevo o modificado en **Core, Layout y Persistence** lleva pruebas xUnit en su proyecto `tests/SGMM.*.Tests`.
- Persistence: pruebas de ida y vuelta (guardar → cargar → comparar) y de compatibilidad con archivos de versiones anteriores.
- Nombre de las pruebas: `Metodo_Escenario_ResultadoEsperado` (se admite el español).
- `dotnet build` (con 0 avisos) y `dotnet test` deben pasar antes de cada commit.

## 8. Dependencias externas

- **Nunca añadir un paquete NuGet sin preguntar antes al responsable del proyecto** y sin registrarlo en `THIRD-PARTY-NOTICES.md` (licencia, versión, ámbito y justificación por escrito).
- Solo licencias permisivas: **MIT, Apache 2.0, BSD o ISC**.
- Las versiones se fijan en `Directory.Packages.props` (gestión central). En los `.csproj` el `PackageReference` va sin versión.
- Antes de añadir una dependencia, comprobar si lo resuelve la biblioteca base de .NET.

## 9. GitHub solo como copia de seguridad

- El remoto `origin` (https://github.com/Xema-Pastor/SGMM, privado) es **solo una copia de seguridad pasiva**.
- **No** se crean GitHub Actions, workflows, pull requests, *issues* ni *releases*. No añadir la carpeta `.github/`.
- Toda la verificación es local: `dotnet build` y `dotnet test` antes de cada push.
- Subir con `git push origin main --follow-tags`. Nunca usar `--force`. Véase [docs/github.md](docs/github.md).

## Estilo de código

- Lo definen `.editorconfig` y `Directory.Build.props` (Nullable activado y avisos tratados como errores). No desactivar avisos con `#pragma` ni `NoWarn` sin justificarlo en un comentario.
- Espacios de nombres con ámbito de archivo, campos privados `_camelCase` y documentación XML en las API públicas de Core.
