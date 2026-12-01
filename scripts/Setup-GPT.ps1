param([string]$Python = 'python', [switch]$SkipEyeModel)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
if (!(Test-Path -LiteralPath (Join-Path $dist 'ChibiDesktopPet.exe'))) {
    throw 'Run Build.ps1 first.'
}
$runtime = Join-Path $dist 'ai-runtime'
$localPython = Join-Path $runtime 'Scripts\python.exe'
if (!(Test-Path -LiteralPath $localPython)) {
    & $Python -m venv $runtime
    if ($LASTEXITCODE) { throw 'Could not create the Python environment.' }
}
& $localPython -m pip install --disable-pip-version-check -r (Join-Path $root 'requirements-gpt.txt')
if ($LASTEXITCODE) { throw 'GPT support installation failed.' }
if (!$SkipEyeModel) {
    $models = Join-Path $dist 'models'
    New-Item -ItemType Directory -Path $models -Force | Out-Null
    $manifest = Get-Content -LiteralPath (Join-Path $root 'models\SOURCES.json') -Raw | ConvertFrom-Json
    $eyeManifest = Join-Path $models 'gpt-eye-sources.json'
    @{ eyes = $manifest.eyes } | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $eyeManifest -Encoding UTF8
    & $localPython (Join-Path $PSScriptRoot 'download_models.py') $eyeManifest $models
    if ($LASTEXITCODE) {
        Write-Warning 'Eye model download failed. GPT generation can still use manual eye calibration.'
    }
}
Write-Host 'GPT support is ready. Enter your own OpenAI API key in the custom skin window.'
