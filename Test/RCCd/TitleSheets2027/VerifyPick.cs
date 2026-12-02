using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using kcs_rccd_app;
using kcs_rcb_core;
using C=kcs_common.clsSYS_TYPE;
using D=kcs_drawingvisual.clsSYS_TYPE;
class VerifyPick {
 static int checks;
 static BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
 static void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}
 static object Field(object ui,string name){return ui.GetType().GetField(name,F).GetValue(ui);}
 static object Call(object ui,string name,params object[] args){return ui.GetType().GetMethod(name,F).Invoke(ui,args);}
 static void Click(FrameworkElement ui,string name){((System.Windows.Controls.Primitives.ButtonBase)ui.FindName(name)).RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));}
 static cSTR_RCB_TitleBlockData Title(object ui){return (cSTR_RCB_TitleBlockData)Field(ui,"titleBlock");}
 static void Pick(object ui,decimal x,decimal y){Call(ui,"preview_Mouse_Picked",new C.cSTR_Point(x,y));}
 [STAThread]static int Main(){
  try{Run();Console.WriteLine("CHECKS "+checks);return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
 static void Run(){
  var app=new System.Windows.Application();
  kcs_common.clsKCS_Config.KCS_Config_Default();
  var objects=new D.KCS_DrawingObjectData();
  objects.Add(new D.cSTR_DrawingLine{start_point=new C.cSTR_Point(0,0),end_point=new C.cSTR_Point(420,0)});
  objects.Add(new D.cSTR_DrawingLine{start_point=new C.cSTR_Point(0,297),end_point=new C.cSTR_Point(420,297)});
  var errors=new List<string>();
  var title=molFunc_RCB_TitleBlock.Build_Title_Block(objects,C.ENUM_PageSize.A3,errors);
  Check(title!=null,"Open-edge title block "+string.Join("/",errors));
  var space=new List<C.cSTR_Point>{new C.cSTR_Point(10,60),new C.cSTR_Point(410,60),new C.cSTR_Point(410,287),new C.cSTR_Point(10,287)};
  title=molFunc_RCB_TitleBlock.Set_Title_Block_Region(title,"drawing_space",space,errors);
  title.FrameScale=25;title.DrawingName="CHI TIẾT CỘT";title.UseDrawingTags=false;
  Check(molFunc_RCB_TitleBlock.Validate_Title_Block(title,errors),"Manual drawing space "+string.Join("/",errors));
  cSTR_RCB_TitleBlockData applied=null;
  var ui=new ucRccdTitleBlockEditor(title,null,null,t=>{applied=t;return Task.FromResult(true);});
  Click(ui,"btnPickDrawingName");
  Pick(ui,330,25);
  Check((int)Field(ui,"pickMode")==1 && (string)Field(ui,"pickedField")=="tbv_space","Failed closed-cell name pick switches to REC for name");
  Check(((RadioButton)ui.FindName("rdbPickRec")).IsChecked==true && ((List<C.cSTR_Point>)Field(ui,"pickedPoints")).Count==0,"Failed interior click is not a rectangle corner");
  Check(((TextBlock)ui.FindName("lblStatus")).Text.Contains("Tên bản vẽ"),"Status identifies name target");
  Pick(ui,270,10);Pick(ui,410,35);
  Check(Title(ui).Config.tbv_space.X1==270 && Title(ui).Config.tbv_space.X2==410 && Title(ui).DrawingNameContour.Count==4,"Two corners select name without closed source edges");
  Check(Title(ui).Config.drawing_space.X1==10 && Title(ui).Config.drawing_space.Y1==60,"Drawing space is unchanged by name pick");
  ((RadioButton)ui.FindName("rdbPickCell")).IsChecked=true;
  Click(ui,"btnPickDrawingNumber");
  Pick(ui,230,25);
  Check((int)Field(ui,"pickMode")==1 && (string)Field(ui,"pickedField")=="sbv_space","Failed closed-cell number pick switches to REC for number");
  Pick(ui,180,10);Pick(ui,250,35);
  Check(Title(ui).Config.sbv_space.X1==180 && Title(ui).Config.sbv_space.X2==250,"Two corners select number");
  Check(Title(ui).Config.tbv_space.X1==270,"Number selection keeps name region");
  Click(ui,"btnPickDrawingName");
  ((RadioButton)ui.FindName("rdbPickPolygon")).IsChecked=true;
  Click(ui,"rdbPickPolygon");
  Check((string)Field(ui,"pickedField")=="tbv_space" && (int)Field(ui,"pickMode")==2,"Switch to polygon keeps active name target");
  Pick(ui,270,10);Pick(ui,410,10);Pick(ui,410,35);Pick(ui,270,35);
  Check((bool)Call(ui,"Complete_Region_Pick"),"Polygon completes name region");
  Click(ui,"btnPickDrawingNumber");
  ((RadioButton)ui.FindName("rdbPickRec")).IsChecked=true;Click(ui,"rdbPickRec");
  Check((string)Field(ui,"pickedField")=="sbv_space" && (int)Field(ui,"pickMode")==1,"Switch to REC keeps active number target");
  Pick(ui,180,10);Pick(ui,250,35);
  ((RadioButton)ui.FindName("rdbPickCell")).IsChecked=true;Click(ui,"rdbPickCell");
  Check((string)Field(ui,"pickedField")=="drawing_space" && (int)Field(ui,"pickMode")==0,"New standalone pick still targets drawing space");
  var before=Title(ui);Pick(ui,100,100);
  Check((int)Field(ui,"pickMode")==0 && ReferenceEquals(before,Title(ui)),"Drawing space closed-cell failure keeps original behavior and template");
  Call(ui,"Cancel_Region_Pick");
  Click(ui,"btnApply");
  Check(applied!=null && applied.Config.tbv_space.X1==270 && applied.Config.sbv_space.X1==180,"Apply accepts both manually picked fields");
 }
}
