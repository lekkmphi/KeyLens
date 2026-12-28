$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$publish = 'artifacts/windows-x64'
$installer = 'artifacts/installer'
if ((Test-Path $publish) -or (Test-Path $installer)) {
    throw 'Move the previous artifacts/windows-x64 and artifacts/installer folders before building.'
}
dotnet publish windows/KeyLens/KeyLens.csproj -c Release -r win-x64 --self-contained true -o $publish
if ($LASTEXITCODE) { throw 'Publish failed' }
# Preserve the runtime's legal files separately from KeyLens-Legal.
$runtimeRoot = Split-Path (Get-Command dotnet).Source
foreach ($name in @('LICENSE.txt', 'ThirdPartyNotices.txt')) {
    $destination = Join-Path $publish $name
    if (!(Test-Path $destination)) {
        Copy-Item -LiteralPath (Join-Path $runtimeRoot $name) -Destination $destination
    }
}
$compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (!(Test-Path $compiler)) { throw 'Install Inno Setup 6 first' }
$version = ([xml](Get-Content windows/KeyLens/KeyLens.csproj -Raw)).Project.PropertyGroup.Version
& $compiler /Qp "/DMyAppVersion=$version" windows/installer/KeyLens.iss
if ($LASTEXITCODE) { throw 'Setup compilation failed' }
$setup = Get-Item "$installer/KeyLens-$version-Windows-x64-Setup.exe"
$hash = (Get-FileHash $setup.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $($setup.Name)`n" | Set-Content -NoNewline -Encoding ascii "$($setup.FullName).sha256"
Write-Host "Created $($setup.Name) $hash"
