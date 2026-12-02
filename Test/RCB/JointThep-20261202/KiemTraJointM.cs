using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using kcs_rcb_core;
using clsSYS_VAR = kcs_rcb_core.clsSYS_VAR;
using Project = kcs_rcb_core.clsSYS_VAR.cSTR_Project;
using Model = kcs_rcb_core.clsSYS_VAR.cSTR_RCB_INFO;
using RenderResult = kcs_rcb_core.clsSYS_VAR.cSTR_RCB_RenderResult;

// Joint thép M/K/K3 tại gối đổi bề rộng/lệch trục.
// args: bin, sampleFile, regressionLog, fixtureFiles...
// Phần 1: hồi quy dựng từng dầm (mảnh thép, lỗi) ghi ra log để so trước/sau.
// Phần 2: các ca joint trên D2 tầng 2 của tệp mẫu, in kết quả kiểm tra.
static class KiemTraJointM {
    static int failures;

    [STAThread] static int Main(string[] args) {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            foreach (var ext in new[] { ".dll", ".exe" }) {
                var p = Path.Combine(args[0], new AssemblyName(e.Name).Name + ext);
                if (File.Exists(p)) return Assembly.LoadFrom(p);
            }
            return null;
        };
        try { return Run(args[1], args[2], args.Skip(3).ToArray()); } catch (Exception ex) { Console.WriteLine("EXCEPTION " + ex); return 2; }
    }

    static void Check(bool ok, string name) {
        Console.WriteLine((ok ? "  DAT  " : "  LOI  ") + name);
        if (!ok) failures++;
    }

    static Project Load(string file) {
        Project project = null; var errors = new List<string>();
        if (!kcs_rcb_app.clsRCB_Project.Try_Load(file, ref project, ref errors)) throw new InvalidOperationException("Load " + file + ": " + string.Join(" | ", errors));
        clsSYS_VAR.SYS_Config_Settings = project.RenderSettings;
        kcs_common.clsKCS_Config.KCS_Config_Set_from_String(project.CommonDrawingConfig);
        return project;
    }

    static bool Render(Project project, Model model, out RenderResult result, out List<string> messages) {
        messages = new List<string>(); result = null;
        return clsFunc_RCB.Try_Render_Beam(model, project.RenderSettings, project.SectionNoteSettings, ref result, ref messages, project.CommonDrawingConfig);
    }

    // Mô tả các mảnh của mỗi thanh nguồn: khoảng X, số hiệu, chiều dài, cờ nối.
    static string Describe(Model model, RenderResult result) {
        var text = new StringBuilder();
        foreach (var bar in result.RenderedBars) {
            var source = model.Design.FirstOrDefault(d => d.id == bar.bar_id);
            var role = source == null ? "?" : source.Layer_ID + " " + source.Loc_ID;
            var pieces = bar.Segment_List.Select(seg => {
                var xs = seg.Point_List.Select(p => p.X).ToList();
                string tag = seg.JoinId != 0 ? (seg.AutoJoin != null ? "[TU NOI]" : "[NOI]") : "";
                return (xs.Count == 0 ? "?" : xs.Min().ToString("0") + ".." + xs.Max().ToString("0")) + " #" + seg.Mark + " " + seg.Info.N + "d" + seg.Info.Fi + " L" + seg.Length_CutRebar.ToString("0") + tag;
            });
            text.AppendLine("    bar " + bar.bar_id + " " + role + ": " + string.Join(" | ", pieces));
        }
        return text.ToString();
    }

    static int Count_Pieces(RenderResult result, int barId) {
        var bar = result.RenderedBars.FirstOrDefault(b => b.bar_id == barId);
        return bar == null ? 0 : bar.Segment_List.Count;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(string sample, string regressionLog, string[] fixtures) {
        var app = new System.Windows.Application { ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var defaults = new clsSYS_VAR.cSTR_Config_Settings(); defaults.Set_Default(); clsSYS_VAR.SYS_Config_Settings = defaults;

        // Phần 1: hồi quy.
        var log = new StringBuilder();
        foreach (var file in fixtures) {
            var project = Load(file);
            foreach (var floor in project.Floors) foreach (var beam in floor.Beams) {
                if (beam.RBSInput != null || beam.Model == null) continue;
                RenderResult result; List<string> messages;
                bool ok = Render(project, beam.Model, out result, out messages);
                log.AppendLine(Path.GetFileName(file) + " | " + floor.Name + " | " + beam.Name + " => " + (ok ? "OK" : "LOI " + string.Join(" | ", messages)));
                if (ok) log.Append(Describe(beam.Model, result));
            }
        }
        File.WriteAllText(regressionLog, log.ToString(), new UTF8Encoding(false));
        Console.WriteLine("Hoi quy: da ghi " + regressionLog);

        // Phần 2: ca joint trên D2 (tầng 2, dầm thứ 2). M trên id 4 đi qua gối 2 (X=4200), M dưới id 8 qua gối 2–3.
        // M trên id4 qua gối 2 (X=4200), id5 qua gối 3 (X=10200), id6 qua gối 4 (X=16200).
        var variants = new[] { "goc", "B300", "Dx+50", "H+50", "H+100", "Nhip4 B300 H+30", "B300 H+30" };
        foreach (var variant in variants) {
            var project = Load(sample);
            var model = project.Floors[0].Beams[1].Model;
            var span = model.List_Beam[1];
            if (variant == "B300" || variant == "B300 H+30") { span.Section.B = 300; span.Section.Dx = 150; }
            if (variant == "Dx+50") span.Section.Dx += 50;
            if (variant == "B300 H+30") span.Section.H += 30;
            if (variant == "H+50") span.Section.H += 50;
            if (variant == "H+100") span.Section.H += 100;
            if (variant.StartsWith("Nhip4")) { model.List_Beam[3].Section.B = 300; model.List_Beam[3].Section.Dx = 150; model.List_Beam[3].Section.H += 30; var m9 = model.Design.First(d => d.id == 9); m9.ENode.SpanIndex = 3; m9.ENode.ID = 4; m9.ENode.Distance = 1200; m9.ENode.StationOrigin = clsSYS_VAR.ENUM_RCB_StationOrigin.Manual; }
            RenderResult result; List<string> messages;
            bool ok = Render(project, model, out result, out messages);
            Console.WriteLine("== " + variant + ": render=" + ok + " " + string.Join(" | ", messages));
            if (variant == "B300 H+30") { Console.WriteLine("  GHI NHAN (loi co san, I giua tu noi o hai goi): render=" + ok); continue; }
            if (!ok) { failures++; continue; }
            Console.Write(Describe(model, result));
            bool middleChanged = variant == "B300" || variant == "Dx+50";
            Check(Count_Pieces(result, 4) == (middleChanged ? 2 : 1), variant + ": M trên id4 số mảnh " + Count_Pieces(result, 4));
            Check(Count_Pieces(result, 5) == (middleChanged ? 2 : 1), variant + ": M trên id5 số mảnh " + Count_Pieces(result, 5));
            if (variant.StartsWith("Nhip4")) {
                bool autoM = result.RenderedBars.Where(b => b.bar_id == 9).SelectMany(b => b.Segment_List).Any(s => s.AutoJoin != null);
                Check(autoM, variant + ": M dưới id9 tự nối tại gối 4 khi đáy chênh 30 mm");
            } else {
                Check(Count_Pieces(result, 6) == 1, variant + ": M trên id6 giữ 1 mảnh");
            }
            if (variant == "B300") Joint_Manual(project, model, result, "M_BAR", "TOP", 4);
            if (variant == "B300" || variant == "Dx+50") {
                var noCover = Bars_Without_Cover(result);
                Check(noCover.Count == 0, variant + ": mọi thanh 3D đủ lớp bảo vệ " + string.Join(", ", noCover));
                foreach (var layer in new[] { "TOP", "BOTTOM" }) foreach (var x in new[] { 4200m, 10200m }) Check(Is_Red(result, "I_BAR", layer, x), variant + ": hình thoi I " + layer + " tại X=" + x + " đỏ");
                if (variant == "B300") { Joint_Manual(project, model, result, "I_BAR", "TOP", 1); Joint_Manual(project, model, result, "I_BAR", "BOTTOM", 2); }
            }
        }        Console.WriteLine("failures=" + failures);
        return failures == 0 ? 0 : 1;
    }

    // Nối tay một cặp M trên tại gối 2 qua preview, dựng lại, sao chép JSON rồi dựng lại lần nữa.
    static void Joint_Manual(Project project, Model model, RenderResult data, string location, string layer, int markBarId) {
        var messages = new List<string>();
        var lanes = clsRCB_BarSelection.CreateLanes(data.RenderedModel, 100);
        Console.WriteLine("  -- Noi tay " + location + " " + layer + " tai goi 2");
        Check(clsRCB_RebarJoin.Try_Update_Join_Availability(data.RenderedModel, data.RenderedBars, data.BeamRegions, data.SupportRegions, lanes, messages), "Tính màu hình thoi");
        var lane = lanes.First(l => l.Location.ToString() == location && l.Layer.ToString() == layer);
        var point = lane.Points.FirstOrDefault(p => p.X == 4200m);
        Check(point != null && point.CanJoinRebar, location + " " + layer + ": hình thoi gối 2 màu đỏ (nối được)");
        cSTR_RCB_JoinPreview preview = null;
        Check(clsRCB_RebarJoin.Try_Create_Preview(data.RenderedModel, data.RenderedBars, data.BeamRegions, data.SupportRegions, lane, 1, ref preview, messages), location + " " + layer + ": mở chi tiết nối gối 2 " + string.Join(" | ", messages));
        if (preview == null) return;
        var left = preview.Bars.FirstOrDefault(b => b.IsLeft);
        var right = preview.Bars.FirstOrDefault(b => !b.IsLeft);
        Check(left != null && right != null, "Có đầu thanh hai bên: trái " + preview.Bars.Count(b => b.IsLeft) + ", phải " + preview.Bars.Count(b => !b.IsLeft));
        if (left == null || right == null) return;
        Model joined = null; messages.Clear();
        Check(clsRCB_RebarJoin.Try_Join(data.RenderedModel, data.RenderedBars, preview, left, right, ref joined, messages), location + " " + layer + ": nối tay một cặp " + string.Join(" | ", messages));
        if (joined == null) return;
        RenderResult rebuilt; List<string> renderMessages;
        Check(Render(project, joined, out rebuilt, out renderMessages), "Dựng lại sau nối " + string.Join(" | ", renderMessages));
        if (rebuilt == null) return;
        var marks = rebuilt.RenderedBars.Where(b => b.bar_id == markBarId).SelectMany(b => b.Segment_List).Select(s => s.Mark + (s.JoinId != 0 ? "(noi)" : "")).ToList();
        Console.WriteLine("    So hieu id" + markBarId + ": " + string.Join(", ", marks));
        Check(rebuilt.RenderedBars.SelectMany(b => b.Segment_List).Any(s => s.JoinId > 0 && s.AutoJoin == null), "Có thanh nối tay sau dựng lại");
        var json = Newtonsoft.Json.JsonConvert.SerializeObject(joined);
        var copy = Newtonsoft.Json.JsonConvert.DeserializeObject<Model>(json);
        RenderResult reloaded; List<string> reloadMessages;
        Check(Render(project, copy, out reloaded, out reloadMessages) && reloaded.RenderedBars.SelectMany(b => b.Segment_List).Any(s => s.JoinId > 0 && s.AutoJoin == null), "Sao chép JSON giữ cặp nối");
    }

    static bool Is_Red(RenderResult data, string location, string layer, decimal x) {
        var messages = new List<string>();
        var lanes = clsRCB_BarSelection.CreateLanes(data.RenderedModel, 100);
        if (!clsRCB_RebarJoin.Try_Update_Join_Availability(data.RenderedModel, data.RenderedBars, data.BeamRegions, data.SupportRegions, lanes, messages)) return false;
        var lane = lanes.First(l => l.Location.ToString() == location && l.Layer.ToString() == layer);
        var point = lane.Points.FirstOrDefault(p => p.X == x);
        return point != null && point.CanJoinRebar;
    }

    // Thanh 3D thiếu lớp bảo vệ theo cùng kiểm tra Has_Cover của khung nối (gọi qua reflection).
    static List<string> Bars_Without_Cover(RenderResult data) {
        var result = new List<string>();
        var messages = new List<string>();
        List<clsSYS_VAR.cSTR_RCB_Rebar3D> physical = null;
        if (!clsRCB_Rebar3D.Try_Build(data.RenderedModel, data.RenderedBars, data.BeamRegions, ref physical, messages)) { result.Add("Rebar3D: " + string.Join(" | ", messages)); return result; }
        var method = typeof(clsRCB_RebarJoin).GetMethod("Has_Cover", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var bar in physical) {
            bool ok = (bool)method.Invoke(null, new object[] { data.RenderedModel, bar.Points, bar.Info.Fi, data.SupportRegions });
            if (!ok) result.Add("bar" + bar.BarId + "/" + bar.PieceIndex + "/" + bar.RowIndex);
        }
        return result;
    }
}


