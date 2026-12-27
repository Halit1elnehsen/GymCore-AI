$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$out = Join-Path $root ('tmp/Standard-' + [Guid]::NewGuid().ToString('N'))
$app = Join-Path $out 'app'
$zip = Join-Path $out 'app.zip'
dotnet publish (Join-Path $root 'src/GymCore.Presentation') -c Release -r win-x64 --self-contained true -p:DebugType=None -o $app
if ($LASTEXITCODE) { throw 'Publish failed' }
$deps = Get-Content (Join-Path $app 'GymCore.Presentation.deps.json') -Raw | ConvertFrom-Json
$packages = if ($env:NUGET_PACKAGES) { $env:NUGET_PACKAGES } else { Join-Path $HOME '.nuget/packages' }
foreach ($lib in $deps.libraries.PSObject.Properties) {
    if ($lib.Name -match 'DevExpress') { throw 'Unexpected dependency' }
    if (!$lib.Value.path) { continue }
    $folder = Join-Path $packages $lib.Value.path
    if (!(Test-Path $folder)) { continue }
    $notices = Join-Path $app ('Notices/' + $lib.Value.path)
    New-Item -ItemType Directory -Force -Path $notices | Out-Null
    Get-ChildItem $folder | Where-Object { $_.Name -match 'license|notice|\.nuspec$' } | Copy-Item -Destination $notices -Recurse
}
if (Get-ChildItem $app -Recurse -File | Where-Object { $_.Name -match 'DevExpress|secrets|appsettings|\.pfx$' }) { throw 'Invalid payload' }
[System.IO.Compression.ZipFile]::CreateFromDirectory($app,$zip)
dotnet publish (Join-Path $PSScriptRoot 'Setup.csproj') -c Release "-p:Payload=$zip" -p:DebugType=None -o (Join-Path $out 'setup')
if ($LASTEXITCODE) { throw 'Setup failed' }
Write-Output $out
