# Conectar el repositorio con GitHub

> **Estado:** el repositorio privado ya está creado y conectado como `origin`: https://github.com/Xema-Pastor/SGMM. Los pasos 1 a 3 están hechos y quedan los pasos 4 y 5 (configuración y comprobación de la CI). La guía se conserva por si hay que repetir el proceso, por ejemplo al migrar a la organización de TYPSA.

Esta guía explica cómo crear el repositorio remoto **privado** en GitHub y conectarlo con el repositorio local.

## 1. Requisitos previos

- Una cuenta de GitHub con permiso para crear repositorios en la organización de TYPSA (o en la cuenta personal, si así se decide).
- Opcional: [GitHub CLI](https://cli.github.com/) (`gh`) instalado y autenticado:

  ```powershell
  gh auth login
  ```

## 2. Crear el repositorio privado

### Opción A: con GitHub CLI (recomendada)

Desde la raíz del proyecto:

```powershell
# En una organización:
gh repo create <ORGANIZACION>/SGMM --private --source . --remote origin --description "SGMM - Sistema de Gestión de Mapas Mentales (uso interno TYPSA)"

# O en la cuenta personal:
gh repo create SGMM --private --source . --remote origin
```

### Opción B: desde la web

1. Entrar en https://github.com/new.
2. **Owner:** la organización correspondiente. **Repository name:** `SGMM`.
3. Seleccionar **Private**.
4. **No** añadir README, .gitignore ni licencia (ya existen en local).
5. Pulsar *Create repository* y conectar el remoto:

   ```powershell
   git remote add origin https://github.com/<ORGANIZACION>/SGMM.git
   ```

## 3. Subir la rama y las etiquetas

```powershell
git push -u origin main
git push origin --tags
```

## 4. Configuración recomendada en GitHub

1. **Settings → General**
   - Desactivar *Wikis* y *Projects* si no se van a usar.
   - En *Pull Requests*, permitir solo *Squash merging*, para un historial lineal con mensajes Conventional Commits.
   - Activar *Automatically delete head branches*.
2. **Settings → Branches → Add branch ruleset** para `main`:
   - Exigir pull request antes de fusionar (al menos 1 aprobación).
   - Exigir que el check **CI / Compilar y probar (Windows)** pase.
   - Bloquear *force push* y el borrado de la rama.
3. **Settings → Actions → General:** permitir solo acciones de GitHub y verificadas, y dejar los permisos del `GITHUB_TOKEN` en solo lectura (el workflow ya declara `contents: read`).
4. **Settings → Code security:** activar *Dependabot alerts* y *Secret scanning*.

## 5. Comprobar la integración continua

Tras el primer push, la pestaña **Actions** debe mostrar el workflow `CI` en ejecución sobre `windows-latest`, y debe terminar en verde.

## 6. Después de conectar

- Añadir los enlaces de comparación entre versiones al final de [CHANGELOG.md](../CHANGELOG.md):

  ```markdown
  [Sin publicar]: https://github.com/<ORGANIZACION>/SGMM/compare/v0.0.1...HEAD
  [0.0.1]: https://github.com/<ORGANIZACION>/SGMM/releases/tag/v0.0.1
  ```

- Opcional: crear la *release* `v0.0.1` a partir de la etiqueta:

  ```powershell
  gh release create v0.0.1 --title "v0.0.1" --notes "Estructura inicial del proyecto."
  ```
