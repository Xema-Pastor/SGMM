<#
.SYNOPSIS
    Publica SGMM para Windows x64 como un único ejecutable autocontenido.

.DESCRIPTION
    1. Comprueba la solución: compila en Release (sin avisos) y ejecuta las pruebas, salvo con -SinPruebas.
    2. Publica src/SGMM.App con dotnet publish: win-x64, autocontenido (no hace falta tener .NET
       instalado) y en un solo archivo (SGMM.exe, con las bibliotecas nativas de WPF dentro).
    3. Deja en la carpeta de salida SGMM-<versión>-win-x64\ con SGMM.exe y la carpeta licencias\, un
       .zip con lo mismo y un archivo .sha256 con la huella de cada uno.

    SGMM no tiene instalador: para instalarlo basta con copiar SGMM.exe (véase docs/publicacion.md).
    La versión se toma de Directory.Build.props.

.PARAMETER Salida
    Carpeta en la que se deja la publicación. Por defecto, artifacts\publicacion en la raíz del
    repositorio (está en .gitignore).

.PARAMETER SinPruebas
    No compila la solución ni ejecuta las pruebas antes de publicar (solo para pruebas del script).

.PARAMETER ValidacionDeAcceso
    Publica con la validación de acceso TYPSA activada (docs/adr/0007-validacion-acceso.md). En un
    ejecutable de un solo archivo la configuración va dentro de SGMM.exe, así que se decide aquí.
    Hoy el validador no comprueba nada: no lo active hasta que exista la implementación real.

.EXAMPLE
    .\build\publish.ps1

.EXAMPLE
    .\build\publish.ps1 -Salida D:\Publicaciones
#>
[CmdletBinding()]
param(
    [string] $Salida,
    [switch] $SinPruebas,
    [switch] $ValidacionDeAcceso
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$raiz = Split-Path -Parent $PSScriptRoot
if (-not $Salida) {
    $Salida = Join-Path $raiz 'artifacts\publicacion'
}

function Invoke-Paso([string] $descripcion, [scriptblock] $accion) {
    Write-Host ''
    Write-Host "==> $descripcion" -ForegroundColor Cyan
    & $accion
    if ($LASTEXITCODE -ne 0) {
        throw "Ha fallado: $descripcion (código de salida $LASTEXITCODE)."
    }
}

# Versión: solo está en Directory.Build.props (CLAUDE.md, §6).
[xml] $props = Get-Content -LiteralPath (Join-Path $raiz 'Directory.Build.props') -Encoding UTF8
$nodo = $props.SelectSingleNode('/Project/PropertyGroup/Version')
$version = if ($nodo) { $nodo.InnerText.Trim() } else { $null }
if (-not $version) {
    throw 'No se encuentra <Version> en Directory.Build.props.'
}

$nombre = "SGMM-$version-win-x64"
$destino = Join-Path $Salida $nombre
$zip = Join-Path $Salida "$nombre.zip"
$validacion = if ($ValidacionDeAcceso) { 'true' } else { 'false' }

Write-Host "SGMM $version para win-x64 (validación de acceso: $validacion)"
Write-Host "Salida: $destino"

Push-Location $raiz
try {
    if (-not $SinPruebas) {
        Invoke-Paso 'Compilar la solución en Release' { dotnet build SGMM.sln -c Release }
        Invoke-Paso 'Ejecutar las pruebas' { dotnet test --solution SGMM.sln -c Release --no-build }
    }

    if (Test-Path -LiteralPath $destino) {
        Remove-Item -LiteralPath $destino -Recurse -Force
    }

    if (Test-Path -LiteralPath $zip) {
        Remove-Item -LiteralPath $zip -Force
    }

    Invoke-Paso 'Publicar SGMM.exe' {
        dotnet publish src/SGMM.App/SGMM.App.csproj `
            -c Release `
            -r win-x64 `
            --self-contained true `
            -o $destino `
            -p:PublishSingleFile=true `
            -p:IncludeNativeLibrariesForSelfExtract=true `
            -p:EnableCompressionInSingleFile=true `
            -p:DebugType=embedded `
            -p:PublishDocumentationFile=false `
            -p:PublishReferencesDocumentationFiles=false `
            -p:SatelliteResourceLanguages=es `
            -p:SGMMAccessValidation=$validacion
    }
}
finally {
    Pop-Location
}

# Comprobaciones: el ejecutable existe y no ha quedado ninguna biblioteca suelta a su lado.
$exe = Join-Path $destino 'SGMM.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    throw "No se ha generado $exe."
}

$sueltos = @(Get-ChildItem -LiteralPath $destino -File | Where-Object { $_.Name -ne 'SGMM.exe' })
if ($sueltos.Count -gt 0) {
    throw "La publicación no es de un solo archivo; sobran: $($sueltos.Name -join ', ')."
}

if (-not (Test-Path -LiteralPath (Join-Path $destino 'licencias'))) {
    throw 'Falta la carpeta licencias junto al ejecutable.'
}

Compress-Archive -Path (Join-Path $destino '*') -DestinationPath $zip

$huellas = foreach ($archivo in @($exe, $zip)) {
    $hash = (Get-FileHash -LiteralPath $archivo -Algorithm SHA256).Hash
    "$hash  $(Split-Path -Leaf $archivo)"
}
$huellas | Set-Content -LiteralPath (Join-Path $Salida "$nombre.sha256") -Encoding ASCII

$tamano = (Get-Item -LiteralPath $exe).Length / 1MB
Write-Host ''
Write-Host ('Publicado SGMM {0}: {1} ({2:N1} MB)' -f $version, $exe, $tamano) -ForegroundColor Green
Write-Host "Zip: $zip"
$huellas | ForEach-Object { Write-Host "SHA-256: $_" }
