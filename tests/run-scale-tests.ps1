$ErrorActionPreference = 'Stop'
$testRoot = [System.IO.Path]::GetFullPath($PSScriptRoot)
$sandbox = Join-Path $testRoot ('scale-sandbox-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $sandbox | Out-Null
$compilerDirectory = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $compilerDirectory 'csc.exe'))) {
    $compilerDirectory = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $compilerDirectory 'csc.exe'
$visualBasic = Join-Path $compilerDirectory 'Microsoft.VisualBasic.dll'
$outputExecutable = Join-Path $sandbox 'DisplayScaleTests.exe'
$sourceRoot = Join-Path (Split-Path -Parent $testRoot) 'src'
$compilerArguments = @(
    '/nologo',
    '/target:exe',
    '/langversion:5',
    "/out:$outputExecutable",
    '/reference:System.Runtime.Serialization.dll',
    "/reference:$visualBasic",
    (Join-Path $sourceRoot 'Storage.cs'),
    (Join-Path $sourceRoot 'CardGeometry.cs'),
    (Join-Path $sourceRoot 'DisplayMetrics.cs'),
    (Join-Path $testRoot 'DisplayScaleTests.cs')
)
& $compiler @compilerArguments
if ($LASTEXITCODE -ne 0) { throw 'Display scale test compilation failed.' }
& $outputExecutable $sandbox
if ($LASTEXITCODE -ne 0) { throw 'Display scale tests failed.' }
