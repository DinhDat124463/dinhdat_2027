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
'Solution: ' + $dte.Solution.FullName
'Debug mode: ' + $dte.Debugger.CurrentMode
'Last build errors: ' + $dte.Solution.SolutionBuild.LastBuildInfo
'Active configuration: ' + $dte.Solution.SolutionBuild.ActiveConfiguration.Name
'Startup projects: ' + ($dte.Solution.SolutionBuild.StartupProjects -join ', ')
foreach ($pane in $dte.ToolWindows.OutputWindow.OutputWindowPanes) {
    if ($pane.Name -match 'Build|Debug') {
        $content = $pane.TextDocument.StartPoint.CreateEditPoint().GetText($pane.TextDocument.EndPoint)
        $path = Join-Path $PSScriptRoot ('vs-output-' + $pane.Name + '.txt')
        [System.IO.File]::WriteAllText($path, $content)
        'Output saved: ' + $path
        $content -split "`r?`n" | Select-Object -Last 100
    }
}
'Processes being debugged:'
foreach ($proc in $dte.Debugger.DebuggedProcesses) { '{0}: {1}' -f $proc.ProcessID, $proc.Name }
'Errors:'
foreach ($item in $dte.ToolWindows.ErrorList.ErrorItems) { '{0}({1}): [{2}] {3}' -f $item.FileName, $item.Line, $item.Project, $item.Description }$output = $dte.Windows.Item([EnvDTE.Constants]::vsWindowKindOutput).Object
$panes = $output.OutputWindowPanes
'Output panes: ' + $panes.Count
for ($i = 1; $i -le $panes.Count; $i++) {
    $pane = $panes.Item($i)
    'Pane: ' + $pane.Name
    if ($pane.Name -match 'Build|Debug') {
        $content = $pane.TextDocument.StartPoint.CreateEditPoint().GetText($pane.TextDocument.EndPoint)
        $path = Join-Path $PSScriptRoot ('vs-output-' + $pane.Name + '.txt')
        [System.IO.File]::WriteAllText($path, $content)
        $content -split "`r?`n" | Select-Object -Last 100
    }
}
'Build.BuildSolution IsAvailable: ' + $dte.Commands.Item('Build.BuildSolution').IsAvailable
'Debug.StopDebugging IsAvailable: ' + $dte.Commands.Item('Debug.StopDebugging').IsAvailable
$interopDir = 'C:\Program Files\Microsoft Visual Studio\2022\Community\Common7\IDE\PublicAssemblies'
Add-Type -ReferencedAssemblies (Join-Path $interopDir 'envdte.dll'), (Join-Path $interopDir 'envdte80.dll'), (Join-Path $interopDir 'Microsoft.VisualStudio.Interop.dll') -TypeDefinition @"
using System;
using System.IO;
using System.Text;
public static class VsDiagnosticOutput {
    public static string Read(object instance, string directory) {
        var dte = (EnvDTE80.DTE2)instance;
        var result = new StringBuilder();
        var panes = dte.ToolWindows.OutputWindow.OutputWindowPanes;
        result.AppendLine("Typed Output panes: " + panes.Count);
        for (int i = 1; i <= panes.Count; i++) {
            var pane = panes.Item(i);
            result.AppendLine("Pane: " + pane.Name);
            if (pane.Name.IndexOf("Build", StringComparison.OrdinalIgnoreCase) < 0 && pane.Name.IndexOf("Debug", StringComparison.OrdinalIgnoreCase) < 0) continue;
            var text = pane.TextDocument.StartPoint.CreateEditPoint().GetText(pane.TextDocument.EndPoint);
            File.WriteAllText(Path.Combine(directory, "vs-output-" + pane.Name + ".txt"), text);
            result.AppendLine("Saved " + text.Length + " characters.");
        }
        var errors = dte.ToolWindows.ErrorList.ErrorItems;
        result.AppendLine("Typed Error count: " + errors.Count);
        for (int i = 1; i <= Math.Min(errors.Count, 30); i++) {
            var item = errors.Item(i);
            result.AppendLine("[" + item.Project + "] " + item.FileName + "(" + item.Line + "): " + item.Description);
        }
        return result.ToString();
    }
}
"@
[VsDiagnosticOutput]::Read($dte, $PSScriptRoot)

Add-Type -ReferencedAssemblies (Join-Path $interopDir 'Microsoft.VisualStudio.Interop.dll') -TypeDefinition @"
using System;
using System.Text;
public static class VsDiagnosticProjects {
    public static string Read(object instance) {
        var dte = (EnvDTE80.DTE2)instance;
        var result = new StringBuilder();
        foreach (EnvDTE.Project project in dte.Solution.Projects) ReadProject(project, result);
        foreach (EnvDTE.SolutionContext context in dte.Solution.SolutionBuild.ActiveConfiguration.SolutionContexts) {
            if (context.ProjectName.IndexOf("sanhop", StringComparison.OrdinalIgnoreCase) >= 0)
                result.AppendLine("Config: " + context.ProjectName + " " + context.ConfigurationName + " " + context.PlatformName + " Build=" + context.ShouldBuild);
        }
        return result.ToString();
    }
    static void ReadProject(EnvDTE.Project project, StringBuilder result) {
        if (project == null) return;
        if (project.Name == "kcs_sanhop_oda" || project.Name == "kcs_sanhop_app") {
            result.AppendLine("Project: " + project.FullName);
            var vsProject = project.Object as VSLangProj.VSProject;
            if (vsProject != null) foreach (VSLangProj.Reference reference in vsProject.References) {
                if (reference.Name.IndexOf("kcs_", StringComparison.OrdinalIgnoreCase) >= 0 || reference.Name.IndexOf("QC02", StringComparison.OrdinalIgnoreCase) >= 0)
                    result.AppendLine("Reference: " + reference.Name + " -> " + reference.Path);
            }
        }
        if (project.Kind == EnvDTE80.ProjectKinds.vsProjectKindSolutionFolder && project.ProjectItems != null)
            foreach (EnvDTE.ProjectItem item in project.ProjectItems) ReadProject(item.SubProject, result);
    }
}
"@
[VsDiagnosticProjects]::Read($dte)
