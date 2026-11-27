param([string]$Python = 'python')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
if (!(Test-Path -LiteralPath (Join-Path $dist 'ChibiDesktopPet.exe'))) {
    throw 'Run Build.ps1 before installing optional AI support.'
}
& $Python -c "import sys; assert sys.version_info[:2] == (3, 14), 'Use Python 3.14 for this tested Windows CUDA setup.'"
if ($LASTEXITCODE) { throw 'Python 3.14 is required.' }
$runtime = Join-Path $dist 'ai-runtime'
& $Python -m venv $runtime
if ($LASTEXITCODE) { throw 'Could not create the Python environment.' }
$localPython = Join-Path $runtime 'Scripts\python.exe'
& $localPython -m pip install --disable-pip-version-check 'torch==2.11.0+cu128' --index-url https://download.pytorch.org/whl/cu128
if ($LASTEXITCODE) { throw 'CUDA runtime installation failed.' }
& $localPython -m pip install --disable-pip-version-check -r (Join-Path $root 'requirements-ai.txt')
if ($LASTEXITCODE) { throw 'AI dependency installation failed.' }
& $localPython -m pip check
if ($LASTEXITCODE) { throw 'The installed AI dependencies are inconsistent.' }
& $localPython -c "import torch; assert torch.cuda.is_available(), 'No supported NVIDIA GPU was found'; print(torch.cuda.get_device_name(0))"
if ($LASTEXITCODE) { throw 'Check the NVIDIA driver before downloading model weights.' }
$models = Join-Path $dist 'models'
New-Item -ItemType Directory -Path $models -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'models\SOURCES.json') -Destination $models
Copy-Item -LiteralPath (Join-Path $root 'models\chibi') -Destination $models -Recurse -Force
& $localPython (Join-Path $PSScriptRoot 'download_models.py') (Join-Path $models 'SOURCES.json') $models
if ($LASTEXITCODE) { throw 'Model download or verification failed. Run Setup-AI.ps1 again to resume.' }
Write-Host 'Local AI support is ready. Open the pet custom skin window to import an image.'
