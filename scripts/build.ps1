[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$repoRoot = Split-Path $PSScriptRoot -Parent
$sources = @(Get-ChildItem (Join-Path $repoRoot 'src\DiscordQuestLauncher\*.cs') | ForEach-Object FullName)
$outputDir = $repoRoot
$output = Join-Path $outputDir 'DiscordQuestLauncher.exe'

if (-not (Test-Path $compiler)) {
    throw "The Windows .NET Framework C# compiler was not found at $compiler"
}
if (-not (Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir | Out-Null
}

& $compiler /nologo /target:winexe /optimize+ /platform:anycpu `
    /reference:System.dll `
    /reference:System.Core.dll `
    /reference:System.Drawing.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Windows.Forms.dll `
    "/out:$output" $sources

if ($LASTEXITCODE -ne 0) { throw "C# compilation failed with exit code $LASTEXITCODE" }
Write-Host "Built $output" -ForegroundColor Green
