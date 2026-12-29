param([Parameter(Mandatory)][string]$Executable)
$ErrorActionPreference = 'Stop'
$exe = Get-Item -LiteralPath $Executable
if ($exe.Name -ne 'GymCore.Presentation.exe') { throw 'Unexpected application.' }
$dll = Join-Path $exe.DirectoryName 'GymCore.Presentation.dll'
$bytes = [IO.File]::ReadAllBytes($dll)
# CLR user strings may start at either byte alignment. Never execute the candidate.
$even = [Text.Encoding]::Unicode.GetString($bytes)
$odd = [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1)
foreach ($token in '--demo','ConnectionStrings__GymCoreDemo') {
    if (!$even.Contains($token) -and !$odd.Contains($token)) { throw 'Demo support missing.' }
}
$desktop = [Environment]::GetFolderPath('Desktop')

$shell = New-Object -ComObject WScript.Shell
$items = @(
    @{ Name = 'GymCore AI Standard'; Arguments = '' },
    @{ Name = 'GymCore AI Demo'; Arguments = '--demo' }
)
# Check every target before changing either shortcut.
foreach ($item in $items) {
    $link = Join-Path $desktop ($item.Name + '.lnk')
    if (Test-Path -LiteralPath $link) {
        $saved = $shell.CreateShortcut($link)
        if ($saved.TargetPath -ne $exe.FullName) { throw 'Existing shortcut has another target.' }
    }
}
foreach ($item in $items) {
    $link = Join-Path $desktop ($item.Name + '.lnk')
    $shortcut = $shell.CreateShortcut($link)
    $shortcut.TargetPath = $exe.FullName
    $shortcut.Arguments = $item.Arguments
    $shortcut.WorkingDirectory = $exe.DirectoryName
    $shortcut.IconLocation = "$($exe.FullName),0"
    $shortcut.Description = $item.Name
    $shortcut.Save()
    $saved = $shell.CreateShortcut($link)
    if ($saved.TargetPath -ne $exe.FullName -or $saved.Arguments -ne $item.Arguments) {
        throw 'Shortcut verification failed.'
    }
}
