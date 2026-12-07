[CmdletBinding()]
param([string]$AutoCADDir, [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$names = 'MyCADToolBox.Manager', 'MyCADToolBox.AutoCAD'
foreach ($name in $names) {
    $project = Join-Path $root "src/$name/$name.csproj"
    $buildArgs = @('build', $project, '--configuration', $Configuration, '--nologo')
    if ($name -eq 'MyCADToolBox.AutoCAD' -and $AutoCADDir) { $buildArgs += "-p:AutoCADDir=$AutoCADDir" }
    & dotnet @buildArgs
    if ($LASTEXITCODE) { throw "构建 $name 失败。" }
}

$artifacts = Join-Path $root 'artifacts'
$folder = Join-Path $artifacts 'AutoCAD2020'
[void][IO.Directory]::CreateDirectory($folder)
$manager = Join-Path $root "src/MyCADToolBox.Manager/bin/$Configuration/net48"
$plugin = Join-Path $root "src/MyCADToolBox.AutoCAD/bin/$Configuration/net48"
$files = @(
    "$manager/MyCADToolBox.Manager.exe", "$manager/MyCADToolBox.Manager.exe.config",
    "$manager/MyCADToolBox.Core.dll", "$plugin/MyCADToolBox.AutoCAD.dll",
    "$root/samples/TwoMarks.lsp", "$root/LICENSE", "$root/README.md", "$root/README.en.md"
)
$packed = foreach ($file in $files) {
    Copy-Item -LiteralPath $file -Destination $folder -Force -PassThru
}
$zip = Join-Path $artifacts 'MyCADToolBox-AutoCAD2020.zip'
Compress-Archive -LiteralPath $packed.FullName -DestinationPath $zip -Force
Write-Output "试用目录 $folder"
Write-Output "试用包 $zip"
