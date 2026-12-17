$ErrorActionPreference = "Stop"

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$outDir = Join-Path $PSScriptRoot "dist"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$outExe = Join-Path $outDir "NetSpeedMonitor.exe"
$iconPath = Join-Path $PSScriptRoot "assets\app.ico"
$iconArg = if (Test-Path $iconPath) { "/win32icon:$iconPath" } else { $null }
$srcFiles = Get-ChildItem (Join-Path $PSScriptRoot "src\*.cs") | ForEach-Object { $_.FullName }

& $csc `
    /nologo `
    /target:winexe `
    /optimize+ `
    /out:$outExe `
    /reference:System.dll `
    /reference:System.Drawing.dll `
    /reference:System.Web.Extensions.dll `
    /reference:System.Windows.Forms.dll `
    $iconArg `
    $srcFiles

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Built: $outExe"

$setupSrc = Join-Path $PSScriptRoot "installer\Setup.cs"
if (Test-Path $setupSrc) {
    $outSetup = Join-Path $outDir "NetSpeedMonitor_Setup.exe"
    & $csc `
        /nologo `
        /target:winexe `
        /optimize+ `
        /out:$outSetup `
        /reference:System.dll `
        /reference:System.Drawing.dll `
        /reference:System.Windows.Forms.dll `
        /resource:"$outExe,NetSpeedMonitor.exe" `
        $iconArg `
        $setupSrc

    if ($LASTEXITCODE -ne 0) {
        throw "Setup compilation failed with exit code $LASTEXITCODE"
    }

    Write-Host "Built: $outSetup"
}
