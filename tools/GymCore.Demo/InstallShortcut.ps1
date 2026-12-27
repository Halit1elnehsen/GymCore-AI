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
$link = Join-Path $desktop 'GymCore AI Demo.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($link)
if ((Test-Path -LiteralPath $link) -and $shortcut.TargetPath -ne $exe.FullName) { throw 'Existing shortcut has another target.' }
$shortcut.TargetPath = $exe.FullName
$shortcut.Arguments = '--demo'
$shortcut.WorkingDirectory = $exe.DirectoryName
$shortcut.IconLocation = "$($exe.FullName),0"
$shortcut.Description = 'GymCore AI - SENTETIK DEMO'
$shortcut.Save()
