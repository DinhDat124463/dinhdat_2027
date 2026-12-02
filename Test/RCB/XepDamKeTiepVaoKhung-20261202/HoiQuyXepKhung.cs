using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using kcs_rcb_core;
using clsSYS_VAR = kcs_rcb_core.clsSYS_VAR;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;
using SplitSettings = kcs_rcb_core.clsRCB_SplitData.SplitSettings;
using SplitResult = kcs_rcb_core.clsRCB_SplitData.SplitResult;

// Hồi quy xếp khung chung: mỗi tệp × tầng × cách chia × cách xếp × không gian (SplitDrawing / khung tên).
// In số khung, thành viên khung; kiểm tra độc lập: hình nằm trong khung (trừ lề) và không chồng nhau trong cùng khung.
// args: bin, log, files...
static class HoiQuyXepKhung {
    [STAThread] static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            foreach (var ext in new[] { ".dll", ".exe" }) {
                var p = Path.Combine(args[0], new AssemblyName(e.Name).Name + ext);
                if (File.Exists(p)) return Assembly.LoadFrom(p);
            }
            return null;
        };
        try { return Run(args[1], args.Skip(2).ToArray()); } catch (Exception ex) { Console.WriteLine("EXCEPTION " + ex); return 2; }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(string log, string[] files) {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var defaults = new clsSYS_VAR.cSTR_Config_Settings(); defaults.Set_Default(); clsSYS_VAR.SYS_Config_Settings = defaults;
        var adapter = typeof(clsRCB_SplitDrawing).GetMethod("Try_Create_Settings_From_Drawing_Space", BindingFlags.NonPublic | BindingFlags.Static);
        var spaceScale = typeof(SplitSettings).GetMethod("Get_Drawing_Space_Scale", BindingFlags.NonPublic | BindingFlags.Instance);
        var output = new StringBuilder();
        int failures = 0;
        foreach (var file in files) {
            Project project = null; var errors = new List<string>();
            if (!kcs_rcb_app.clsRCB_Project.Try_Load(file, ref project, ref errors)) { output.AppendLine("LOAD FAIL " + file + " " + string.Join(" | ", errors)); failures++; continue; }
            var rs = project.RenderSettings ?? defaults;
            clsSYS_VAR.SYS_Config_Settings = rs;
            kcs_common.clsKCS_Config.KCS_Config_Set_from_String(project.CommonDrawingConfig);
            var spaces = new List<Tuple<string, SplitSettings>>();
            spaces.Add(Tuple.Create("SplitDrawing", rs.SplitDrawing));
            if (project.TitleBlock != null) {
                var effective = clsRCB_TitleBlockLayout.Get_Drawing_Space(project.TitleBlock, rs.SplitDrawing, rs.DrawScale);
                effective.Scale = (int)spaceScale.Invoke(effective, new object[] { rs.DrawScale });
                spaces.Add(Tuple.Create("KhungTen", effective));
            }
            for (int floorIndex = 0; floorIndex < project.Floors.Count; floorIndex++) {
                var floor = project.Floors[floorIndex];
                if (floor.Beams.Count == 0 || floor.Beams.All(b => b.RBSInput != null)) continue;
                foreach (var space in spaces) foreach (var method in new[] { clsRCB_SplitData.SplitMethod.At_Axis, clsRCB_SplitData.SplitMethod.Free })
                foreach (var arrangement in new[] { clsRCB_SplitData.SplitArrangement.Elevation_Then_Sections, clsRCB_SplitData.SplitArrangement.Sections_With_Elevation }) {
                    var call = new object[] { space.Item2, rs.DrawScale, null, errors };
                    errors.Clear();
                    if (!(bool)adapter.Invoke(null, call)) {
                        // Tệp cũ lưu không gian không hợp lệ: dùng không gian mặc định của ứng dụng (A3 1:25).
                        // Tệp cũ lưu B/H theo mm giấy: quy về mm mô hình bằng mẫu số khung.
                        var legacy = new SplitSettings();
                        legacy.B = space.Item2.B * space.Item2.Scale;
                        legacy.H = space.Item2.H * space.Item2.Scale;
                        legacy.Scale = space.Item2.Scale;
                        legacy.Margin = space.Item2.Margin;
                        call = new object[] { legacy, rs.DrawScale, null, errors };
                        errors.Clear();
                        if (!(bool)adapter.Invoke(null, call)) { output.AppendLine("SETTINGS FAIL " + string.Join(" | ", errors)); failures++; continue; }
                    }
                    var split = (SplitSettings)call[2];
                    split.Method = method;
                    split.Arrangement = arrangement;
                    var caseName = Path.GetFileName(file) + " | " + floor.Name + " | " + space.Item1 + " | " + method + " | " + arrangement;
                    SplitResult result = null; errors.Clear();
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    bool ok = clsRCB_SplitDrawing.Try_Split(floor, split, rs, project.SectionNoteSettings, ref result, errors);
                    if (!ok) { output.AppendLine(caseName + " => SPLIT FAIL " + string.Join(" | ", errors)); continue; }
                    var problems = Check(result);
                    var members = string.Join(" ", result.SharedFrames.Select(f => "[" + string.Join(",", f.Members.Select(m => m.Item1 + ":" + m.Item2)) + "]"));
                    output.AppendLine(caseName + " => khung=" + result.SharedFrames.Count + " " + members + (problems.Count > 0 ? " LOI: " + string.Join(" ; ", problems) : ""));
                    Console.WriteLine(caseName + " => khung=" + result.SharedFrames.Count + " (" + clock.ElapsedMilliseconds + " ms)" + (problems.Count > 0 ? " LOI " + problems.Count : ""));
                    if (problems.Count > 0) failures++;
                    var detail = Environment.GetEnvironmentVariable("CHI_TIET");
                    if (!string.IsNullOrEmpty(detail) && caseName.Contains(detail)) {
                        for (int f = 0; f < result.SharedFrames.Count; f++) {
                            var fb = result.SharedFrames[f].Bounds;
                            Func<Rect, bool> inFrame = b => fb.Contains(new Point(b.X + b.Width / 2, b.Y + b.Height / 2));
                            Console.WriteLine("  Khung " + (f + 1) + ": " + string.Join(" ; ", result.Parts.Where(p => inFrame(p.Bounds)).Select(p => "MD " + p.BeamName + " r" + p.RegionIndex + " y=" + (p.Bounds.Top - fb.Top).ToString("0") + ".." + (p.Bounds.Bottom - fb.Top).ToString("0")))
                                + " | " + string.Join(" ; ", result.Sections.Where(s => inFrame(s.Bounds)).Select(s => "MC " + s.BeamName + " " + s.SectionId)));
                        }
                    }
                }
            }
        }
        File.WriteAllText(log, output.ToString(), new UTF8Encoding(false));
        Console.WriteLine("failures=" + failures);
        return failures == 0 ? 0 : 1;
    }

    // Kiểm tra độc lập với thuật toán xếp: dùng bound đã đặt của mặt đứng/mặt cắt và đường bao khung.
    static List<string> Check(SplitResult result) {
        const double tol = 1.0;
        var problems = new List<string>();
        var items = new List<Tuple<string, Rect>>();
        foreach (var p in result.Parts) items.Add(Tuple.Create("MD " + p.BeamName + " r" + p.RegionIndex, p.Bounds));
        foreach (var s in result.Sections) items.Add(Tuple.Create("MC " + s.BeamName + " " + s.SectionId + " r" + s.RegionIndex, s.Bounds));
        for (int f = 0; f < result.SharedFrames.Count; f++) {
            var frame = result.SharedFrames[f].Bounds;
            var inside = items.Where(i => frame.Contains(new Point(i.Item2.X + i.Item2.Width / 2, i.Item2.Y + i.Item2.Height / 2))).ToList();
            foreach (var i in inside) {
                var b = i.Item2;
                if (b.Left < frame.Left - tol || b.Right > frame.Right + tol || b.Top < frame.Top - tol || b.Bottom > frame.Bottom + tol)
                    problems.Add("khung " + (f + 1) + ": " + i.Item1 + " vượt khung");
            }
            for (int a = 0; a < inside.Count; a++) for (int c = a + 1; c < inside.Count; c++) {
                var x = inside[a].Item2; x.Inflate(-tol, -tol);
                var y = inside[c].Item2; y.Inflate(-tol, -tol);
                if (x.IntersectsWith(y)) problems.Add("khung " + (f + 1) + ": " + inside[a].Item1 + " chồng " + inside[c].Item1);
            }
        }
        foreach (var i in items) if (!result.SharedFrames.Any(fr => fr.Bounds.Contains(new Point(i.Item2.X + i.Item2.Width / 2, i.Item2.Y + i.Item2.Height / 2)))) problems.Add(i.Item1 + " không thuộc khung nào");
        return problems;
    }
}
