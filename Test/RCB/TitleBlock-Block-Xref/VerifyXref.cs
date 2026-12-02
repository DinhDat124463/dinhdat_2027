using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using kcs_common_oda;
using kcs_rcb_core;
using kcs_rcb_oda_2026;
using S=kcs_rcb_core.clsSYS_VAR;
using C=kcs_common.clsSYS_TYPE;
using D=kcs_drawingvisual.clsSYS_TYPE;
using T=kcs_rcb_core.molFunc_RCB_TitleBlock;
using R=RCB_2026.clsRCB_Project;
using O=kcs_rcb_oda_2026.Services.clsRCB_Export;
using Licensing=KCS_Structural_Detailing.Services.Licensing.DetailingLicenseSession;

static partial class Verify {
    static void Probe() {
        var folder=ExtraFolder("probe");
        var file=Path.Combine(folder,"source.dwg");File.Copy(Path.Combine(run,"moved-original-copy.dwg"),file);
        using(var host=new ctrODA_Object())using(var copy=new ctrODA_Object()){
            Wait(host.CreateNewDrawingAsync(Path.Combine(folder,"host.dwg"),false));Wait(copy.CreateNewDrawingAsync(Path.Combine(folder,"clone.dwg"),false));
            string n=null,h=null;host.AttachXref(file,"source.dwg","PickName",52000,67000,0,1.5,Math.PI,false,ref n,ref h);
            var ch=copy.PasteEntitiesFrom(host,new[]{h},-5000,-4800,0).Single();
            Action<ctrODA_Object,string> dump=(db,hh)=>{
              string bn=null,display=null;
              Console.WriteLine("handle "+hh+" name "+db.TryGetBlockReferenceNameByHandle(hh,ref bn)+":"+bn+" display "+db.TryGetBlockReferenceDisplayNameByHandle(hh,ref display)+":"+display+" xrefs "+String.Join(";",db.GetXrefs().Select(x=>x.Name+"="+x.StoredPath+" active="+x.ReferenceCount)));
              foreach(var e in db.ExtractDrawingEntities(new[]{hh}).Take(5))Console.WriteLine("  "+e.Kind+" "+e.Name+" h="+e.Handle+" p="+(e.Points.Count>0?e.Points[0].X+","+e.Points[0].Y:"none")+" scale="+e.Scale+" rotation="+e.Rotation);
            };
            dump(host,h);dump(copy,ch);var x=copy.GetXrefs().FirstOrDefault();if(x!=null)copy.SetXrefPath(x.Name,file,true);Console.WriteLine("bind="+copy.BindRcsXrefs());foreach(var e in copy.ReadModelSpaceEntities())dump(copy,e.Handle);
        }
    }
    static void Modes(string mode) {
        if(mode=="probe"){Probe();return;}
        var folder=ExtraFolder(mode);
        S.cSTR_Project project=null;
        Check(R.Try_Load(projectPath,ref project,ref errors),"read saved project in a new process");
        var baseTitle=project.TitleBlock;
        Check(baseTitle.ExternalSource!=null && baseTitle.ExternalSource.FilePath==srcPath && baseTitle.EmbeddedDwg!=null,"saved file has both original source path and embedded native DWG");
        if(mode=="ui"){TestModeControls(project);return;}
        var real=Path.Combine(folder,"mau-goc.dwg");
        bool fromPick=mode.StartsWith("pick");
        var input=Path.Combine(run,"moved-original-copy.dwg");
        if(fromPick) {
            File.Copy(input,real,true);
            project.TitleBlock=PickSource(folder,real,mode!="pick-block",baseTitle,mode=="pick-clip");
        } else if(mode=="live" || mode=="multi" || mode=="rollback" || mode=="corrupt") {
            File.Copy(input,real,true);
            var capture=Wait(clsRCB_TitleBlockReader.Read_Dwg(real,errors)) as cSTR_RCB_TitleBlockDrawing;
            project.TitleBlock.ExternalSource=capture.ExternalSource;
        }
        if(mode=="multi") {
            var clone=Newtonsoft.Json.JsonConvert.DeserializeObject<S.cSTR_Floor>(Newtonsoft.Json.JsonConvert.SerializeObject(project.Floors[0]));
            clone.id=99;clone.Name="T2";
            FloorData("SplitDrawing").SetValue(clone,Layout(project.Floors[0]),null);
            FloorData("SplitDrawingSourceKey").SetValue(clone,typeof(R).GetMethod("Get_Floor_Split_Source_Key",sn).Invoke(null,new object[]{clone}),null);
            project.Floors.Add(clone);
        }
        projectPath=Path.Combine(folder,"Du-an.rcb26");
        Check(R.Try_Save(project,projectPath,ref errors,null,null,true),"save selected sample and both source and frame layout");
        project=null; Check(R.Try_Load(projectPath,ref project,ref errors),"reopen saved project");
        var requests=new List<clsRCB_ExportRequest>();
        foreach(var floor in project.Floors){
            var req=new clsRCB_ExportRequest{Filename=projectPath,ProjectId=project.ProjectId,FloorId=floor.id,BeamIds=floor.Beams.Select(x=>x.id).ToList(),FramesOnly=true};
            Check(clsRCB_ExportDrawing.Try_Prepare(req,floor,new clsRCB_PreviewCache(),Layout(floor),project.RenderSettings,errors,null,false,project.TitleBlock),"prepare normal export payload");
            requests.Add(req);
        }
        var request=requests.First();
        if(requests.Count>1) request=new clsRCB_ExportRequest{Filename=projectPath,ProjectId=project.ProjectId,FramesOnly=true,FloorRequests=requests};
        request.LinkTitleBlock=true;
        int sheets=requests.Count*2;
        var dwg=Path.Combine(folder,"Ban-ve.dwg");
        var side=Path.Combine(folder,T.Get_Title_Block_Definition_Name(project.TitleBlock)+".dwg");
        if(mode=="corrupt")File.WriteAllText(real,"This copy is no longer a readable DWG.");
        bool standalone=mode=="missing" || mode=="pick-block" || mode=="corrupt";
        var want=standalone?side:real;
        var sourceHash=File.Exists(real)?FileHash(real):null;
        var exported=typeof(O).GetMethod("Export_Beams_Ex_Run",sn);
        var check=(Func<List<string>,bool>)Delegate.CreateDelegate(typeof(Func<List<string>,bool>),typeof(KCS_Structural_Detailing.MainWindow).GetMethod("Check_RCB_Export_License",sn));
        Licensing.Configure(new Window{ShowInTaskbar=false},()=>false,s=>Console.WriteLine(s));
        try {
            Check(Wait(Licensing.PrepareStartupAsync()) && check(errors),"KSD license accepted");
            using(var viewer=new ctrODA_Object()) {
                var service=Service(viewer,folder); Check(service.Create(dwg),"create destination DWG");
                var host=new PointHost();
                var proxy=(ITestCadDocument)host.GetTransparentProxy();
                Func<clsRCB_ExportResponse> go=()=>(clsRCB_ExportResponse)exported.Invoke(null,new object[]{proxy,request,null,Path.Combine(folder,"CTK.txt"),check});
                if(mode=="rollback") {
                    host.CancelPoint=true; Check(go().Status=="cancelled" && viewer.GetXrefs().Count==0,"cancel before inserting or attaching");
                    host.CancelPoint=false;host.FailDrawing=true;var failed=go(); Check(failed.Status!="ok" && viewer.GetXrefs().Count==0,"failed batch removes new definition, probe and references");
                    host.FailDrawing=false;
                }
                var res=go(); Check(res.Status=="ok","export XREF: "+res.Status+" "+String.Join(" | ",res.Messages));
                if(standalone) Check(File.Exists(side) && FileHash(side)==Hash(project.TitleBlock.EmbeddedDwg),"create one exact durable DWG from saved sample");
                else Check(!File.Exists(side),"reuse original external DWG");
                var one=viewer.GetXrefs().Single();
                Check(one.ReferenceCount==sheets && Path.GetFullPath(Path.Combine(folder,one.StoredPath))==want,"single definition for "+sheets+" references to expected file: "+one.StoredPath);
                Check(service.Save(),"flush actual output before native inspection"); var outer=SheetBounds(viewer,one.Name);
                Check(outer.Count==sheets,"native sheet count before saving");
                var first=outer.OrderBy(x=>x.X1).ThenByDescending(x=>x.Y2).First();
                Console.WriteLine("First sheet actual "+first.X1+","+first.Y2+" expected 1500,12000");Check(Math.Abs(first.X1-1500m)<.05m && Math.Abs(first.Y2-12000m)<.05m,"actual outer border anchored at picked top left");
                if(mode=="rollback"){
                    host.FailDrawing=true;Check(go().Status!="ok" && viewer.GetXrefs().Single().ReferenceCount==sheets,"failed repeat preserves pre-existing XREF placements");host.FailDrawing=false;
                }
                if(mode=="pick-xref") {
                    Check(Math.Abs(Math.Abs(project.TitleBlock.ExternalSource.Rotation)-Math.PI)<.00001,"picked reference rotation survives save and reopen");
                }
                if(mode=="missing" || mode=="pick-block") {
                    var stamp=File.GetLastWriteTimeUtc(side);
                    Check(go().Status=="ok" && File.GetLastWriteTimeUtc(side)==stamp && viewer.GetXrefs().Single().ReferenceCount==2*sheets,"repeat reuses existing file and definition");
                    sheets*=2;
                }
                request.LinkTitleBlock=false;
                var asBlock=go();Check(asBlock.Status=="ok" && host.Imports==1 && viewer.GetXrefs().Single().ReferenceCount==sheets,"switch same source to independent internal Block in same DWG");
                var blockBounds=SheetBounds(viewer,T.Get_Title_Block_Definition_Name(project.TitleBlock));
                var xtext=TextPositions(viewer,one.Name);
                var btext=TextPositions(viewer,T.Get_Title_Block_Definition_Name(project.TitleBlock));
                Check(btext.Count>=40 && xtext.Count==btext.Count && btext.All(bt=>xtext.Any(xt=>xt.Text==bt.Text && Math.Abs(xt.Points[0].X-bt.Points[0].X)<.05 && Math.Abs(xt.Points[0].Y-bt.Points[0].Y)<.05)),"all source text insertions match between external and internal templates");
                Check(blockBounds.Count==requests.Count*2 && blockBounds.All(x=>outer.Any(y=>Math.Abs(x.X1-y.X1)<.05m && Math.Abs(x.Y1-y.Y1)<.05m && Math.Abs(x.X2-y.X2)<.05m && Math.Abs(x.Y2-y.Y2)<.05m)),"each real XREF matches the four outer edges of the corresponding Block");
                Check(service.Save(),"save generated DWG");service.Close();
            }
            using(var reopen=new ctrODA_Object()) {
                Check(Wait(reopen.OpenFileAsync(dwg,false)),"reopen exported native DWG");
                var xr=reopen.GetXrefs().Single();
                if(mode=="pick-clip") {
                    int clips=0; foreach(var entity in reopen.ReadModelSpaceEntities().Where(e=>e.TypeName.Contains("BlockReference"))) {
                        string display=null;if(!reopen.TryGetBlockReferenceDisplayNameByHandle(entity.Handle,ref display) || display!=xr.Name)continue;
                        var filter=reopen.GetXClipSnapshot(entity.Handle);Check(filter.HasFilter && filter.IsEnabled && filter.Boundary.Count>=2,"sheet XREF clip survives reopen");clips++;
                    }
                    Check(clips==sheets,"native clip on every sheet linked to original DWG");
                }
                Check(xr.ReferenceCount==sheets && SheetBounds(reopen,xr.Name).Count==sheets && SheetBounds(reopen,T.Get_Title_Block_Definition_Name(project.TitleBlock)).Count==requests.Count*2,"XREF and Block placements survive reopening");
            }
            if(sourceHash!=null)Check(FileHash(real)==sourceHash,"original DWG kept byte-identical");
            if(mode=="live")CheckExternalReload(folder,real,dwg,T.Get_Title_Block_Definition_Name(project.TitleBlock));
        } finally {Licensing.Shutdown();}
    }

