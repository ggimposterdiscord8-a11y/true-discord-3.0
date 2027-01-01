[CmdletBinding()]
param(
    [string]$InputPng = 'assets\app-icon\original.png',
    [string]$OutputIco = 'assets\app-icon\app.ico',
    [double]$Padding = 0.055
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
$PythonScript = Join-Path $PSScriptRoot 'generate_icon.py'

function Resolve-Python {
    $py = Get-Command 'py.exe' -ErrorAction SilentlyContinue
    if ($py) { return @{ Command = $py.Source; Prefix = @('-3') } }

    $python = Get-Command 'python.exe' -ErrorAction SilentlyContinue
    if ($python) { return @{ Command = $python.Source; Prefix = @() } }

    throw 'Python 3 was not found. Install Python 3 and enable the Python launcher or add python.exe to PATH.'
}

$pythonInfo = Resolve-Python
if ([System.IO.Path]::IsPathRooted($InputPng)) { $inputPath = [System.IO.Path]::GetFullPath($InputPng) }
else { $inputPath = [System.IO.Path]::GetFullPath((Join-Path $RepoRoot $InputPng)) }
if ([System.IO.Path]::IsPathRooted($OutputIco)) { $outputPath = [System.IO.Path]::GetFullPath($OutputIco) }
else { $outputPath = [System.IO.Path]::GetFullPath((Join-Path $RepoRoot $OutputIco)) }

if (-not (Test-Path -LiteralPath $inputPath -PathType Leaf)) {
    throw "Transparent PNG not found: $inputPath"
}
if (-not (Test-Path -LiteralPath $PythonScript -PathType Leaf)) {
    throw "Icon generator script not found: $PythonScript"
}

$pythonArgs = @($pythonInfo.Prefix)
$pythonArgs += @('-c', 'from PIL import Image; print("Pillow", __import__("PIL").__version__)')
& $pythonInfo.Command @pythonArgs 2>$null
if ($LASTEXITCODE -ne 0) {
    throw 'Pillow is not installed for this Python. Install it with: py -3 -m pip install --user Pillow'
}

$generatorArgs = @($pythonInfo.Prefix)
$generatorArgs += @($PythonScript, '--input', $inputPath, '--output', $outputPath, '--padding', [string]$Padding)
& $pythonInfo.Command @generatorArgs
if ($LASTEXITCODE -ne 0) {
    throw "Icon generation failed with exit code $LASTEXITCODE"
}

Write-Host "Updated application icon: $outputPath" -ForegroundColor Green
Write-Host 'Rebuild TrueDiscord so the executable and installer embed the new icon.'
