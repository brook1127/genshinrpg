param(
    [string]$Version = "1.0.0",
    [string]$Runtime = "win-x64",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$SolutionPath = Join-Path $RepoRoot "prac18-Булаєнко.slnx"
$ProjectCsproj = Join-Path $RepoRoot "Project\Project.csproj"
$GuiCsproj = Join-Path $RepoRoot "Gui\Gui.csproj"
$AppIcon = Join-Path $RepoRoot "Gui\Assets\app.ico"
$InstallerDir = Join-Path $RepoRoot "Installer"

$ArtifactsRoot = Join-Path $RepoRoot "artifacts"
$StagingScDir = Join-Path $ArtifactsRoot "staging\$Runtime"
$StagingInstallerDir = Join-Path $ArtifactsRoot "staging\installer-payload"
$PayloadZipPath = Join-Path $ArtifactsRoot "payload.zip"

$DistRoot = Join-Path $RepoRoot "dist"
$FdDir = Join-Path $DistRoot "GenshinApp-v$Version-$Runtime-FrameworkDependent"
$StandaloneDir = Join-Path $DistRoot "GenshinApp-v$Version-$Runtime-Standalone"
$PortableZipPath = Join-Path $DistRoot "GenshinApp-v$Version-$Runtime-Portable.zip"
$SetupExePath = Join-Path $DistRoot "GenshinApp-v$Version-$Runtime-Setup.exe"
$ChecksumsPath = Join-Path $DistRoot "CHECKSUMS.sha256"

$CscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $CscPath)) {
    throw ".NET Framework 4.x compiler (csc.exe) not found at $CscPath"
}

function Invoke-CheckedCommand {
    param([scriptblock]$Command, [string]$ErrorMessage)
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$ErrorMessage (exit code $LASTEXITCODE)"
    }
}

Write-Host "=== 1. Verifying solution in Release configuration ===" -ForegroundColor Cyan
if (-not $SkipTests) {
    Invoke-CheckedCommand -ErrorMessage "Tests failed" -Command {
        dotnet test $SolutionPath -c Release --nologo
    }
} else {
    Invoke-CheckedCommand -ErrorMessage "Release build failed" -Command {
        dotnet build $SolutionPath -c Release --nologo
    }
}

Write-Host "=== 2. Cleaning dist and staging directories ===" -ForegroundColor Cyan
if (Test-Path $ArtifactsRoot) { Remove-Item $ArtifactsRoot -Recurse -Force }
if (Test-Path $DistRoot) { Remove-Item $DistRoot -Recurse -Force }
New-Item -ItemType Directory -Path $StagingScDir, $StagingInstallerDir, $FdDir, $StandaloneDir -Force | Out-Null

Write-Host "=== 3. Publishing Framework-Dependent Release (exe + dll modular layout) ===" -ForegroundColor Cyan
Invoke-CheckedCommand -ErrorMessage "Failed to publish Project (framework-dependent)" -Command {
    dotnet publish $ProjectCsproj -c Release -r $Runtime --no-self-contained -o $FdDir -p:DebugType=none -p:DebugSymbols=false --nologo
}
Invoke-CheckedCommand -ErrorMessage "Failed to publish Gui (framework-dependent)" -Command {
    dotnet publish $GuiCsproj -c Release -r $Runtime --no-self-contained -o $FdDir -p:DebugType=none -p:DebugSymbols=false --nologo
}

Write-Host "=== 4. Publishing Self-Contained Release (GUI + CLI + .NET 10 runtime) ===" -ForegroundColor Cyan
Invoke-CheckedCommand -ErrorMessage "Failed to publish Project (self-contained)" -Command {
    dotnet publish $ProjectCsproj -c Release -r $Runtime --self-contained true -o $StagingScDir -p:DebugType=none -p:DebugSymbols=false --nologo
}
Invoke-CheckedCommand -ErrorMessage "Failed to publish Gui (self-contained)" -Command {
    dotnet publish $GuiCsproj -c Release -r $Runtime --self-contained true -o $StagingScDir -p:DebugType=none -p:DebugSymbols=false --nologo
}

