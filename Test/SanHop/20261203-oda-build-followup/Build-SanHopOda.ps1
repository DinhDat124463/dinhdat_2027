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
Add-Type -ReferencedAssemblies (Join-Path $interopDir 'Microsoft.VisualStudio.Interop.dll') -TypeDefinition @"
using System;
public static class VsBuildSanHopOda {
    public static string Run(object instance) {
        var dte = (EnvDTE80.DTE2)instance;
        if (dte.Debugger.CurrentMode != EnvDTE.dbgDebugMode.dbgDesignMode || dte.Solution.SolutionBuild.BuildState == EnvDTE.vsBuildState.vsBuildStateInProgress)
            throw new InvalidOperationException("Visual Studio is running or building; no build started.");
        dte.Solution.SolutionBuild.BuildProject(dte.Solution.SolutionBuild.ActiveConfiguration.Name, "detailing-softs\\san_hop\\kcs_sanhop_oda\\kcs_sanhop_oda.vbproj", false);
        return "Started normal Debug build of kcs_sanhop_oda in Visual Studio with its project dependencies.";
    }
}
"@
[VsBuildSanHopOda]::Run($dte)