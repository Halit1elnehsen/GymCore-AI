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
    if ($lib.Name -like 'runtimepack.*') {
        $runtime = $lib.Name.Substring('runtimepack.'.Length).ToLowerInvariant()
        $target = Join-Path $app "Notices/$runtime"
        New-Item -ItemType Directory -Force -Path $target | Out-Null
        Get-ChildItem (Join-Path $packages $runtime) -File | Where-Object { $_.Name.ToLowerInvariant() -cmatch 'license|notice' } | Copy-Item -Destination $target
        if (!(Get-ChildItem $target -Filter 'LICENSE*')) { throw 'Missing runtime notice' }
        continue
    }
    if (!$lib.Value.path) { continue }
    $folder = Join-Path $packages $lib.Value.path
    if (!(Test-Path $folder)) { throw "Missing package $folder" }
    $notices = Join-Path $app ('Notices/' + $lib.Value.path)
    New-Item -ItemType Directory -Force -Path $notices | Out-Null
    Get-ChildItem $folder | Where-Object { $_.Name.ToLowerInvariant() -cmatch 'license|notice|\.nuspec$' } | Copy-Item -Destination $notices -Recurse
}
if (Get-ChildItem $app -Recurse -File | Where-Object { $_.Name.ToLowerInvariant() -cmatch 'devexpress|secrets|appsettings|\.pfx$' }) { throw 'Invalid payload' }
Copy-Item (Join-Path $PSScriptRoot '*-LICENSE.txt') (Join-Path $app 'Notices')
if (!(Get-ChildItem "$app/Notices/questpdf/*/LICENSE.md")) { throw 'Missing QuestPDF notice' }
[System.IO.Compression.ZipFile]::CreateFromDirectory($app,$zip)
dotnet publish (Join-Path $PSScriptRoot 'Setup.csproj') -c Release "-p:Payload=$zip" -p:DebugType=None -o (Join-Path $out 'setup')
if ($LASTEXITCODE) { throw 'Setup failed' }
Write-Output $out
