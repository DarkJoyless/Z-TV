# Build from the official scrcpy Windows x64 release or a local extracted copy.
[CmdletBinding()]
param([string]$RuntimePath)
$ErrorActionPreference = 'Stop'
if ($RuntimePath) { $RuntimePath = (Resolve-Path -LiteralPath $RuntimePath).Path }
Push-Location $PSScriptRoot
try {
    $work = Join-Path $PSScriptRoot ("build\" + [Guid]::NewGuid().ToString('N'))
    $stage = Join-Path $work 'runtime'
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    if (!$RuntimePath) {
        $archive = Join-Path $work 'scrcpy.zip'
        $url = 'https://github.com/Genymobile/scrcpy/releases/download/v5.0.1/scrcpy-win64-v5.0.1.zip'
        Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $archive
        Expand-Archive -LiteralPath $archive -DestinationPath $work
        $RuntimePath = Join-Path $work 'scrcpy-win64-v5.0.1'
    }
    foreach ($line in Get-Content runtime.sha256) {
        if ($line -notmatch '^([A-F0-9]{64})  ([a-zA-Z0-9_.-]+)$') { throw 'Invalid runtime manifest' }
        $expected = $Matches[1]
        $file = Join-Path $RuntimePath $Matches[2]
        if ((Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash -ne $expected) {
            throw "Unexpected runtime file: $file"
        }
        Copy-Item -LiteralPath $file -Destination $stage
    }
    Copy-Item assets\mark.png $stage
    Copy-Item THIRD-PARTY.txt (Join-Path $stage 'Notices.txt')
    Compress-Archive -Path "$stage\*" -DestinationPath "$work\runtime.zip"
    $fx = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
    $app = Join-Path $work 'ZTV.exe'
    $arguments = @(
        '/nologo', '/codepage:65001', '/target:winexe', "/out:$app", '/platform:x64', '/optimize+',
        "/resource:$work\runtime.zip,runtime.zip", '/r:System.IO.Compression.dll',
        '/win32icon:assets\z.ico', '/resource:src\MainWindow.xaml,ui.xaml',
        '/resource:assets\logo.png,logo.png', '/resource:assets\z.ico,z.ico',
        "/r:$fx\WPF\PresentationCore.dll", "/r:$fx\WPF\PresentationFramework.dll",
        "/r:$fx\WPF\WindowsBase.dll", '/r:System.Xaml.dll', 'src\ZTV.cs', 'src\Taskbar.cs'
    )
    & "$fx\csc.exe" @arguments
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
    $check = Join-Path $work 'smoke'
    New-Item -ItemType Directory -Path $check | Out-Null
    Copy-Item $app $check
    $process = Start-Process -FilePath "$check\ZTV.exe" -ArgumentList '--preview' -WorkingDirectory $check -WindowStyle Hidden -Wait -PassThru
    if (Test-Path "$check\problem.txt") { throw (Get-Content "$check\problem.txt" -Raw) }
    if ($process.ExitCode -ne 0 -or !(Test-Path "$check\passed.txt")) { throw 'Offline tests failed' }
    New-Item -ItemType Directory -Path dist -Force | Out-Null
    Copy-Item $app dist -Force
    Copy-Item "$check\Welcome.png" dist -Force
    Write-Host 'Offline tests passed. Built dist\ZTV.exe'
} finally {
    Pop-Location
}

