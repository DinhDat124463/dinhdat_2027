using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using kcs_rcb_core;
using clsSYS_VAR = kcs_rcb_core.clsSYS_VAR;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;

// Chẩn đoán: chia tầng đầu tiên của file, in khung chứa từng đoạn/mặt cắt.
static class KiemTraXepKhung {
    [STAThread] static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            foreach (var ext in new[] { ".dll", ".exe" }) {
                var p = Path.Combine(args[1], new AssemblyName(e.Name).Name + ext);
                if (File.Exists(p)) return Assembly.LoadFrom(p);
            }
            return null;
        };
        try { return Run(args[0], args.Length > 2 ? int.Parse(args[2]) : 0); } catch (Exception ex) { Console.WriteLine("EXCEPTION " + ex); return 2; }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(string input, int floorIndex) {
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings = new clsSYS_VAR.cSTR_Config_Settings(); settings.Set_Default(); clsSYS_VAR.SYS_Config_Settings = settings;
        Project project = null; var errors = new List<string>();
        if (!kcs_rcb_app.clsRCB_Project.Try_Load(input, ref project, ref errors)) { Console.WriteLine("LOAD FAIL " + string.Join(" | ", errors)); return 1; }
        var rs = project.RenderSettings ?? settings;
        clsSYS_VAR.SYS_Config_Settings = rs;
        var floor = project.Floors[floorIndex];
        clsRCB_SplitData.SplitSettings split = null;
        var mi = typeof(clsRCB_SplitDrawing).GetMethod("Try_Create_Settings_From_Drawing_Space", BindingFlags.NonPublic | BindingFlags.Static); var argsCall = new object[] { rs.SplitDrawing, rs.DrawScale, null, errors }; bool okSet = (bool)mi.Invoke(null, argsCall); split = (clsRCB_SplitData.SplitSettings)argsCall[2]; if (!okSet) { Console.WriteLine("SETTINGS FAIL " + string.Join(" | ", errors)); return 1; }
        Console.WriteLine("Settings B=" + split.B + " H=" + split.H + " Scale=" + split.Scale + " Margin=" + split.Margin + " Arr=" + split.Arrangement + " MaxRows=" + split.MaxRows);
        clsRCB_SplitData.SplitResult result = (clsRCB_SplitData.SplitResult)floor.GetType().GetProperty("SplitDrawing", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(floor); Console.WriteLine("Stored=" + (result != null)); if (result != null && result.BeamLayouts.Count > 0) { var st = result.BeamLayouts[0].Settings; Console.WriteLine("Stored settings B=" + st.B + " H=" + st.H + " Scale=" + st.Scale + " SpaceScale=" + st.SpaceScale + " Margin=" + st.Margin + " Arr=" + st.Arrangement + " MaxRows=" + st.MaxRows); }
        if (result == null && !clsRCB_SplitDrawing.Try_Split(floor, split, rs, project.SectionNoteSettings, ref result, errors)) { Console.WriteLine("SPLIT FAIL " + string.Join(" | ", errors)); return 1; }
        int i = 0;
        foreach (var f in result.SharedFrames) {
            Console.WriteLine("Khung " + (++i) + " factor=" + f.Factor + " bounds=" + f.Bounds + " members=" + string.Join(",", f.Members.Select(m => m.Item1 + ":" + m.Item2)));
        }
        foreach (var p in result.Parts) Console.WriteLine("  Part " + p.BeamName + " r" + p.RegionIndex + " bounds=" + p.Bounds + " off=" + p.Offset.X + "," + p.Offset.Y);
        foreach (var s in result.Sections) Console.WriteLine("  Sec " + s.BeamName + " id" + s.SectionId + " r" + s.RegionIndex + " bounds=" + s.Bounds);
        return 0;
    }
}



