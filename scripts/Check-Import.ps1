# Run with Windows PowerShell 5.1 (STA) after Build.ps1.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms
$root = Split-Path $PSScriptRoot
$bin = Join-Path $root 'artifacts/AutoCAD2020'
$sample = Join-Path $bin 'TwoMarks.lsp'
[void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'MyCADToolBox.Core.dll'))
$manager = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'MyCADToolBox.Manager.exe'))
$review = $manager.GetType('MyCADToolBox.Manager.ImportForm', $true)
$flags = [Reflection.BindingFlags]'NonPublic,Instance'
$dir = Join-Path ([IO.Path]::GetTempPath()) ('mycadtoolbox-import-' + [guid]::NewGuid().ToString('N'))
$previous = $env:MYCADTOOLBOX_CONFIG
try {
    $env:MYCADTOOLBOX_CONFIG = Join-Path $dir 'toolbox.json'
    $library = [MyCADToolBox.Core.LibraryStore]::Read()
    $group = $library.Groups[0]
    $ctor = $review.GetConstructors($flags)[0]
    $form = $ctor.Invoke(@($library, $group.Id, $sample.PSObject.BaseObject, $false))
    try {
        $grid = $review.GetField('grid', $flags).GetValue($form)
        if ($grid.Rows.Count -ne 2 -or $grid.Rows[1].Cells['command'].Value -ne 'MCTBMARKB') { throw '没有识别出两条命令。' }
        $grid.Rows[1].Cells['alias'].Value = '第二标记'
        [void]$review.GetMethod('Commit', $flags).Invoke($form, $null)
        if ($form.DialogResult -ne 'OK') { throw '一次确认未保存。' }
    } finally { $form.Dispose() }
    $saved = [MyCADToolBox.Core.LibraryStore]::Read()
    if ($saved.Commands.Count -ne 2 -or $saved.Groups[0].Buttons.Count -ne 2 -or
        $saved.Groups[0].Buttons[1].DisplayName -ne '第二标记') { throw '组、顺序或按钮名未保留。' }
    $main = $manager.GetType('MyCADToolBox.Manager.ManagerForm').GetConstructors($flags)[0].Invoke(@($saved))
    try {
        $main.CreateControl()
        if ($main.Text -ne '我的工具箱 · 管理器') { throw '管理器窗口未就绪。' }
    } finally { $main.Dispose() }
    $again = $ctor.Invoke(@($saved, $group.Id, $sample.PSObject.BaseObject, $false))
    try {
        $grid = $review.GetField('grid', $flags).GetValue($again)
        if ($grid.Rows[0].Cells['state'].Value -ne '本组已有' -or
            $review.GetField('confirm', $flags).GetValue($again).Enabled) { throw '重复导入时仍可添加。' }
    } finally { $again.Dispose() }
    Write-Output '验证通过，从常用组一次加入两条命令，重开后保留顺序和别名，再次导入识别出本组已有。'
} finally {
    $env:MYCADTOOLBOX_CONFIG = $previous
    if ([IO.File]::Exists((Join-Path $dir 'toolbox.json'))) { [IO.File]::Delete((Join-Path $dir 'toolbox.json')) }
    if ([IO.Directory]::Exists($dir)) { [IO.Directory]::Delete($dir) }
}
