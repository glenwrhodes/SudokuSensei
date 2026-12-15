<#
.SYNOPSIS
  Builds the downloadable zip: a self-contained, single-file SudokuSensei.exe for 64-bit Windows
  (no .NET install needed) plus the README.

.EXAMPLE
  ./tools/package.ps1 -Version 0.1.7
  Writes out/SudokuSensei-windows.zip.
#>
param(
    [string] $Version = "0.1.0",
    [string] $OutDir = "out"
)

$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root $OutDir
$publish = Join-Path $out "publish"
$zip = Join-Path $out "SudokuSensei-windows.zip"

if (Test-Path $publish) { Remove-Item -Recurse -Force $publish }
if (Test-Path $zip) { Remove-Item -Force $zip }
New-Item -ItemType Directory -Force $out | Out-Null

# Self-contained single file: the .NET runtime and WPF's native libraries travel inside the exe
# (the natives are unpacked to a cache folder on first run), so a clean PC needs nothing installed.
dotnet publish (Join-Path $root "src/SudokuSensei.App/SudokuSensei.App.csproj") `
    -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none `
    -p:Version=$Version `
    -o $publish
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

Copy-Item (Join-Path $root "README.md") $publish

$files = Get-ChildItem $publish
$unexpected = $files | Where-Object { $_.Name -notin @("SudokuSensei.exe", "README.md") }
if ($unexpected) { throw "Unexpected files in the package: $($unexpected.Name -join ', ')" }

Compress-Archive -Path (Join-Path $publish "*") -DestinationPath $zip
$size = (Get-Item $zip).Length / 1MB
Write-Host ("Packed {0} ({1:N1} MB): {2}" -f $zip, $size, ($files.Name -join ", "))
