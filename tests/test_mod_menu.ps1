$ErrorActionPreference = 'Stop'
$fixture = Join-Path $PSScriptRoot 'mod_menu_behavior.ps1'
if (-not (Test-Path -LiteralPath $fixture -PathType Leaf)) {
    throw 'P1.P3: expected the native menu behavioral fixture tests/mod_menu_behavior.ps1; it is missing.'
}
& powershell -NoProfile -ExecutionPolicy Bypass -File $fixture
if ($LASTEXITCODE -ne 0) { throw "P1.P3: native menu behavioral fixture failed (exit $LASTEXITCODE)." }