    static void CheckExternalReload(string folder,string source,string drawing,string blockName) {
        var relocate=Path.Combine(folder,"di-chuyen");Directory.CreateDirectory(relocate);
        var newDrawing=Path.Combine(relocate,Path.GetFileName(drawing));var newSource=Path.Combine(relocate,Path.GetFileName(source));
        File.Copy(drawing,newDrawing);File.Copy(source,newSource);
        using(var external=new ctrODA_Object()) {
            Check(Wait(external.OpenFileAsync(newSource,false)),"edit relocated copy of external template");
            string h=null;Check(external.AddDbText(250,300,0,"UPDATED_XREF_TEST",30,1,0,0,0,"Standard","0",ref h) && external.SaveDrawing(false),"save external-only text change");
        }
        using(var result=new ctrODA_Object()){
            Check(Wait(result.OpenFileAsync(newDrawing,false)),"open relocated destination with linked DWG");
            var xr=result.GetXrefs().Single();Check(result.ReloadXref(xr.Name),"reload external DWG");
            Check(TextPositions(result,xr.Name).Any(x=>x.Text=="UPDATED_XREF_TEST") && !TextPositions(result,blockName).Any(x=>x.Text=="UPDATED_XREF_TEST"),"external DWG edit appears on linked sheet and leaves embedded Block independent");
        }
    }

