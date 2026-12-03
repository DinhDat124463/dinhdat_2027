$ErrorActionPreference = 'Stop'
$env:TEMP = $PSScriptRoot
$env:TMP = $PSScriptRoot
Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
public static class VsDiagnosticRot {
    [DllImport("ole32.dll")] static extern int GetRunningObjectTable(int reserved, out IRunningObjectTable table);
    [DllImport("ole32.dll")] static extern int CreateBindCtx(int reserved, out IBindCtx context);
    public static object Find(string target) {
        IRunningObjectTable table; IBindCtx context;
        Marshal.ThrowExceptionForHR(GetRunningObjectTable(0, out table));
        Marshal.ThrowExceptionForHR(CreateBindCtx(0, out context));
        IEnumMoniker enumerator; table.EnumRunning(out enumerator);
        var entries = new IMoniker[1];
        while (enumerator.Next(1, entries, IntPtr.Zero) == 0) {
            string name; entries[0].GetDisplayName(context, null, out name);
            if (name == target) { object value; table.GetObject(entries[0], out value); return value; }
        }
        throw new InvalidOperationException("Visual Studio session not found: " + target);
    }
}
"@
[void][System.Reflection.Assembly]::LoadFrom('C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\PublicAssemblies\envdte.dll')
$dte = [VsDiagnosticRot]::Find('!VisualStudio.DTE.17.0:21104')
$interopDir = 'C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\PublicAssemblies'
[void][System.Reflection.Assembly]::LoadFrom((Join-Path $interopDir 'Microsoft.VisualStudio.Interop.dll'))

$dte.ExecuteCommand('Project.ReloadProject', '')
'Reloaded ODA'
