using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Autodesk.AutoCAD.Runtime;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.ApplicationServices;

// Ghép lại liên kết RCS thanh <-> tag/DIM sau khi bản vẽ bị chép (handle dạng chữ trong XData không được đổi theo).
// Quy tắc (đã đối chiếu số hiệu): lúc xuất, tag/DIM được tạo trước thanh, nên handle cũ của thanh X là handle nhỏ nhất lớn hơn handle cũ của tag Y.
// Chỉ lưu khi mọi thanh ghép được duy nhất và số hiệu tag khớp số hiệu thanh; ngược lại không sửa gì.
public class RcsRelink {
    const string Root = @"D:\dinhdat_2027\Test\SanHop\20261203-rcs-userfile\relink";

    class Item { public ObjectId Id; public string Handle; public long Old; }

    static string Str(ResultBuffer rb, int index) { var a = rb.AsArray(); return index < a.Length ? Convert.ToString(a[index].Value) : ""; }

    [CommandMethod("SANHOPRCSRELINK")]
    public static void Run() {
        var log = new StringBuilder();
        var doc = Application.DocumentManager.MdiActiveDocument;
        try {
            var db = doc.Database;
            using (doc.LockDocument())
            using (var t = db.TransactionManager.StartTransaction()) {
                var bars = new List<Item>(); var tags = new List<Item>(); var dims = new List<Item>();
                var barOldTag = new Dictionary<string, long>(); var barOldDim = new Dictionary<string, long>(); var barLabel = new Dictionary<string, string>();
                foreach (ObjectId id in (BlockTableRecord)t.GetObject(db.CurrentSpaceId, OpenMode.ForRead)) {
                    var e = (Entity)t.GetObject(id, OpenMode.ForRead);
                    using (var rb = e.GetXDataForApplication("RCS_REBAR")) if (rb != null) {
                        var h = e.Handle.ToString(); bars.Add(new Item { Id = id, Handle = h });
                        var tag = Str(rb, 1); if (tag != "") barOldTag[h] = Convert.ToInt64(tag, 16);
                        var dim = Str(rb, 6); if (dim != "") barOldDim[h] = Convert.ToInt64(dim, 16);
                        var data = Str(rb, 2).Split('$'); barLabel[h] = data.Length > 2 ? data[2] : "";
                    }
                    using (var rb = e.GetXDataForApplication("RCS_TAG")) if (rb != null) tags.Add(new Item { Id = id, Handle = e.Handle.ToString(), Old = Convert.ToInt64(Str(rb, 1), 16) });
                    using (var rb = e.GetXDataForApplication("RCS_DIM")) if (rb != null) dims.Add(new Item { Id = id, Handle = e.Handle.ToString(), Old = Convert.ToInt64(Str(rb, 1), 16) });
                }
                log.AppendLine("Thanh=" + bars.Count + " tag=" + tags.Count + " dim=" + dims.Count);
                // Handle cũ của các thanh = handle cũ ghi trong tag/DIM; sắp xếp để tìm khoảng (X, X kế tiếp).
                var oldBars = tags.Select(x => x.Old).Concat(dims.Select(x => x.Old)).Distinct().OrderBy(x => x).ToList();
                Func<long, long> owner = y => { foreach (var x in oldBars) { if (x > y) return x; } return -1; };
                var tagByOld = tags.GroupBy(x => x.Old).ToDictionary(g => g.Key, g => g.ToList());
                var dimByOld = dims.GroupBy(x => x.Old).ToDictionary(g => g.Key, g => g.ToList());
                // Ghép tag: cùng số hiệu SH, handle cũ của tag lệch handle cũ ghi trên thanh không quá 40, rồi gán tham lam theo khoảng cách hình học tăng dần.
                var tagSh = new Dictionary<string, string>(); var tagPoint = new Dictionary<string, Autodesk.AutoCAD.Geometry.Point3d>();
                foreach (var tg in tags) {
                    var br = (BlockReference)t.GetObject(tg.Id, OpenMode.ForRead); tagPoint[tg.Handle] = br.Position;
                    foreach (ObjectId a in br.AttributeCollection) { var ar = (AttributeReference)t.GetObject(a, OpenMode.ForRead); if (ar.Tag == "SH") tagSh[tg.Handle] = ar.TextString; }
                }
                var tagChoice = new Dictionary<string, Item>(); var takenTag = new HashSet<string>(); var distances = new List<double>();
                // Vòng 0: tag đã trỏ đúng handle hiện tại của thanh (RCS tạo lại tag) thì ghép thẳng; chỉ phía thanh cần sửa.
                foreach (var b in bars) {
                    var current = Convert.ToInt64(b.Handle, 16);
                    if (!barOldTag.ContainsKey(b.Handle) || !tagByOld.ContainsKey(current)) continue;
                    if (tagByOld[current].Count != 1) { log.AppendLine("  " + b.Handle + ": nhiều tag đang trỏ về thanh"); continue; }
                    tagChoice[b.Handle] = tagByOld[current][0]; takenTag.Add(tagByOld[current][0].Handle);
                }
                log.AppendLine("Vòng 0 (tag đã trỏ đúng thanh): " + tagChoice.Count);
                var pairs = new List<Tuple<double, Item, Item>>();
                foreach (var b in bars) {
                    if (!barOldTag.ContainsKey(b.Handle) || tagChoice.ContainsKey(b.Handle)) continue;
                    var curve = (Curve)t.GetObject(b.Id, OpenMode.ForRead);
                    foreach (var tg in tags) {
                        string sh; if (!tagSh.TryGetValue(tg.Handle, out sh) || sh != barLabel[b.Handle]) continue;
                        if (Math.Abs(tg.Old - barOldTag[b.Handle]) > 40) continue;
                        pairs.Add(Tuple.Create(curve.GetClosestPointTo(tagPoint[tg.Handle], false).DistanceTo(tagPoint[tg.Handle]), b, tg));
                    }
                }
                foreach (var p in pairs.OrderBy(x => x.Item1)) {
                    if (tagChoice.ContainsKey(p.Item2.Handle) || takenTag.Contains(p.Item3.Handle)) continue;
                    tagChoice[p.Item2.Handle] = p.Item3; takenTag.Add(p.Item3.Handle); distances.Add(p.Item1);
                }
                // Vòng 2: thanh chưa ghép do số hiệu thanh đã đổi mà tag chưa cập nhật; chỉ nhận tag chưa dùng nằm sát thanh (< 1 mm) và handle cũ gần.
                var second = new List<Tuple<double, Item, Item>>();
                foreach (var b in bars) {
                    if (!barOldTag.ContainsKey(b.Handle) || tagChoice.ContainsKey(b.Handle)) continue;
                    var curve = (Curve)t.GetObject(b.Id, OpenMode.ForRead);
                    foreach (var tg in tags) {
                        if (takenTag.Contains(tg.Handle) || Math.Abs(tg.Old - barOldTag[b.Handle]) > 40) continue;
                        var dist = curve.GetClosestPointTo(tagPoint[tg.Handle], false).DistanceTo(tagPoint[tg.Handle]);
                        if (dist < 1) second.Add(Tuple.Create(dist, b, tg));
                    }
                }
                foreach (var b in bars.Where(x => second.Count(s => s.Item2 == x) > 1)) log.AppendLine("  " + b.Handle + ": nhiều tag sát thanh ở vòng 2");
                foreach (var p in second.GroupBy(x => x.Item2).Where(g => g.Count() == 1).Select(g => g.First())) {
                    if (takenTag.Contains(p.Item3.Handle)) continue;
                    tagChoice[p.Item2.Handle] = p.Item3; takenTag.Add(p.Item3.Handle); distances.Add(p.Item1);
                    string sh; tagSh.TryGetValue(p.Item3.Handle, out sh);
                    log.AppendLine("  vòng 2: thanh " + p.Item2.Handle + " (SH " + barLabel[p.Item2.Handle] + ") <- tag " + p.Item3.Handle + " (SH " + sh + ")");
                }
                if (distances.Count > 0) log.AppendLine("Khoảng cách tag-thanh: min=" + distances.Min().ToString("0") + " max=" + distances.Max().ToString("0"));
                var plan = new List<Tuple<Item, Item, Item>>(); var errors = new List<string>();
                var usedTag = new HashSet<string>(); var usedDim = new HashSet<string>();
                foreach (var b in bars) {
                    Item tag = null, dim = null;
                    if (barOldTag.ContainsKey(b.Handle)) {
                        if (!tagChoice.TryGetValue(b.Handle, out tag)) { errors.Add(b.Handle + ": không tìm được tag cùng số hiệu, handle cũ gần, chưa dùng"); continue; }
                    }
                    if (barOldDim.ContainsKey(b.Handle)) {
                        var x = owner(barOldDim[b.Handle]);
                        if (x < 0 || !dimByOld.ContainsKey(x) || dimByOld[x].Count != 1) { errors.Add(b.Handle + ": không tìm được DIM duy nhất"); continue; }
                        dim = dimByOld[x][0];
                        if (!usedDim.Add(dim.Handle)) { errors.Add(b.Handle + ": DIM bị ghép trùng"); continue; }
                    }
                    plan.Add(Tuple.Create(b, tag, dim));
                }
                log.AppendLine("Ghép được " + plan.Count + "/" + bars.Count + "; lỗi " + errors.Count);
                foreach (var s in errors.Take(40)) log.AppendLine("  " + s);
                if (errors.Count > 0) {
                    log.AppendLine("--- Thanh chưa ghép (handle | SH | tag cũ | điểm giữa)");
                    foreach (var b in bars.Where(x => barOldTag.ContainsKey(x.Handle) && !tagChoice.ContainsKey(x.Handle))) {
                        var c = (Curve)t.GetObject(b.Id, OpenMode.ForRead); var mid = c.GetPointAtDist(c.GetDistanceAtParameter(c.EndParam) / 2);
                        log.AppendLine("  " + b.Handle + " | " + barLabel[b.Handle] + " | " + barOldTag[b.Handle].ToString("X") + " | " + mid.X.ToString("0") + "," + mid.Y.ToString("0"));
                    }
                    log.AppendLine("--- Tag chưa dùng (handle | SH | thanh cũ | vị trí | thanh chưa ghép gần nhất)");
                    foreach (var tg in tags.Where(x => !takenTag.Contains(x.Handle))) {
                        string sh; tagSh.TryGetValue(tg.Handle, out sh); var pt = tagPoint[tg.Handle]; string near = ""; double best = double.MaxValue;
                        foreach (var b in bars.Where(x => barOldTag.ContainsKey(x.Handle) && !tagChoice.ContainsKey(x.Handle))) {
                            var dd = ((Curve)t.GetObject(b.Id, OpenMode.ForRead)).GetClosestPointTo(pt, false).DistanceTo(pt);
                            if (dd < best) { best = dd; near = b.Handle + " d=" + dd.ToString("0") + " oldTag=" + barOldTag[b.Handle].ToString("X"); }
                        }
                        log.AppendLine("  " + tg.Handle + " | " + sh + " | " + tg.Old.ToString("X") + " | " + pt.X.ToString("0") + "," + pt.Y.ToString("0") + " | " + near);
                    }
                }
                if (errors.Count > 0 || plan.Count != bars.Count) { log.AppendLine("KHÔNG SỬA: còn lỗi ghép."); t.Abort(); File.WriteAllText(Path.Combine(Root, "relink-result.txt"), log.ToString()); return; }
                foreach (var p in plan) {
                    var bar = (Entity)t.GetObject(p.Item1.Id, OpenMode.ForWrite);
                    var a = bar.GetXDataForApplication("RCS_REBAR").AsArray();
                    if (p.Item2 != null) a[1] = new TypedValue(a[1].TypeCode, p.Item2.Handle);
                    if (p.Item3 != null) a[6] = new TypedValue(a[6].TypeCode, p.Item3.Handle);
                    using (var nb = new ResultBuffer(a)) bar.XData = nb;
                    foreach (var link in new[] { Tuple.Create(p.Item2, "RCS_TAG"), Tuple.Create(p.Item3, "RCS_DIM") }) {
                        if (link.Item1 == null) continue;
                        var ent = (Entity)t.GetObject(link.Item1.Id, OpenMode.ForWrite);
                        var x = ent.GetXDataForApplication(link.Item2).AsArray();
                        x[1] = new TypedValue(x[1].TypeCode, p.Item1.Handle);
                        using (var nb = new ResultBuffer(x)) ent.XData = nb;
                    }
                }
                t.Commit();
                log.AppendLine("ĐÃ SỬA " + plan.Count + " thanh.");
            }
            File.WriteAllText(Path.Combine(Root, "relink-result.txt"), log.ToString());
        } catch (System.Exception ex) {
            log.AppendLine("EXCEPTION " + ex); File.WriteAllText(Path.Combine(Root, "relink-result.txt"), log.ToString());
        }
    }
}
