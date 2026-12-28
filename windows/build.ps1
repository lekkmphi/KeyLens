$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot)
$publish = 'artifacts/windows-x64'
$installer = 'artifacts/installer'
if ((Test-Path $publish) -or (Test-Path $installer)) {
    throw 'Move the previous artifacts/windows-x64 and artifacts/installer folders before building.'
}
dotnet publish windows/KeyLens/KeyLens.csproj -c Release -r win-x64 --self-contained true -o $publish
if ($LASTEXITCODE) { throw 'Publish failed' }
$compiler = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (!(Test-Path $compiler)) { throw 'Install Inno Setup 6 first' }
& $compiler /Qp windows/installer/KeyLens.iss
if ($LASTEXITCODE) { throw 'Setup compilation failed' }
$setup = Get-Item "$installer/KeyLens-1.0.1-Windows-x64-Setup.exe"
$hash = (Get-FileHash $setup.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
"$hash  $($setup.Name)" | Set-Content -Encoding ascii "$($setup.FullName).sha256"
Write-Host "Created $($setup.Name) $hash"
