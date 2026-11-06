param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'ContextMenuManager.sln'
$exe = Join-Path $root 'ContextMenuManager\bin\Release\ContextMenuManager.exe'
$frameworkPath = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319'
$msbuildCandidates = @(
    'C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\MSBuild.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe'
)

function Assert-Condition([bool]$condition, [string]$message) {
    if(-not $condition) { throw $message }
}

$msbuild = $msbuildCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
Assert-Condition ($SkipBuild -or $null -ne $msbuild) 'MSBuild was not found.'

if(-not $SkipBuild) {
    $buildArgs = @(
        $project,
        '/t:Build',
        '/p:Configuration=Release',
        '/p:Platform=Any CPU',
        "/p:FrameworkPathOverride=$frameworkPath",
        '/nologo',
        '/verbosity:minimal'
    )
    & $msbuild $buildArgs
    Assert-Condition ($LASTEXITCODE -eq 0) 'Release build failed.'
}

Assert-Condition (Test-Path -LiteralPath $exe) 'Release executable was not found.'
$started = @()
$testStart = Get-Date
try {
    $first = Start-Process -FilePath $exe -PassThru
    $started += $first.Id
    Start-Sleep -Seconds 4
    $running = Get-Process -Id $first.Id -ErrorAction SilentlyContinue
    Assert-Condition ($null -ne $running -and $running.Responding) 'Application did not remain responsive.'
    Assert-Condition ($running.MainWindowTitle -eq 'Windows' + [char]0x53f3 + [char]0x952e + [char]0x7ba1 + [char]0x7406) 'Unexpected main window title.'

    $second = Start-Process -FilePath $exe -PassThru
    $started += $second.Id
    Start-Sleep -Seconds 2
    $instances = @(Get-Process -Name ContextMenuManager -ErrorAction SilentlyContinue)
    Assert-Condition ($instances.Count -eq 1) 'Single-instance protection failed.'

    $configDir = Join-Path $root 'ContextMenuManager\bin\Release\Config'
    Assert-Condition (Test-Path (Join-Path $configDir 'Config.ini')) 'Config.ini was not generated.'
    $xmlFiles = Get-ChildItem (Join-Path $configDir 'Dictionaries\Web') -Filter '*.xml'
    foreach($file in $xmlFiles) { [xml](Get-Content -Raw $file.FullName) | Out-Null }
    Write-Output ('smoke-test=passed; xml={0}; pid={1}' -f $xmlFiles.Count, $first.Id)
}
finally {
    foreach($id in $started) {
        $process = Get-Process -Id $id -ErrorAction SilentlyContinue
        if($null -ne $process) { Stop-Process -Id $id -Force }
    }
    Get-Process -Name ContextMenuManager -ErrorAction SilentlyContinue | ForEach-Object {
        try {
            if($_.StartTime -ge $testStart -and $_.Path -eq $exe) {
                Stop-Process -Id $_.Id -Force
            }
        }
        catch { }
    }
}
