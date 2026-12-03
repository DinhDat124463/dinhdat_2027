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
using System.Text;
public static class VsReloadDiagnostic {
    public static string Inspect(object instance) {
        var dte = (EnvDTE80.DTE2)instance;
        var result = new StringBuilder();
        result.AppendLine("Mode=" + dte.Debugger.CurrentMode + "; Build=" + dte.Solution.SolutionBuild.BuildState);
        foreach (EnvDTE.Document document in dte.Documents)
            if (!document.Saved) result.AppendLine("UNSAVED: " + document.FullName);
        Dump(dte.ToolWindows.SolutionExplorer.UIHierarchyItems, "", result);
        foreach (EnvDTE.Command command in dte.Commands)
            if (command.Name.IndexOf("UnloadProject", StringComparison.OrdinalIgnoreCase) >= 0 || command.Name.IndexOf("ReloadProject", StringComparison.OrdinalIgnoreCase) >= 0)
                result.AppendLine("Command: " + command.Name + " Available=" + command.IsAvailable);
        return result.ToString();
    }
    static void Dump(EnvDTE.UIHierarchyItems items, string prefix, StringBuilder result) {
        foreach (EnvDTE.UIHierarchyItem item in items) {
            var path = prefix.Length == 0 ? item.Name : prefix + "\\" + item.Name;
            if (item.Name.IndexOf("sanhop", StringComparison.OrdinalIgnoreCase) >= 0) result.AppendLine("UI path: " + path);
            Dump(item.UIHierarchyItems, path, result);
        }
    }
}
"@
[VsReloadDiagnostic]::Inspect($dte)