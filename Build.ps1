$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    throw 'Install .NET Framework 4.8 before building.'
}
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$references = @('PresentationCore', 'PresentationFramework', 'WindowsBase') |
    ForEach-Object { '/reference:' + (Join-Path $framework "WPF\$_.dll") }
$sources = Get-ChildItem -LiteralPath (Join-Path $root 'src') -File -Filter '*.cs' |
    Select-Object -ExpandProperty FullName
$options = @('/nologo', '/codepage:65001', '/target:winexe', '/optimize+',
    "/out:$dist\ChibiDesktopPet.exe", '/reference:System.Xaml.dll',
    '/reference:System.Security.dll', '/reference:System.Core.dll', '/reference:System.Xml.Linq.dll',
    '/reference:System.Windows.Forms.dll', '/reference:System.Drawing.dll')
& $compiler @options @references @sources
if ($LASTEXITCODE) { throw 'Compilation failed.' }
Copy-Item -LiteralPath (Join-Path $root 'src\pet_ai.py') -Destination $dist
Copy-Item -LiteralPath (Join-Path $root 'src\pet_chibi.py') -Destination $dist
Write-Host "Built $dist\ChibiDesktopPet.exe"

Copy-Item -LiteralPath (Join-Path $root 'src\setup_reference.py') -Destination $dist

Copy-Item -LiteralPath (Join-Path $root 'src\pet_gpt.py') -Destination $dist
