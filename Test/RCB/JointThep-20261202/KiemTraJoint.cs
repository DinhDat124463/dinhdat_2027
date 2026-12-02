using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using kcs_rcb_core;
using clsSYS_VAR = kcs_rcb_core.clsSYS_VAR;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;

// Đối chiếu định nghĩa joint thép: dựng D2 (tầng 2, tệp mẫu) với các biến thể nhịp 2 và in các mảnh thép sau renderer.
// args: bin, file
static class KiemTraJoint {
    [STAThread] static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            foreach (var ext in new[] { ".dll", ".exe" }) {
                var p = Path.Combine(args[0], new AssemblyName(e.Name).Name + ext);
                if (File.Exists(p)) return Assembly.LoadFrom(p);
            }
            return null;
        };
        try { return Run(args[1]); } catch (Exception ex) { Console.WriteLine("EXCEPTION " + ex); return 2; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(string file) {
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var defaults = new clsSYS_VAR.cSTR_Config_Settings(); defaults.Set_Default(); clsSYS_VAR.SYS_Config_Settings = defaults;
        var variants = new[] { "goc", "B300", "H+50", "H+100", "lech Dx" };
        foreach (var variant in variants) {
            Project project = null; var errors = new List<string>();
            if (!kcs_rcb_app.clsRCB_Project.Try_Load(file, ref project, ref errors)) { Console.WriteLine("LOAD FAIL " + string.Join(" | ", errors)); return 1; }
            clsSYS_VAR.SYS_Config_Settings = project.RenderSettings ?? defaults;
            var model = project.Floors[0].Beams[1].Model;
            var span = model.List_Beam[1];
            if (variant == "B300") { span.Section.B = 300; span.Section.Dx = 150; }
            if (variant == "H+50") span.Section.H += 50;
            if (variant == "H+100") span.Section.H += 100;
            if (variant == "lech Dx") span.Section.Dx += 50;
            var msgs = new List<string>(); kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData drawing = null;
            bool ok = clsRCB_DesignerRender.Try_RCB_Render(model, ref drawing, ref msgs);
            Console.WriteLine("== " + variant + " (nhịp 2 B=" + span.Section.B + " H=" + span.Section.H + " Dx=" + span.Section.Dx + "): render=" + ok + " " + string.Join(" | ", msgs));
            var module = typeof(clsRCB_DesignerRender).Assembly.GetType("kcs_rcb_core.molRender");
            var rendered = (System.Collections.IList)module.GetField("List_Beam_Rebar_Rendered", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            foreach (clsSYS_VAR.cSTR_Beam_Bar_Rendered_Info bar in rendered) {
                var source = model.Design.FirstOrDefault(d => d.id == bar.bar_id);
                if (source == null) continue;
                var pieces = string.Join(" ", bar.Segment_List.Select(seg => {
                    var xs = seg.Point_List.Select(p => p.X).ToList();
                    string tag = seg.JoinId != 0 ? "[JOIN" + (seg.AutoJoin != null ? " AUTO" : "") + "]" : "";
                    return xs.Count == 0 ? "?" : xs.Min().ToString("0") + ".." + xs.Max().ToString("0") + tag;
                }));
                Console.WriteLine("  bar " + bar.bar_id + " " + source.Layer_ID + " " + source.Loc_ID + " " + bar.Info.N + "d" + bar.Info.Fi + " : " + bar.Segment_List.Count + " manh: " + pieces);
            }
        }
        return 0;
    }
}

