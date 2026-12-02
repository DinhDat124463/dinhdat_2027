using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using kcs_common_oda;
using kcs_rcb_oda_2026;
using kcs_drawingvisual;
using Newtonsoft.Json;
using static kcs_drawingvisual.clsSYS_TYPE;
using static kcs_common.clsSYS_TYPE;

internal static class AcquisitionTests {
    private static int checks;
    private static string artifacts;
    [STAThread] private static int Main(string[] args) {
        artifacts=Path.Combine(args[0],DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
        Directory.CreateDirectory(artifacts);
        var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        int code=0;
        app.Dispatcher.BeginInvoke(new Action(async()=> {
            try { await Run(); Console.WriteLine("PASS checks="+checks+" artifacts="+artifacts); }
            catch(Exception ex) { Console.WriteLine("FAIL "+ex); code=1; }
            finally { try { ctrODA_Object.ShutdownOda(); } catch(Exception ex) { Console.WriteLine("Shutdown failure: "+ex); code=1; } app.Shutdown(); }
        }));
        app.Run(); return code;
    }
    private static void Check(bool value,string name) {
        if(!value) throw new InvalidOperationException(name);
        checks++; Console.WriteLine("PASS "+name);
    }
    private static string Hash(string p) { using(var s=File.OpenRead(p)) using(var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(s)); }
    private static async Task Run() {
        var msg=new List<string>{"stale"};
        Check(await clsRCB_TitleBlockReader.Read_Dwg(Path.Combine(artifacts,"missing.dwg"),msg)==null && msg.Count==1,"missing file reports fresh error");
        string wrong=Path.Combine(artifacts,"wrong.txt"); File.WriteAllText(wrong,"not dwg");
        Check(await clsRCB_TitleBlockReader.Read_Dwg(wrong,msg)==null && msg.Count==1,"non DWG extension rejected");
        string dwg=Path.Combine(artifacts,"frame.dwg");
        using(var source=new ctrODA_Object()) {
            Check(await source.CreateNewDrawingAsync(dwg,false),"native fixture database created without window");
            Check(source.AddRectangle(0,0,420,297,"0"),"outer native frame");
            Check(source.AddRectangle(10,10,410,287,"0"),"inner native frame");
            string line="";
            Check(source.AddLine(10,60,0,410,60,0,"0",ref line),"drawing area separator");
            string text="";
            Check(source.AddDbText(240,30,0,"TITLEBLOCK TEST",3,1,0,0,0,"Standard","0",ref text),"native text fixture");
            var handles=source.ReadModelSpaceEntities().Select(x=>x.Handle).ToList(); string blockName="";
            Check(source.CreateBlock("RCB_FRAME_TEST",handles,ref blockName),"native block created");
            string handle="";
            Check(source.InsertBlock(100000,200000,0,blockName,2,0,false,"","","0",ref handle),"native translated scaled block inserted");
            Check(source.SaveDrawing(false),"native fixture saved");
        }
        string before=Hash(dwg);
        KCS_DrawingObjectData drawing;
        string independent=Path.Combine(artifacts,"independent.dwg");
        using(var existing=new ctrODA_Object()) {
            Check(await existing.CreateNewDrawingAsync(independent,false),"second database created");
            Check(existing.AddRectangle(0,0,10,10,"0"),"second database marker");
            int count=existing.ReadModelSpaceEntities().Count;
            drawing=await clsRCB_TitleBlockReader.Read_Dwg(dwg,msg);
            Check(drawing!=null && drawing.Count>0 && msg.Count==0,"standalone DWG read succeeds without KSD");
            Check(existing.IsDrawingOpen && existing.CurrentFilePath==independent && existing.ReadModelSpaceEntities().Count==count,"reader preserves separate active database");
            Check(existing.ExtractDrawingEntities().Count>0,"other database remains usable after reader disposed");
        }
        Check(Hash(dwg)==before,"DWG bytes unchanged by read");
        Check(drawing.OfType<cSTR_DrawingBlock>().Any(b=>b.block_name=="RCB_FRAME_TEST"),"block carrier preserved");
        Check(drawing.OfType<cSTR_DrawingText>().Any(t=>t.text_string=="TITLEBLOCK TEST"),"native text preserved");
        var points=drawing.OfType<cSTR_DrawingPolyline>().SelectMany(x=>x.points).ToList();
        Check(points.Count>=8 && points.Min(x=>x.X)>=100000 && points.Max(x=>x.X)==100840,"block child geometry flattened in WCS with scale");
        var att=new OdaExtractedEntity { Kind=OdaExtractedEntityKind.Block, Name="TAG_FRAME", Handle="AB", Scale=1 };
        att.Points.Add(new OdaPoint3D(1,2,0)); att.Attributes.Add("SHEET_NAME","NAME VALUE"); att.Attributes.Add("SHEET_NO","02");
        var converted=molDrawingObjectConversion.Convert_Entity_To_Drawing_Object(att).OfType<cSTR_DrawingBlock>().Single();
        string tags=JsonConvert.SerializeObject(converted.attribute);
        Check(tags.Contains("SHEET_NAME") && tags.Contains("NAME VALUE") && tags.Contains("SHEET_NO"),"existing converter preserves ATT names and values");
        string corrupt=Path.Combine(artifacts,"corrupt.dwg");File.WriteAllText(corrupt,"invalid drawing");
        Check(await clsRCB_TitleBlockReader.Read_Dwg(corrupt,msg)==null && msg.Count>0,"corrupt DWG returns error without partial data");
        Check(await clsRCB_TitleBlockReader.Read_Dwg(dwg,msg)!=null && msg.Count==0,"valid read recovers after corrupt DWG");
        string empty=Path.Combine(artifacts,"empty.dwg");
        using(var blank=new ctrODA_Object()) {Check(await blank.CreateNewDrawingAsync(empty,false),"empty fixture created");Check(blank.SaveDrawing(false),"empty fixture saved");}
        Check(await clsRCB_TitleBlockReader.Read_Dwg(empty,msg)==null && msg.Count>0,"empty DWG rejected");
        await NativeAttributeFixture();
        await Ipc(drawing);
    }
    private static async Task NativeAttributeFixture() {
        string dxf=Path.Combine(artifacts,"frame-att-source.dxf");
        var text=new System.Text.StringBuilder();
        Action<int,object> pair=(code,value)=>{text.AppendLine(code.ToString());text.AppendLine(Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture));};
        Action<double,double,double,double> line=(x1,y1,x2,y2)=>{pair(0,"LINE");pair(8,"0");pair(10,x1);pair(20,y1);pair(30,0);pair(11,x2);pair(21,y2);pair(31,0);};
        Action<double,double,double,double> rect=(x1,y1,x2,y2)=>{line(x1,y1,x2,y1);line(x2,y1,x2,y2);line(x2,y2,x1,y2);line(x1,y2,x1,y1);};
        Action<string,string,double,double> attdef=(tag,value,x,y)=>{pair(0,"ATTDEF");pair(8,"0");pair(10,x);pair(20,y);pair(30,0);pair(40,3);pair(1,value);pair(3,tag);pair(2,tag);pair(70,0);pair(7,"STANDARD");};
        Action<string,string,double,double> attr=(tag,value,x,y)=>{pair(0,"ATTRIB");pair(8,"0");pair(10,x);pair(20,y);pair(30,0);pair(40,6);pair(1,value);pair(2,tag);pair(70,0);pair(7,"STANDARD");};
        pair(0,"SECTION");pair(2,"HEADER");pair(9,"$ACADVER");pair(1,"AC1009");pair(0,"ENDSEC");
        pair(0,"SECTION");pair(2,"BLOCKS");pair(0,"BLOCK");pair(8,"0");pair(2,"FRAME_ATT");pair(70,2);pair(10,0);pair(20,0);pair(30,0);pair(3,"FRAME_ATT");
        rect(0,0,420,297);rect(10,10,410,287);line(10,60,410,60);attdef("SHEET_NAME","DEFAULT",240,35);attdef("SHEET_NO","00",340,20);pair(0,"ENDBLK");pair(8,"0");pair(0,"ENDSEC");
        pair(0,"SECTION");pair(2,"ENTITIES");pair(0,"INSERT");pair(8,"0");pair(66,1);pair(2,"FRAME_ATT");pair(10,100000);pair(20,200000);pair(30,0);pair(41,2);pair(42,2);pair(43,2);
        attr("SHEET_NAME","NATIVE TITLE",100480,200070);attr("SHEET_NO","A-017",100680,200040);pair(0,"SEQEND");pair(8,"0");pair(0,"ENDSEC");pair(0,"EOF");
        File.WriteAllText(dxf,text.ToString(),System.Text.Encoding.ASCII);
        string dwg=Path.Combine(artifacts,"frame-att.dwg");
        using(var source=new ctrODA_Object()) {
            Check(await source.OpenFileAsync(dxf,false),"native ATT DXF fixture opens");
            Check(source.SaveDrawingAs(dwg,false),"native ATT DWG fixture saved");
        }
        string before=Hash(dwg); var errors=new List<string>();
        var drawing=await clsRCB_TitleBlockReader.Read_Dwg(dwg,errors);
        Check(drawing!=null && errors.Count==0,"standalone reader opens actual native ATT DWG");
        var block=drawing.OfType<cSTR_DrawingBlock>().Single(x=>x.block_name=="FRAME_ATT");
        string tags=JsonConvert.SerializeObject(block.attribute);
        Check(tags.Contains("SHEET_NAME") && tags.Contains("NATIVE TITLE") && tags.Contains("SHEET_NO") && tags.Contains("A-017"),"native DWG ATT names and instance values preserved");
        var model=kcs_rcb_core.molFunc_RCB_TitleBlock.Build_Title_Block(drawing,ENUM_PageSize.A3,errors);
        Check(model!=null && errors.Count==0,"SanHop-derived recognition accepts native ATT DWG");
        var names=kcs_rcb_core.molFunc_RCB_TitleBlock.Get_Title_Block_Tags(model,errors);
        Check(names!=null && names.Contains("SHEET_NAME") && names.Contains("SHEET_NO") && errors.Count==0,"core exposes actual native ATT tags");
        Check(Hash(dwg)==before,"native ATT DWG bytes unchanged after reading and recognition");
    }
    private static async Task Ipc(KCS_DrawingObjectData drawing) {
        var occupied=IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(x=>x.Port==21032 || x.Port==20032);
        if(occupied) throw new InvalidOperationException("Live RCB/KSD port in use; IPC skipped to avoid interference.");
        var precise=new cSTR_DrawingLine { start_point=new cSTR_Point(11.123456789012345678m,10000.123456789012345m,0), end_point=new cSTR_Point(12.123456789012345678m,10001.123456789012345m,0) };
        drawing.Add(precise);
        using(var host=new clsRCB_CadConnection(true)) using(var app=new clsRCB_CadConnection(false)) {
            var msg=new List<string>();
            Check(await host.Start_Receiving(msg),"isolated CAD endpoint starts");
            Check(await app.Start_Receiving(msg),"isolated app endpoint starts");
            int beamEvents=0,scans=0,mode=0; string lastId=null; var gate=new TaskCompletionSource<bool>();
            app.Drawing_Received += data=>Interlocked.Increment(ref beamEvents);
            host.Scan_Requested += id=>Interlocked.Increment(ref scans);
            host.Title_Block_Requested += async id=> {
                lastId=id;
                if(mode==4) return;
                if(mode==5) await gate.Task;
                string status=mode==1?"cancelled":mode==2?"busy":mode==3?"error":"ok";
                await host.Send_Title_Block(status=="ok"?drawing:null,id,status,"fixture "+status);
            };
            var received=await app.Request_Title_Block(msg);
            Check(received!=null && received.Count==drawing.Count && msg.Count==0,"dedicated titleblock IPC roundtrip");
            Check(received.OfType<cSTR_DrawingLine>().Any(x=>x.start_point.X==precise.start_point.X && x.start_point.Y==precise.start_point.Y && x.end_point.X==precise.end_point.X),"actual JSON socket IPC preserves high precision Decimal coordinates");
            Check(beamEvents==0 && scans==0,"titleblock does not trigger beam scan/import events");
            await host.Send_Title_Block(drawing,lastId,"ok","late duplicate"); await Task.Delay(100);
            Check(beamEvents==0,"late response cannot import beams");
            mode=1;msg.Add("stale"); Check(await app.Request_Title_Block(msg)==null && msg.Count==0,"IPC cancellation keeps error list empty");
            mode=2;Check(await app.Request_Title_Block(msg)==null && msg.Count==1,"IPC busy reports caller error");
            mode=3;Check(await app.Request_Title_Block(msg)==null && msg.Count==1,"IPC error reports caller error");
            mode=5;var firstErrors=new List<string>(); var first=app.Request_Title_Block(firstErrors);
            await Task.Delay(100); Check(await app.Request_Title_Block(msg)==null && msg.Count>0,"second concurrent selection rejected");
            gate.SetResult(true); Check(await first!=null && firstErrors.Count==0,"original selection completes after concurrency rejection");
            mode=4;var pending=app.Request_Title_Block(msg);await Task.Delay(100);app.Dispose();
            Check(await pending==null && msg.Count>0,"closing connection resolves pending titleblock request");
        }
    }
}