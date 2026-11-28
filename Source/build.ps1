param(
    [switch]$FallbackOnly,
    [switch]$DotnetOnly
)

$ErrorActionPreference = "Stop"
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$modRoot = Split-Path -Parent $scriptDir
$projDir = Join-Path $scriptDir "CarefulWithThatRock"
$csproj = Join-Path $projDir "CarefulWithThatRock.csproj"
$outDir = Join-Path $modRoot "1.7\Assemblies"
$rimPath = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld"
$harmonyPath = "C:\Program Files (x86)\Steam\steamapps\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll"
$dotnetExe = "C:\Program Files\dotnet\dotnet.exe"
$cscExe = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if (!(Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }

if (-not $FallbackOnly) {
    Write-Host "Building CarefulWithThatRock.dll with .NET 10 SDK..." -ForegroundColor Cyan
    & $dotnetExe build $csproj -c Release
    if ($LASTEXITCODE -ne 0) {
        Write-Host "dotnet build FAILED with exit code $LASTEXITCODE" -ForegroundColor Red
        exit $LASTEXITCODE
    }
    Write-Host "dotnet build SUCCESS: $outDir\CarefulWithThatRock.dll" -ForegroundColor Green
}

if (-not $DotnetOnly) {
    Write-Host "Verifying csc.exe fallback build..." -ForegroundColor Cyan
    $sources = Get-ChildItem -Path $projDir -Filter "*.cs" -Recurse | ForEach-Object { $_.FullName }
    $cscOut = Join-Path $outDir "CarefulWithThatRock.dll"
    & $cscExe /target:library /nostdlib /noconfig /nowarn:1685 /nologo `
        /r:"$rimPath\System.Runtime.dll" `
        /r:"$rimPath\System.Private.CoreLib.dll" `
        /r:"$rimPath\System.Collections.dll" `
        /r:"$rimPath\System.Linq.dll" `
        /r:"$rimPath\System.Text.RegularExpressions.dll" `
        /r:"$rimPath\System.Threading.dll" `
        /r:"$rimPath\Assembly-CSharp.dll" `
        /r:"$rimPath\UnityStubs.dll" `
        /r:"$harmonyPath" `
        /out:"$cscOut" `
        $sources
    if ($LASTEXITCODE -ne 0) {
        Write-Host "csc.exe fallback build FAILED with exit code $LASTEXITCODE" -ForegroundColor Red
        exit $LASTEXITCODE
    }
    Write-Host "csc.exe fallback build SUCCESS: $cscOut" -ForegroundColor Green
}
