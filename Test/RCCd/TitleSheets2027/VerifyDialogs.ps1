$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'bin'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data
foreach($name in 'Newtonsoft.Json','kcs_common','kcs_drawingvisual','kcs_rccd_common','kcs_rcb_core','kcs_rccd_core','kcs_common_wpf','kcs_common_wpf_v2') {
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin ($name+'.dll')))
}
$app=New-Object System.Windows.Application
foreach($mode in 'Open','Save') {
 $options=New-Object kcs_common_wpf_v2.KcsFileSaveOptions
 $options.Mode=[Enum]::Parse([kcs_common_wpf_v2.KcsFileDialogMode],$mode)
 $options.DefaultExtension='.rccd26'
 $options.FileTypeDescription='Du an RCCd'
 $dialog=New-Object kcs_common_wpf_v2.vFileSaveDialog -ArgumentList $options
 if($null -eq $dialog.Content){throw ('Dialog failed '+$mode)}
 $dialog.Close()
 Write-Output ('KCS dialog constructed '+$mode)
}
$files=New-Object kcs_rccd_core.clsRccdProjectFile
$project=$null
if(-not $files.Load_Project((Join-Path $PSScriptRoot 'Columns.rccd26'),[ref]$project)){throw ($files.msg_error -join [Environment]::NewLine)}
$path=Join-Path $PSScriptRoot ('DialogSave-'+[Guid]::NewGuid().ToString('N')+'.rccd26')
if(-not $files.Save_Project($path,$project,$true)){throw ($files.msg_error -join [Environment]::NewLine)}
$original=[IO.File]::ReadAllText($path)
if($files.Save_Project($path,$project,$true)){throw 'CreateNew overwrote existing target'}
if([IO.File]::ReadAllText($path) -cne $original){throw 'Existing file changed'}
if(-not $files.Save_Project($path,$project,$false)){throw 'Normal save failed'}
Write-Output 'Project save respects CreateNew and normal overwrite'
