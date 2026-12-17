param(
    [switch]$SkipSmoke
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'ContextMenuManager\bin\Release\ContextMenuManager.exe'

function Assert-Condition([bool]$condition, [string]$message) {
    if(-not $condition) { throw $message }
}

Assert-Condition (Test-Path -LiteralPath $exe) 'Release executable was not found.'

if(-not $SkipSmoke) {
    $runner = Get-Command pwsh -ErrorAction SilentlyContinue
    if($null -eq $runner) { $runner = Get-Command powershell -ErrorAction Stop }
    & $runner.Source -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'smoke-test.ps1')
    Assert-Condition ($LASTEXITCODE -eq 0) 'Smoke test failed.'

    $layoutRunner = Get-Command powershell -ErrorAction Stop
    & $layoutRunner.Source -NoProfile -STA -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'layout-test.ps1')
    Assert-Condition ($LASTEXITCODE -eq 0) 'Layout test failed.'
}

[Reflection.Assembly]::LoadFrom($exe) | Out-Null
$registryPath = 'HKCU\Software\ContextMenuManager.Test.' + [guid]::NewGuid().ToString('N')
$registrySubPath = $registryPath.Substring(5)

try {
    $key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($registrySubPath)
    $key.SetValue('Probe', 'ok')
    $child = $key.CreateSubKey('Child')
    $child.Dispose()
    $key.Dispose()

    $readKey = [BluePointLilac.Methods.RegistryEx]::GetRegistryKey($registryPath)
    $value = $readKey.GetValue('Probe')
    $readKey.Dispose()
    Assert-Condition ($value -eq 'ok') 'Registry read failed.'

    [BluePointLilac.Methods.RegistryEx]::DeleteValue($registryPath, 'Probe', $true)
    $readKey = [BluePointLilac.Methods.RegistryEx]::GetRegistryKey($registryPath)
    $value = $readKey.GetValue('Probe')
    $readKey.Dispose()
    Assert-Condition ($null -eq $value) 'Registry value deletion failed.'

    [BluePointLilac.Methods.RegistryEx]::DeleteKeyTree($registryPath, $true)
    $readKey = [BluePointLilac.Methods.RegistryEx]::GetRegistryKey($registryPath)
    Assert-Condition ($null -eq $readKey) 'Registry tree deletion failed.'

    $client = New-Object BluePointLilac.Controls.UAWebClient
    try {
        Assert-Condition ($null -eq $client.GetWebString('http://example.com')) 'HTTP URL was accepted.'
        Assert-Condition (-not $client.WebStringToFile('', 'https://example.com/file')) 'Empty path was accepted.'
    }
    finally {
        $client.Dispose()
    }

    $iniPath = [IO.Path]::GetTempFileName()
    try {
        $writer = New-Object BluePointLilac.Methods.IniWriter($iniPath)
        $writer.SetValue('General', 'Probe', $null)
    }
    finally {
        Remove-Item -LiteralPath $iniPath -Force -ErrorAction SilentlyContinue
    }

    $iniText = @'
preamble=value]
  # ignore=comment
  [General]
    Probe = first
    probe = second
    Equals = one=two
  [Broken
    Leaked = no
  [GENERAL]
    Other = no
  [Next]
    Probe = next
'@
    $iniReader = New-Object BluePointLilac.Methods.IniReader
    $iniReader.LoadStringBuilder((New-Object System.Text.StringBuilder($iniText)))
    Assert-Condition ($iniReader.Sections.Length -eq 2) 'INI preamble or duplicate section was not ignored.'
    Assert-Condition ($iniReader.GetValue('general', 'probe') -eq 'first') 'INI first value was not retained.'
    Assert-Condition ($iniReader.GetValue('General', 'Equals') -eq 'one=two') 'INI value containing equals was altered.'
    Assert-Condition ($iniReader.GetValue('General', 'Leaked') -eq '') 'Malformed INI section leaked into previous section.'
    Assert-Condition ($iniReader.GetValue('General', 'Other') -eq '') 'Duplicate INI section was merged.'
    Assert-Condition ($iniReader.GetValue('Next', 'Probe') -eq 'next') 'Indented INI section was not loaded.'
    $iniReader.LoadStringBuilder($null)
    Assert-Condition ($iniReader.Sections.Length -eq 0) 'Null INI input did not reset the reader.'

    Write-Output 'regression-test=passed; registry=isolated; network-input=validated; ini-null=validated'
}
finally {
    try {
        [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKeyTree($registrySubPath, $false)
    }
    catch { }
}
