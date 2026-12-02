$ErrorActionPreference='Stop'
$acad='C:\Program Files\Autodesk\AutoCAD 2023'
Add-Type -Path "$PSScriptRoot\TemplateProbe.cs" -ReferencedAssemblies "$acad\AcDbMgd.dll","$acad\AcMgd.dll","$acad\AcCoreMgd.dll",'System.Web.Extensions','System.Core' -OutputAssembly "$PSScriptRoot\TemplateProbe.dll"
