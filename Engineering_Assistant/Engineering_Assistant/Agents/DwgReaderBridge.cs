using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;

// Loaded only by the isolated Core Console process on a temporary drawing copy.
public class DwgReaderBridge
{
    private readonly List<Dictionary<string, object>> entities = new List<Dictionary<string, object>>();
    private readonly HashSet<string> limitations = new HashSet<string>();
    private Transaction transaction;
    private int geometryCount;
    private const int MaximumEntities = 100000;

    [CommandMethod("CEA_READ_DWG", CommandFlags.Session)]
    public void Read_Dwg()
    {
        string output = Environment.GetEnvironmentVariable("CEA_DWG_OUTPUT");
        if (String.IsNullOrEmpty(output)) return;
        Database database = HostApplicationServices.WorkingDatabase;
        using (transaction = database.TransactionManager.StartTransaction())
        {
            BlockTable blocks = (BlockTable)transaction.GetObject(database.BlockTableId, OpenMode.ForRead);
            foreach (ObjectId blockId in blocks)
            {
                BlockTableRecord block = (BlockTableRecord)transaction.GetObject(blockId, OpenMode.ForRead);
                if (!block.IsLayout) continue;
                Layout layout = (Layout)transaction.GetObject(block.LayoutId, OpenMode.ForRead);
                foreach (ObjectId entityId in block)
                {
                    Entity entity = transaction.GetObject(entityId, OpenMode.ForRead) as Entity;
                    if (entity != null)
                        Read_Entity(entity, layout.LayoutName, entity.Handle.ToString(), Matrix3d.Identity, "", new HashSet<ObjectId>());
                }
            }
            transaction.Commit();
        }
        limitations.Add("Dữ liệu lấy từ đối tượng DWG, tọa độ theo từng không gian Model/Layout. Chưa kết xuất hình hoặc kiểm tra đầy đủ hình học, nét và ký hiệu.");
        var result = new Dictionary<string, object> {
            { "units", database.Insunits.ToString() },
            { "entities", entities },
            { "limitations", limitations.ToArray() }
        };
        JavaScriptSerializer serializer = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue };
        File.WriteAllText(output, serializer.Serialize(result), new System.Text.UTF8Encoding(false));
    }

    private void Read_Entity(Entity entity, string layout, string handle, Matrix3d transform,
                             string inheritedLayer, HashSet<ObjectId> parents)
    {
        if (entities.Count >= MaximumEntities)
        {
            limitations.Add("Tệp có quá nhiều đối tượng. Đã đọc tối đa 100000 đối tượng; cần chia bản vẽ để rà soát phần còn lại.");
            return;
        }
        string layer = entity.Layer;
        if (layer == "0" && !String.IsNullOrEmpty(inheritedLayer)) layer = inheritedLayer;
        LayerTableRecord layerRecord = (LayerTableRecord)transaction.GetObject(entity.LayerId, OpenMode.ForRead);
        if (!entity.Visible || layerRecord.IsOff || layerRecord.IsFrozen) return;

        BlockReference insert = entity as BlockReference;
        if (insert != null)
        {
            BlockTableRecord block = (BlockTableRecord)transaction.GetObject(insert.BlockTableRecord, OpenMode.ForRead);
            if (block.IsFromExternalReference)
            {
                limitations.Add("Có tham chiếu ngoài «" + block.Name + "». Cần bản DWG đã Bind xref để kiểm tra đầy đủ nội dung.");
                return;
            }
            if (parents.Contains(block.ObjectId))
            {
                limitations.Add("Bỏ qua block tham chiếu vòng tại handle " + handle + ".");
                return;
            }
            foreach (ObjectId attributeId in insert.AttributeCollection)
            {
                AttributeReference attribute = transaction.GetObject(attributeId, OpenMode.ForRead) as AttributeReference;
                if (attribute != null && !attribute.Invisible)
                    Read_Entity(attribute, layout, handle + "/" + attribute.Handle.ToString(), transform, layer, parents);
            }
            HashSet<ObjectId> nested = new HashSet<ObjectId>(parents);
            nested.Add(block.ObjectId);
            Matrix3d childTransform = transform * insert.BlockTransform;
            foreach (ObjectId childId in block)
            {
                Entity child = transaction.GetObject(childId, OpenMode.ForRead) as Entity;
                AttributeDefinition definition = child as AttributeDefinition;
                if (definition != null && (!definition.Constant || definition.Invisible)) continue;
                if (child != null)
                    Read_Entity(child, layout, handle + "/" + child.Handle.ToString(), childTransform, layer, nested);
            }
            return;
        }

        string text = "";
        Point3d position = Point3d.Origin;
        DBText single = entity as DBText;
        MText multi = entity as MText;
        Dimension dimension = entity as Dimension;
        if (single != null) { text = single.TextString; position = single.Position; }
        else if (multi != null) { text = multi.Text; position = multi.Location; }
        else if (dimension != null)
        {
            text = dimension.DimensionText;
            if (String.IsNullOrEmpty(text)) text = "<>";
            position = dimension.TextPosition;
        }

        // Keep space for labels appearing later in a large drawing's database order.
        if (String.IsNullOrEmpty(text) && dimension == null)
        {
            if (geometryCount >= 10000)
            {
                limitations.Add("Đã giới hạn dữ liệu hình học ở 10000 đối tượng; tiếp tục đọc nhãn và kích thước trong tệp.");
                return;
            }
            geometryCount++;
        }

        var record = new Dictionary<string, object> {
            { "handle", handle }, { "layout", layout }, { "layer", layer },
            { "type", entity.GetType().Name }, { "text", text },
            { "position", Point(position.TransformBy(transform)) }
        };
        if (dimension != null)
        {
            record["measurement"] = dimension.Measurement;
            record["measurementNote"] = "Giá trị hình học trong DWG; nội dung hiển thị phụ thuộc kiểu kích thước và DimensionText.";
        }
        try
        {
            Extents3d bounds = entity.GeometricExtents;
            bounds.TransformBy(transform);
            record["min"] = Point(bounds.MinPoint);
            record["max"] = Point(bounds.MaxPoint);
        }
        catch (Autodesk.AutoCAD.Runtime.Exception) { }
        Line line = entity as Line;
        if (line != null)
        {
            record["start"] = Point(line.StartPoint.TransformBy(transform));
            record["end"] = Point(line.EndPoint.TransformBy(transform));
        }
        Polyline polyline = entity as Polyline;
        if (polyline != null)
        {
            record["closed"] = polyline.Closed;
            var vertices = new List<object>();
            for (int index = 0; index < polyline.NumberOfVertices; index++)
                vertices.Add(new Dictionary<string, object> {
                    { "point", Point(polyline.GetPoint3dAt(index).TransformBy(transform)) },
                    { "bulge", polyline.GetBulgeAt(index) }
                });
            record["vertices"] = vertices;
        }
        if (entity.GetType().Name == "ProxyEntity")
            limitations.Add("Có đối tượng Proxy chưa có bộ giải mã. Cần phần mềm tạo bản vẽ hoặc xuất PDF để xem đủ.");
        entities.Add(record);
    }

    private static double[] Point(Point3d point)
    {
        return new[] { point.X, point.Y, point.Z };
    }
}
