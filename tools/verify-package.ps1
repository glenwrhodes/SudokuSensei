<#
.SYNOPSIS
  Proves the zip runs on its own: unzips it into a new, empty folder outside the repo and runs the
  packed exe's --check from there (start up, play one hint offscreen, render a frame, exit; no
  window). Throws unless it exits 0 and reports OK.

.EXAMPLE
  ./tools/verify-package.ps1 -Zip out/SudokuSensei-windows.zip
#>
param(
    [string] $Zip = "out/SudokuSensei-windows.zip",
    [int] $TimeoutSeconds = 120
)

$ErrorActionPreference = "Stop"
$zipPath = (Resolve-Path $Zip).Path
$dir = Join-Path ([IO.Path]::GetTempPath()) ("sudokusensei-verify-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $dir | Out-Null

try {
    Expand-Archive -Path $zipPath -DestinationPath $dir
    $exe = Join-Path $dir "SudokuSensei.exe"
    if (-not (Test-Path $exe)) { throw "SudokuSensei.exe is not in the zip" }
    Write-Host "Unzipped to $dir`: $((Get-ChildItem $dir).Name -join ', ')"

    # Point any installed .NET out of reach: a self-contained exe ignores these, but one that
    # accidentally depended on an installed runtime would fail here instead of on a user's PC.
    $env:DOTNET_ROOT = Join-Path $dir "no-dotnet-here"
    $env:DOTNET_MULTILEVEL_LOOKUP = "0"

    # The exe is a Windows (GUI) app: PowerShell would not wait for it, so start it explicitly,
    # capture its output, and give it a time limit rather than risk hanging the build.
    $stdout = Join-Path $dir "check-out.txt"
    $stderr = Join-Path $dir "check-err.txt"
    $p = Start-Process -FilePath $exe -ArgumentList "--check" -WorkingDirectory $dir `
        -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
    $null = $p.Handle   # keep the handle so ExitCode is available after it exits
    if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
        $p.Kill()
        throw "SudokuSensei.exe --check did not finish within $TimeoutSeconds s"
    }

    $out = (Get-Content $stdout -Raw) + (Get-Content $stderr -Raw)
    Write-Host "--check exit code $($p.ExitCode): $out"
    if ($p.ExitCode -ne 0) { throw "SudokuSensei.exe --check failed with exit code $($p.ExitCode)" }
    if ($out -notmatch "-> OK") { throw "SudokuSensei.exe --check did not report OK" }
    Write-Host "Package verified: the unzipped exe starts and passes --check on its own."
}
finally {
    Remove-Item Env:DOTNET_ROOT -ErrorAction SilentlyContinue
    Remove-Item Env:DOTNET_MULTILEVEL_LOOKUP -ErrorAction SilentlyContinue
    Remove-Item -Recurse -Force $dir -ErrorAction SilentlyContinue
}
