$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'ContextMenuManager\bin\Release\ContextMenuManager.exe'
if(-not (Test-Path -LiteralPath $exe)) { throw 'Release executable was not found.' }

$assembly = [Reflection.Assembly]::LoadFrom($exe)
$appStringType = $assembly.GetType('ContextMenuManager.Methods.AppString')
$loadStrings = $appStringType.GetMethod('LoadStrings', [Reflection.BindingFlags]::Static -bor
    [Reflection.BindingFlags]::Public -bor [Reflection.BindingFlags]::NonPublic)
$loadStrings.Invoke($null, $null) | Out-Null

$formType = $assembly.GetType('ContextMenuManager.MainForm')
$form = [Activator]::CreateInstance($formType, $true)
try {
    $baseType = $formType.BaseType
    $toolbar = $baseType.GetField('ToolBar').GetValue($form)
    $sidebar = $baseType.GetField('SideBar').GetValue($form)
    $mainBody = $baseType.GetField('MainBody').GetValue($form)

    if($form.Width -lt $form.MinimumSize.Width -or $form.Height -lt $form.MinimumSize.Height) {
        throw 'Form size is below its minimum size.'
    }
    if($toolbar.Height -le 0 -or $sidebar.Width -le 0 -or $mainBody.Width -le 0) {
        throw 'A root layout region has an invalid size.'
    }
    if($mainBody.Width -ne ($form.ClientSize.Width - $sidebar.Width)) {
        throw 'Main body width does not match client width minus sidebar width.'
    }
    if($form.Controls.Count -lt 4) { throw 'Root controls are incomplete.' }

    # 模拟相邻导航项切换，确认旧的选中面板已经被清除。
    $sidebar.SelectedIndex = 5
    [Windows.Forms.Application]::DoEvents()
    $sidebar.SelectedIndex = 6
    [Windows.Forms.Application]::DoEvents()
    $bitmap = New-Object Drawing.Bitmap($sidebar.Width, $sidebar.Height)
    try {
        $sidebar.DrawToBitmap($bitmap, (New-Object Drawing.Rectangle(0, 0, $sidebar.Width, $sidebar.Height)))
        $oldRowColor = $bitmap.GetPixel(10, $sidebar.TopSpace + 5 * $sidebar.ItemHeight + [int]($sidebar.ItemHeight / 2))
        $newRowColor = $bitmap.GetPixel(10, $sidebar.TopSpace + 6 * $sidebar.ItemHeight + [int]($sidebar.ItemHeight / 2))
        if($oldRowColor.ToArgb() -eq $sidebar.SelectedBackColor.ToArgb()) {
            throw 'Sidebar selected background remained at the previous row.'
        }
        if($newRowColor.ToArgb() -ne $sidebar.SelectedBackColor.ToArgb()) {
            throw 'Sidebar selected background was not rendered at the new row.'
        }
    }
    finally {
        $bitmap.Dispose()
    }

    Write-Output ('layout-test=passed; form={0}x{1}; client={2}x{3}; toolbar-height={4}; sidebar-width={5}; body-width={6}; root-controls={7}' -f
        $form.Width, $form.Height, $form.ClientSize.Width, $form.ClientSize.Height,
        $toolbar.Height, $sidebar.Width, $mainBody.Width, $form.Controls.Count)
}
finally {
    $form.Dispose()
}
