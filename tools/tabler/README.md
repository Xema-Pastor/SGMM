# Subconjunto de Tabler Icons

SGMM incluye 250 iconos de contorno de [Tabler Icons](https://tabler.io/icons) (licencia MIT, véase [THIRD-PARTY-NOTICES.md](../../THIRD-PARTY-NOTICES.md)) en `src/SGMM.App/Icons/Tabler/tabler-subset.json`, que se incrusta en el ejecutable. El resto de la colección se puede descargar desde el panel de iconos de la aplicación.

## Archivos

| Archivo | Contenido |
|---|---|
| `subconjunto.txt` | Lista de iconos incluidos: `nombre en Tabler \| palabras clave en español`. Las líneas que empiezan por `#` son comentarios. |
| `GenerarSubconjunto.cs` | Programa de un solo archivo (`dotnet run`) que genera `tabler-subset.json` y copia `LICENSE`. |

## Regenerar el subconjunto

Desde la raíz del repositorio:

```powershell
# Descarga de jsDelivr los archivos de la versión fijada y comprueba su huella SHA-256:
dotnet run tools/tabler/GenerarSubconjunto.cs

# O bien, con los archivos del paquete ya descargados en una carpeta (icons.json,
# tabler-nodes-outline.json y LICENSE):
dotnet run tools/tabler/GenerarSubconjunto.cs C:\ruta\a\la\carpeta
```

El programa:

1. Lee `icons.json` (categoría y etiquetas), `tabler-nodes-outline.json` (trazados) y `LICENSE` de `@tabler/icons` **3.62.0**, y rechaza cualquier archivo cuya huella SHA-256 no coincida con la fijada en el programa.
2. Comprueba que cada icono de `subconjunto.txt` existe, que no está repetido y que solo tiene elementos `path`.
3. Escribe `src/SGMM.App/Icons/Tabler/tabler-subset.json` (un icono por línea, para que los cambios se vean bien en git) y copia la licencia a `src/SGMM.App/Icons/Tabler/LICENSE`.

## Cambiar de versión de Tabler

La versión y las huellas están en dos sitios, que deben coincidir:

- `tools/tabler/GenerarSubconjunto.cs` (constantes de versión y huellas).
- `src/SGMM.App/Icons/TablerIconProvider.cs` (`Version` y `DownloadFiles`), que usa la descarga desde la aplicación.

Antes de cambiarla, compruebe en <https://www.npmjs.com/package/@tabler/icons> y en el `LICENSE` del paquete que la licencia sigue siendo MIT, calcule las huellas nuevas, regenere el subconjunto y actualice la versión en [THIRD-PARTY-NOTICES.md](../../THIRD-PARTY-NOTICES.md). Los iconos descargados de una versión se guardan en su propia carpeta (`%APPDATA%\TYPSA\SGMM\icons\tabler\<versión>\`), así que una versión nueva pide descargarlos otra vez.

No incluya iconos de la categoría «Brand»: son logotipos de marcas comerciales.