    static List<OdaExtractedEntity> TextPositions(ctrODA_Object viewer,string name) {
        foreach(var handle in viewer.ReadModelSpaceEntities().Where(item=>item.TypeName.Contains("BlockReference"))) {
            string display=null;
            if(viewer.TryGetBlockReferenceDisplayNameByHandle(handle.Handle,ref display) && display==name)
                return viewer.ExtractDrawingEntities(new[]{handle.Handle}).Where(item=>item.Kind==OdaExtractedEntityKind.Text).ToList();
        }
        throw new Exception("Missing native title reference "+name);
    }
    static List<C.cSTR_Line> SheetBounds(ctrODA_Object db,string name) {
        var result=new List<C.cSTR_Line>();
        var top=db.ReadModelSpaceEntities();
        Console.WriteLine("root types: "+String.Join(", ",top.GroupBy(t=>t.TypeName).Select(g=>g.Key+"="+g.Count()))+" target="+name);
        foreach(var e in top.Where(x=>x.TypeName.Contains("BlockReference") || x.TypeName.Contains("Xref") || x.TypeName.Contains("ExternalReference"))) {
            string block=null;
            bool named=db.TryGetBlockReferenceDisplayNameByHandle(e.Handle,ref block);
            var items=db.ExtractDrawingEntities(new[]{e.Handle});
            if(!named)continue;
            if(block!=name && (items.Count==0 || items[0].Name!=name))continue;
            var geometry=new D.KCS_DrawingObjectData();
            foreach(var entity in items)
                geometry.AddRange(molDrawingObjectConversion.Convert_Entity_To_Drawing_Object(entity));
            result.Add(T.Get_Title_Block_Source_Bounds(geometry));
        }
        return result;
    }