foreach ($docName in @("README.md", "design.md", "DESIGN_DOCUMENT.md")) {
    $docPath = Join-Path $RepoRoot $docName
    if (Test-Path $docPath) {
        Copy-Item $docPath -Destination (Join-Path $StagingScDir $docName) -Force
    }
}

Write-Host "=== 5. Creating Portable Self-Contained ZIP package ===" -ForegroundColor Cyan
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $StagingScDir,
    $PortableZipPath,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false
)

Write-Host "=== 6. Publishing Standalone Single-File Self-Contained EXE ===" -ForegroundColor Cyan
Invoke-CheckedCommand -ErrorMessage "Failed to publish standalone single-file Gui" -Command {
    dotnet publish $GuiCsproj -c Release -r $Runtime --self-contained true `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
        -p:DebugType=none -p:DebugSymbols=false -o $StandaloneDir --nologo
}
Get-ChildItem $StandaloneDir -Filter "*.runtimeconfig.json" | Remove-Item -Force -ErrorAction SilentlyContinue

Write-Host "=== 7. Compiling Windows Uninstaller & Setup Installer (.exe) ===" -ForegroundColor Cyan
robocopy $StagingScDir $StagingInstallerDir /E /NFL /NDL /NJH /NJS | Out-Null

$UninstallExePath = Join-Path $StagingInstallerDir "Uninstall.exe"
$InstallerSources = @(
    (Join-Path $InstallerDir "InstallerCommon.cs"),
    (Join-Path $InstallerDir "SetupProgram.cs")
)

Invoke-CheckedCommand -ErrorMessage "Failed to compile Uninstall.exe" -Command {
    & $CscPath /nologo /optimize+ /target:winexe /platform:x64 /codepage:65001 `
        /define:UNINSTALLER_ONLY `
        /win32icon:$AppIcon `
        /r:System.dll,System.Drawing.dll,System.Windows.Forms.dll `
        /out:$UninstallExePath `
        $InstallerSources
}

[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $StagingInstallerDir,
    $PayloadZipPath,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false
)

Invoke-CheckedCommand -ErrorMessage "Failed to compile Setup Installer" -Command {
    & $CscPath /nologo /optimize+ /target:winexe /platform:x64 /codepage:65001 `
        /win32icon:$AppIcon `
        /r:System.dll,System.Drawing.dll,System.Windows.Forms.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll `
        "/resource:$PayloadZipPath,GenshinApp.Setup.payload.zip" `
        /out:$SetupExePath `
        $InstallerSources
}

Write-Host "=== 8. Generating SHA-256 checksums ===" -ForegroundColor Cyan
$HashTargets = @(
    $SetupExePath,
    $PortableZipPath,
    (Join-Path $StandaloneDir "GenshinGui.exe")
) + (Get-ChildItem $FdDir -File | Sort-Object Name | ForEach-Object { $_.FullName })

$ChecksumLines = foreach ($file in $HashTargets) {
    $hash = (Get-FileHash -Path $file -Algorithm SHA256).Hash.ToLowerInvariant()
    $rel = $file.Substring($DistRoot.Length + 1).Replace('\', '/')
    "$hash  $rel"
}
$ChecksumLines | Set-Content -Path $ChecksumsPath -Encoding UTF8

Remove-Item $ArtifactsRoot -Recurse -Force

Write-Host ""
Write-Host "=== Build Complete! Release artifacts in $DistRoot ===" -ForegroundColor Green
Get-ChildItem $DistRoot -Recurse -File | ForEach-Object {
    $rel = $_.FullName.Substring($DistRoot.Length + 1)
    "{0,-68} {1,10:N2} MB" -f $rel, ($_.Length / 1MB)
}
