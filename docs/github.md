# GitHub como copia de seguridad

GitHub se usa **solo como copia de seguridad remota** del repositorio git: no se usan GitHub Actions, ni pull requests, ni *issues*, ni *releases*, ni ninguna otra función de la plataforma. Todo el trabajo (compilar, probar, versionar y etiquetar) se hace en local, y GitHub se limita a guardar una copia de las ramas y las etiquetas.

- **Repositorio:** https://github.com/Xema-Pastor/SGMM (privado)
- **Remoto local:** `origin`

## 1. Flujo de trabajo habitual

1. Trabajar y hacer commits en local en `main`, siguiendo las reglas de [CLAUDE.md](../CLAUDE.md).
2. Antes de subir, comprobar en local que todo está bien. No hay ninguna verificación en el servidor:

   ```powershell
   dotnet build SGMM.sln
   dotnet test --solution SGMM.sln
   ```

3. Subir la copia de seguridad:

   ```powershell
   git push origin main --follow-tags
   ```

   `--follow-tags` sube también las etiquetas anotadas de versión (`vX.Y.Z`) que apunten a los commits subidos. Para subir todas las etiquetas de una vez: `git push origin --tags`.

Se recomienda subir al menos al terminar cada sesión de trabajo y siempre después de crear una etiqueta de versión.

## 2. Comprobar que la copia está al día

```powershell
git fetch origin
git status -sb          # debe mostrar "## main...origin/main" sin [ahead N]
git ls-remote --tags origin
```

## 3. Restaurar desde la copia de seguridad

En un equipo nuevo, o si se pierde la copia local:

```powershell
git clone https://github.com/Xema-Pastor/SGMM.git
cd SGMM
dotnet build SGMM.sln
```

## 4. Configuración del repositorio en GitHub

Para que GitHub sea solo un almacén pasivo (configuración aplicada el 2026-12-22):

1. **Settings → General → Features:** desactivar *Wikis*, *Issues*, *Projects* y *Discussions*. ✅
2. **Settings → Actions → General:** seleccionar **Disable actions**. El repositorio no contiene workflows, pero así se evita que se ejecute ninguno por error. ✅
3. **Settings → Rules → Rulesets → New branch ruleset:** ✅
   - **Ruleset Name:** `proteger-main`.
   - **Enforcement status:** *Active*.
   - **Bypass list:** vacía.
   - **Target branches:** *Include default branch* (`main`).
   - **Rules:** marcar solo *Restrict deletions* y *Block force pushes*. **No** marcar *Require a pull request* ni *Require status checks*: los push se hacen directamente a `main`.
4. **Visibilidad:** mantener el repositorio **privado** (el software es de uso interno, véase [LICENSE](../LICENSE)).

### Limitaciones de la cuenta personal gratuita

- **Rulesets:** en este repositorio, la regla `proteger-main` se aplica. Comprobado el 2026-12-22: en *Settings → Rules → Rulesets* no aparece ningún aviso de que no se aplique. Si en el futuro apareciera ese aviso (por ejemplo, por un cambio en los planes de GitHub), la protección quedaría solo en la regla de [CLAUDE.md](../CLAUDE.md) de no usar nunca `--force`.
- **Secret scanning / Push protection:** en repositorios privados es de pago (sección *Settings → Advanced Security*, antes *Code security*). No está activado. Para compensarlo, no se guardan credenciales en el repositorio, y `.gitignore` ya excluye los ficheros locales de configuración.

## 5. Volver a crear el repositorio (si hiciera falta)

Por ejemplo, para migrar a la organización de TYPSA:

1. En https://github.com/new, crear un repositorio **privado** **vacío**, sin README, .gitignore ni licencia.
2. Cambiar el remoto y subir todo:

   ```powershell
   git remote set-url origin https://github.com/<PROPIETARIO>/SGMM.git
   git push -u origin main
   git push origin --tags
   ```

3. Actualizar la URL en este documento y los enlaces de comparación al final de [CHANGELOG.md](../CHANGELOG.md).
4. Aplicar la configuración del apartado 4.
