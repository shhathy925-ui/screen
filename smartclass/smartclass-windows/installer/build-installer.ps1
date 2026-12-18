# SMARTCLASS Windows Self-Contained 64-bit Installer Builder
# Produces: dist\SMARTCLASS_Setup.exe
# Prerequisites on Windows build machine: .NET 8 SDK + Inno Setup 6 (ISCC.exe)

$ErrorActionPreference = "Stop"

$RepoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
$SolutionPath = Join-Path $RepoRoot "SmartClass.sln"
$DesktopProj = Join-Path $RepoRoot "src\SmartClass.Desktop\SmartClass.Desktop.csproj"
$PublishDir = Join-Path $RepoRoot "publish\win-x64"
$DistDir = Join-Path $RepoRoot "dist"
$IssScript = Join-Path $PSScriptRoot "SmartClassSetup.iss"

Write-Host "=== 1. Verifying Build Toolchain ===" -ForegroundColor Cyan
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET 8 SDK is not installed. Install with: winget install Microsoft.DotNet.SDK.8"
}

$IsccCandidates = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -ErrorAction SilentlyContinue),
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles}\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) }

$IsccPath = $IsccCandidates | Select-Object -First 1
if (-not $IsccPath) {
    throw "Inno Setup 6 (ISCC.exe) is not installed. Install with: winget install JRSoftware.InnoSetup"
}
Write-Host "Using dotnet: $((dotnet --version))" -ForegroundColor Green
Write-Host "Using ISCC:   $IsccPath" -ForegroundColor Green

Write-Host "`n=== 2. Restoring & Running Automated xUnit Tests ===" -ForegroundColor Cyan
dotnet restore $SolutionPath
dotnet test $SolutionPath -c Release --verbosity normal
if ($LASTEXITCODE -ne 0) {
    throw "Automated xUnit tests failed. Aborting installer build."
}

Write-Host "`n=== 3. Publishing Self-Contained 64-bit Windows Application (win-x64) ===" -ForegroundColor Cyan
if (Test-Path $PublishDir) {
    Remove-Item -Path $PublishDir -Recurse -Force
}

dotnet publish $DesktopProj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishReadyToRun=true `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $PublishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed."
}

# Verify critical self-contained & offline native binaries exist
$RequiredFiles = @("SMARTCLASS.exe", "e_sqlite3.dll", "pdfium.dll")
foreach ($req in $RequiredFiles) {
    $found = Get-ChildItem -Path $PublishDir -Filter $req -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $found) {
        throw "Required offline runtime binary '$req' was not found in publish output '$PublishDir'."
    }
    Write-Host "Verified bundled binary: $($found.FullName)" -ForegroundColor Green
}

Write-Host "`n=== 4. Compiling SMARTCLASS_Setup.exe with Inno Setup 6 ===" -ForegroundColor Cyan
New-Item -ItemType Directory -Path $DistDir -Force | Out-Null
& $IsccPath $IssScript
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup compilation failed."
}

$InstallerPath = Join-Path $DistDir "SMARTCLASS_Setup.exe"
if (-not (Test-Path $InstallerPath)) {
    throw "Expected installer '$InstallerPath' was not created."
}

$Hash = (Get-FileHash -Path $InstallerPath -Algorithm SHA256).Hash
"$Hash  SMARTCLASS_Setup.exe" | Set-Content -Path "$InstallerPath.sha256" -Encoding ASCII
$SizeMb = [Math]::Round((Get-Item $InstallerPath).Length / 1MB, 2)

Write-Host "`n=== SUCCESS ===" -ForegroundColor Green
Write-Host "Installer: $InstallerPath ($SizeMb MB)" -ForegroundColor Green
Write-Host "SHA-256:   $Hash" -ForegroundColor Green
