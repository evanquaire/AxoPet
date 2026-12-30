<#
.SYNOPSIS
    Compile AxoPet pour Windows 10 / 11 (.NET 8 WPF natif).
.PARAMETER SelfContained
    Génère une version autonome (ne nécessite pas .NET 8 installé sur le PC cible).
#>
param(
    [switch]$SelfContained
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ProjectPath = Join-Path $ScriptDir "AxoPet.csproj"
$OutDir = if ($SelfContained) {
    Join-Path $ScriptDir "dist\AxoPet-Windows-Portable"
} else {
    Join-Path $ScriptDir "dist\AxoPet-Windows"
}

Write-Host "🫧 Compilation d'AxoPet pour Windows..." -ForegroundColor Cyan

if (Test-Path $OutDir) {
    Remove-Item -Recurse -Force $OutDir
}

if ($SelfContained) {
    dotnet publish $ProjectPath `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $OutDir
} else {
    dotnet publish $ProjectPath `
        -c Release `
        -r win-x64 `
        --self-contained false `
        -p:PublishSingleFile=true `
        -p:DebugType=None `
        -p:DebugSymbols=false `
        -o $OutDir
}

Write-Host ""
Write-Host "✅ Build réussi : $OutDir\AxoPet.exe" -ForegroundColor Green
Write-Host "👉 Double-clique sur AxoPet.exe pour lancer ton axolotl !" -ForegroundColor Magenta
