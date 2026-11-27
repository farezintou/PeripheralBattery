param([string]$PythonExecutable='python')
$ErrorActionPreference='Stop'
$repoRoot=Split-Path $PSScriptRoot -Parent
& $PythonExecutable -B (Join-Path $repoRoot 'tests\test_backend.py')
if($LASTEXITCODE -ne 0){throw 'Python tests failed'}
$testDirectory=Join-Path $repoRoot 'build\tests'
New-Item -ItemType Directory -Force $testDirectory | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources=@(Get-ChildItem (Join-Path $repoRoot 'src') -Filter '*.cs' | ForEach-Object FullName)
& $compiler /nologo /target:exe /main:TestProgram /platform:x64 "/out:$testDirectory\tests.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll /reference:Microsoft.CSharp.dll @sources (Join-Path $repoRoot 'tests\TestProgram.cs')
if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
& (Join-Path $testDirectory 'tests.exe')
if($LASTEXITCODE -ne 0){throw 'C# tests failed'}
