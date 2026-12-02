using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using kcs_rcb_core;
using clsSYS_VAR = kcs_rcb_core.clsSYS_VAR;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;

static class KiemTraMau {
    [STAThread] static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            foreach (var ext in new[] { ".dll", ".exe" }) {
                var p = Path.Combine(args[1], new AssemblyName(e.Name).Name + ext);
                if (File.Exists(p)) return Assembly.LoadFrom(p);
            }
            return null;
        };
        try { return Run(args[0], args[2]); } catch (Exception ex) { Console.WriteLine("EXCEPTION " + ex); return 2; }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(string input, string output) {
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings = new clsSYS_VAR.cSTR_Config_Settings(); settings.Set_Default(); clsSYS_VAR.SYS_Config_Settings = settings;
        Project project = null; var errors = new List<string>();
        if (!kcs_rcb_app.clsRCB_Project.Try_Load(input, ref project, ref errors)) { Console.WriteLine("LOAD FAIL " + string.Join(" | ", errors)); return 1; }
        int fail = 0;
        foreach (var floor in project.Floors) foreach (var beam in floor.Beams) {
            var msgs = new List<string>(); kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData drawing = null;
            bool ok = clsRCB_DesignerRender.Try_RCB_Render(beam.Model, ref drawing, ref msgs);
            var bars = string.Join(" ", beam.Model.Design.Where(b => b.SNode.IsSpanStation || b.ENode.IsSpanStation).Select(b => b.SNode.Distance + "-" + b.ENode.Distance));
            Console.WriteLine(floor.Name + " / " + beam.Name + ": render=" + ok + " " + string.Join(" | ", msgs) + " | moc: " + bars);
            if (!ok) fail++;
        }
        errors.Clear();
        if (!kcs_rcb_app.clsRCB_Project.Try_Save(project, output, ref errors)) { Console.WriteLine("SAVE FAIL " + string.Join(" | ", errors)); return 1; }
        Project again = null; errors.Clear();
        bool reloaded = kcs_rcb_app.clsRCB_Project.Try_Load(output, ref again, ref errors);
        Console.WriteLine("SAVE+RELOAD " + reloaded + " " + string.Join(" | ", errors));
        return fail == 0 && reloaded ? 0 : 1;
    }
}


