using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.ApplicationServices;
using kcs_sanhop_core;
using kcs_drawingvisual;
using Newtonsoft.Json;

// Probe AutoCAD 2023: chèn thép sàn Sàn Hộp bằng adapter AutoCAD rồi đọc lại đúng dữ liệu RCS sẽ đọc khi Thống kê.
public class RcsProbe {
    const string Root = @"D:\dinhdat_2027\Test\SanHop\20261203-rcs-autocad";
    const string Bin = @"D:\dinhdat_2027\Test\SanHop\20261203-rcs-autocad\bin";
    static StringBuilder log = new StringBuilder();
    static void Step(string s) { log.AppendLine(s); File.WriteAllText(Path.Combine(Root, "probe-progress.txt"), log.ToString()); }

    [CommandMethod("SANHOPRCSPROBE")]
    public static void Run() {
        var issues = new List<string>();
        try {
            Step("start");
            kcs_common.clsKCS_Config.File_Load_KCS_Config();
            var building = JsonConvert.DeserializeObject<cSTR_SanHopBuilding>(File.ReadAllText(Path.Combine(Root, "input.sanhop")));
            var floor = building.Floors.First(x => x.Plan != null && x.Plan.BottomRebars.Count > 0);
            floor.Plan.TitleBlock = building.TitleBlock;
            Step("floor " + floor.Name);
            var errors = new List<string>();
            var output = new clsSYS_TYPE.KCS_DrawingObjectData();
            var build = typeof(molFunc_PlanExport).GetMethod("Build_Plan_Output_Ex_At_Scale", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            int expected = 0;
            foreach (var kind in new[] { ENUM_PlanSheet.BottomRebar, ENUM_PlanSheet.TopRebar, ENUM_PlanSheet.CapRebar }) {
                var sheet = (clsSYS_TYPE.KCS_DrawingObjectData)build.Invoke(null, new object[] { floor.Plan, kind, errors, floor, true, false, null });
                if (sheet == null) { Step("sheet " + kind + " lỗi: " + string.Join("|", errors)); continue; }
                foreach (var p in sheet.OfType<cSTR_DrawingRcsRebar>()) { output.Add(p); expected++; }
                Step("sheet " + kind + " ok");
            }
            var oda = Assembly.LoadFrom(Path.Combine(Bin, "kcs_sanhop_oda.dll"));
            var insert = oda.GetType("kcs_sanhop_app.molAutoCadDrawing", true).GetMethod("Insert_At_Point", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            var doc = Application.DocumentManager.MdiActiveDocument;
            var before = new HashSet<ObjectId>();
            using (var t = doc.Database.TransactionManager.StartTransaction()) {
                foreach (ObjectId id in (BlockTableRecord)t.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForRead)) before.Add(id);
            }
            Step("payload " + expected + " thanh; chèn...");
            if (!(bool)insert.Invoke(null, new object[] { doc, output, new kcs_common.clsSYS_TYPE.cSTR_Point(0, 0), null })) throw new System.Exception("insert cancelled");
            Step("inserted");
            var rcs = Assembly.LoadFrom(@"D:\kcs-devteam-2027\detailing-softs\rcs-2023\kcs_common_RCS_SD\bin\Debug\kcs_common_RCS_SD.dll").GetType("kcs_common_RCS_SD.cls_Common_Func");
            var dump = new StringBuilder();
            int bars = 0;
            using (var t = doc.Database.TransactionManager.StartTransaction()) {
                foreach (ObjectId id in (BlockTableRecord)t.GetObject(doc.Database.CurrentSpaceId, OpenMode.ForRead)) {
                    if (before.Contains(id)) continue;
                    var e = (Entity)t.GetObject(id, OpenMode.ForRead);
                    using (var rb = e.GetXDataForApplication("RCS_REBAR")) {
                        if (rb == null) continue;
                        bars++;
                        var a = rb.AsArray();
                        dump.AppendLine("== " + e.GetType().Name + " " + e.Handle + " layer=" + e.Layer);
                        var pl = e as Polyline;
                        if (pl == null) issues.Add(e.Handle + ": không phải Polyline (" + e.GetType().Name + ")");
                        else {
                            dump.AppendLine("   vertices=" + pl.NumberOfVertices + " closed=" + pl.Closed + " elev=" + pl.Elevation + " normal=" + pl.Normal + " width=" + pl.ConstantWidth + " bulge=" + Enumerable.Range(0, pl.NumberOfVertices).Any(i => Math.Abs(pl.GetBulgeAt(i)) > 1e-9));
                            if (pl.Normal.Z < 0.999) issues.Add(e.Handle + ": normal không phải Z");
                        }
                        for (int i = 0; i < a.Length; i++) dump.AppendLine("   [" + i + "] " + a[i].TypeCode + " = " + a[i].Value);
                        if (a.Length != 10) issues.Add(e.Handle + ": XData có " + a.Length + " phần tử (cần 10)");
                        string data = (string)a[2].Value;
                        foreach (var m in new[] { "GetElementNameFromData", "GetReBarLabelFromData", "GetReBarQuantitiesFromData", "GetReBarDiaFromData", "GetReBarSpacingFromData", "GetReBarSLCKFromData" }) {
                            var mi = rcs.GetMethod(m);
                            if (mi == null) { dump.AppendLine("   (không có " + m + ")"); continue; }
                            try { dump.AppendLine("   " + m + " = " + mi.Invoke(null, new object[] { data })); }
                            catch (System.Exception ex) { issues.Add(e.Handle + ": " + m + " lỗi " + (ex.InnerException ?? ex).Message); }
                        }
                        // Liên kết tag/khoảng rải: handle rỗng hoặc trỏ sai là nghi vấn khi RCS mở đối tượng.
                        foreach (var pair in new[] { new { Index = 1, App = "RCS_TAG" }, new { Index = 6, App = "RCS_DIM" } }) {
                            string h = Convert.ToString(a[pair.Index].Value);
                            if (string.IsNullOrWhiteSpace(h)) { dump.AppendLine("   link " + pair.App + " rỗng"); continue; }
                            ObjectId target;
                            try { target = doc.Database.GetObjectId(false, new Handle(Convert.ToInt64(h, 16)), 0); }
                            catch (System.Exception ex) { issues.Add(e.Handle + ": handle " + pair.App + " '" + h + "' không mở được: " + ex.Message); continue; }
                            var linked = (Entity)t.GetObject(target, OpenMode.ForRead);
                            dump.AppendLine("   link " + pair.App + " -> " + linked.GetType().Name + " " + linked.Handle);
                            using (var x = linked.GetXDataForApplication(pair.App)) {
                                if (x == null || Convert.ToString(x.AsArray()[1].Value) != e.Handle.ToString()) issues.Add(e.Handle + ": liên kết ngược " + pair.App + " sai");
                            }
                            var br = linked as BlockReference;
                            if (br != null) {
                                var tags = new List<string>();
                                foreach (ObjectId attId in br.AttributeCollection) tags.Add(((AttributeReference)t.GetObject(attId, OpenMode.ForRead)).Tag + "=" + ((AttributeReference)t.GetObject(attId, OpenMode.ForRead)).TextString);
                                dump.AppendLine("   tag block=" + br.Name + " attrs=" + string.Join("; ", tags));
                                if (!tags.Any(s => s.StartsWith("SH=")) || !tags.Any(s => s.StartsWith("INFO="))) issues.Add(e.Handle + ": tag thiếu thuộc tính SH/INFO");
                            }
                        }
                    }
                }
            }
            File.WriteAllText(Path.Combine(Root, "xdata-dump.txt"), dump.ToString());
            doc.Database.SaveAs(Path.Combine(Root, "sanhop-rcs.dwg"), DwgVersion.Current);
            File.WriteAllText(Path.Combine(Root, "probe-result.txt"),
                "bars=" + bars + "/" + expected + Environment.NewLine + (issues.Count == 0 ? "KHÔNG PHÁT HIỆN LỖI DỮ LIỆU" : string.Join(Environment.NewLine, issues)));
        } catch (System.Exception ex) {
            File.WriteAllText(Path.Combine(Root, "probe-result.txt"), "EXCEPTION " + ex);
        }
    }
}
