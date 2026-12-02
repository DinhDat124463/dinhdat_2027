$ErrorActionPreference='Stop'
$acad='C:\Program Files\Autodesk\AutoCAD 2023';$bin="$PSScriptRoot\AutoCAD2023\bin"
Add-Type -Path "$PSScriptRoot\BaselineProbe.cs" -ReferencedAssemblies "$acad\AcDbMgd.dll","$acad\AcMgd.dll","$acad\AcCoreMgd.dll","$bin\kcs_common.dll","$bin\kcs_drawingvisual.dll","$bin\kcs_sanhop_core.dll","$bin\Newtonsoft.Json.dll",'System.Core','WindowsBase','PresentationCore','PresentationFramework' -OutputAssembly "$bin\BaselineProbe.dll"