    static cSTR_RCB_TitleBlockData PickSource(string folder,string source,bool xref,cSTR_RCB_TitleBlockData original,bool clip) {
        var hostFile=Path.Combine(folder,"KSD-chon.dwg");
        using(var viewer=new ctrODA_Object()) {
            var service=Service(viewer,folder);Check(service.Create(hostFile),"create KSD source with other drawing objects");
            string handle=null,name=null,extra=null;
            if(xref) Check(viewer.AttachXref(source,Path.GetFileName(source),"MauLienKet",52000,67000,0,1.5,Math.PI,false,ref name,ref handle),"place transformed external reference by relative path");
            else {
                Check(viewer.ImportBlockDefinition(source,"MauNoi",ref name) && viewer.InsertBlock(1500,2500,0,name,1,0,false,null,null,"0",ref handle),"place ordinary local block");
            }
            if(clip) Check(viewer.XClipBlock(handle,9000,37500,0,49000,64000,0),"apply real XCLIP rectangle on picked XREF");
            Check(viewer.AddLine(-800000,-800000,0,-850000,-850000,0,"0",ref extra),"add unrelated host entity");
            viewer.RegenerateDatabaseGraphics(); Check(service.Save(),"save source fixture before window selection");
            var inWindow=viewer.SelectEntitiesInWorldWindow(-150000,-150000,150000,150000);
            Console.WriteLine("Window roots "+String.Join(",",inWindow)+" expected "+handle+" unrelated "+extra);
            Check(inWindow.Contains(handle) && !inWindow.Contains(extra),"CAD window selects just the intended root");
            var host=new PointHost{WindowPoints=new List<C.cSTR_Point>{new C.cSTR_Point(-150000,-150000),new C.cSTR_Point(150000,150000)}};
            var proxy=(ITestCadDocument)host.GetTransparentProxy();
            cSTR_RCB_TitleBlockDrawing sample=null;
            using(var app=new RCB_2026.clsRCB_CadConnection(false)) {
                try {
                    Check(clsRCB.RCB_Api(proxy,errors) && Wait(app.Start_Receiving(errors)),"start real KSD/RCB IPC");
                    sample=Wait(app.Request_Title_Block(errors)) as cSTR_RCB_TitleBlockDrawing;
                } finally { clsRCB.RCB_Api_Stop(); }
            }
            Check(sample!=null && sample.EmbeddedDwg.Length>1000,"snapshot received via KSD IPC");
            if(xref) Check(sample.ExternalSource!=null && sample.ExternalSource.FilePath==source && sample.ExternalSource.InsertOffset!=null && Math.Abs(sample.ExternalSource.Scale-1.5)<.001,"IPC preserves actual external path and picked scale");
            else Check(sample.ExternalSource==null,"ordinary selection does not reference host drawing");
            if(clip)Check(sample.ExternalSource.HasClip,"picked XREF retains external link and spatial filter");
            var title=T.Build_Title_Block(sample,C.ENUM_PageSize.A3,errors);
            Check(title!=null,"recognize selected title block");
            var b=title.SourceBounds;
            var region=original.Config.drawing_space;var factor=b.Get_Dx()/original.Config.outer_frame.Get_Dx();
            var x1=b.X1+region.X1*factor;var y1=b.Y1+region.Y1*factor;var x2=b.X1+region.X2*factor;var y2=b.Y1+region.Y2*factor;
            title=T.Set_Title_Block_Region(title,"drawing_space",new List<C.cSTR_Point>{new C.cSTR_Point(x1,y1),new C.cSTR_Point(x2,y1),new C.cSTR_Point(x2,y2),new C.cSTR_Point(x1,y2)},errors);
            Check(title!=null && T.Validate_Title_Block(title,errors),"selected bounds exclude unrelated entity and survive validation");
            service.Close();return title;
        }
    }
    static void TestModeControls(S.cSTR_Project p) {
        var f=p.Floors[0];
        var v=new RCB_2026.Views.vRCB_Import(p,f,projectPath,null,p.Floors.ToList());
        var panel=(StackPanel)v.FindName("pnlTitleMode");var block=(RadioButton)v.FindName("optTitleBlock");
        var xref=(RadioButton)v.FindName("optTitleXref");var frames=(RadioButton)v.FindName("optFrames");var full=(RadioButton)v.FindName("optFull");
        Check(panel.Visibility==Visibility.Collapsed,"hide frame choices for full beams");
        frames.IsChecked=true;Check(panel.Visibility==Visibility.Visible && block.IsChecked==true && !v.Link_Title_Block,"frame export opens with Block");
        xref.IsChecked=true;Check(v.Link_Title_Block,"select external reference on export");full.IsChecked=true;Check(!v.Link_Title_Block && panel.Visibility==Visibility.Collapsed,"return to full beams resets effective mode");
        p.TitleBlock=null; frames.IsChecked=true;Check(panel.Visibility==Visibility.Collapsed && !v.Link_Title_Block,"no title choices without project template");v.Close();
    }
}
