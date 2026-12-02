using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Engineering_Assistant;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Application=System.Windows.Application;

internal class Launcher {
    internal static string Bin;
    [STAThread] static int Main(string[] args) {
        Bin=args[0];
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e) {
            var name=new AssemblyName(e.Name).Name;
            var file=Path.Combine(Bin,name+(name=="Engineering_Assistant"?".exe":".dll"));
            return File.Exists(file)?Assembly.LoadFrom(file):null;
        };
        try {return Suite.Run(args[1],args[2]);}
        catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
public class CaptureCoordinator : IChatCoordinator {
    public CoordinatorRequest Last;
    public Task<CoordinatorReply> Process_Message_Async(CoordinatorRequest request,CancellationToken token) {
        Last=request;
        return Task.FromResult(new CoordinatorReply(request.CurrentMessage.Id,"Đã nhận tệp."));
    }
}
internal class Suite {
    const BindingFlags Priv=BindingFlags.Instance|BindingFlags.NonPublic;
    static Window w;
    static string folder;
    static Type form=typeof(CivilEngineeringAssistant);
    static CaptureCoordinator fake;
    static T Get<T>(string name){return (T)w.FindName(name);}
    static object Field(string name){return form.GetField(name,Priv).GetValue(w);}
    static ChatConversation Chat(){return (ChatConversation)Field("currentChat");}
    static ChatWorkspace Space(){return (ChatWorkspace)Field("currentSpace");}
    static ChatArchive Archive(){return (ChatArchive)Field("history");}
    static object Invoke(string name,params object[] args){return form.GetMethod(name,Priv).Invoke(w,args);}
    static void Check(bool ok,string label){if(!ok)throw new Exception(label+" | "+Get<TextBlock>("storageStatus").Text);}
    static void Open() {
        if(fake==null)w=(Window)form.GetConstructor(Priv,null,new[]{typeof(string)},null).Invoke(new object[]{folder});
        else w=(Window)form.GetConstructor(Priv,null,new[]{typeof(string),typeof(IChatCoordinator)},null).Invoke(new object[]{folder,fake});
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(w.Dispatcher));
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-20000;w.Top=-20000;w.ShowActivated=false;w.ShowInTaskbar=false;w.Show();
        Drain(()=>true,2);
    }
    static void Drain(Func<bool> done,int seconds) {
        var watch=Stopwatch.StartNew();
        do {
            var frame=new DispatcherFrame();
            w.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(()=>frame.Continue=false));
            Dispatcher.PushFrame(frame);if(done())return;Thread.Sleep(20);
        }while(watch.Elapsed<TimeSpan.FromSeconds(seconds));
        throw new Exception("Timeout: "+Get<TextBlock>("storageStatus").Text);
    }
    static void Click(string name){var b=Get<Button>(name);b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,b));Drain(()=>true,2);}
    static void Send(string text){Get<TextBox>("requestInput").Text=text;Click("sendMessage");}
    static void Finish(){Drain(()=>(int)Field("pendingReplyCount")==0,340);}
    static void Attach(string path){Invoke("Add_Attachment_Files",(object)new string[]{path});}
    static void Paste(BitmapSource bitmap) {
        var data=new DataObject(DataFormats.Bitmap,bitmap);
        var e=new DataObjectPastingEventArgs(data,false,DataFormats.Bitmap);
        Get<TextBox>("requestInput").RaiseEvent(e);
        Check(e.CommandCancelled,"image paste intercepted");
    }
    static BitmapSource MakeImage(string path) {
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) {
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,640,230));
            dc.DrawText(new FormattedText("ORCHID-4287",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Arial"),48,Brushes.Black),new Point(24,28));
            dc.DrawText(new FormattedText("KITE-5172",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Arial"),48,Brushes.Blue),new Point(24,130));
        }
        var bitmap=new RenderTargetBitmap(640,230,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);bitmap.Freeze();
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(path))encoder.Save(file);
        return bitmap;
    }
    static string MakePdf(string root) {
        var path=Path.Combine(root,"synthetic-check.pdf");
        var first="BT /F1 18 Tf 60 720 Td (SYNTHETIC TEST DOCUMENT) Tj ET";
        var second="BT /F1 18 Tf 60 720 Td (C3 material code: VIOLET-731.) Tj ET";
        var objects=new[]{
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R 4 0 R] /Count 2 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 5 0 R >> >> /Contents 6 0 R >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 5 0 R >> >> /Contents 7 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Length "+first.Length+" >>\nstream\n"+first+"\nendstream",
            "<< /Length "+second.Length+" >>\nstream\n"+second+"\nendstream"};
        var text=new System.Text.StringBuilder("%PDF-1.4\n");var offsets=new List<int>{0};
        for(var i=0;i<objects.Length;i++){offsets.Add(text.Length);text.Append((i+1)+" 0 obj\n"+objects[i]+"\nendobj\n");}
        var xref=text.Length;text.Append("xref\n0 8\n0000000000 65535 f \n");
        foreach(var offset in offsets.Skip(1))text.Append(offset.ToString("D10")+" 00000 n \n");
        text.Append("trailer\n<< /Size 8 /Root 1 0 R >>\nstartxref\n"+xref+"\n%%EOF\n");
        File.WriteAllText(path,text.ToString(),System.Text.Encoding.ASCII);return path;
    }
    static void Render(string path) {
        w.UpdateLayout();var content=(FrameworkElement)w.Content;
        var bitmap=new RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,PixelFormats.Pbgra32);
        bitmap.Render((Visual)content);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(path))encoder.Save(file);
    }
    static string Reply() {
        var source=Chat().Messages[Chat().Messages.Count-2];var reply=Chat().Messages.Last();
        Check(reply.Role=="assistant" && reply.InReplyTo==source.Id,"reply and correlation");
        Console.WriteLine(reply.Text.Replace("\r"," ").Replace("\n"," "));return reply.Text;
    }
    [MethodImpl(MethodImplOptions.NoInlining)] internal static int Run(string root,string mode) {
        Directory.CreateDirectory(root);folder=Path.Combine(root,"history");Directory.CreateDirectory(folder);
        var pdf=MakePdf(root);
        if(mode=="offline")fake=new CaptureCoordinator();
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Open();
        var image=MakeImage(Path.Combine(root,"test image.png"));
        var note=Path.Combine(root,"ghi chu.txt");File.WriteAllText(note,"Ghi chu: NIMBUS-9342",new System.Text.UTF8Encoding(false));
        Get<TextBox>("requestInput").Text="Bản nháp chưa gửi";
        Paste(image);Attach(note);
        Check(Chat().DraftAttachments.Count==2 && Get<TextBox>("requestInput").Text=="Bản nháp chưa gửi","paste and selection retain draft");
        Check(Get<ScrollViewer>("attachmentPreview").Visibility==Visibility.Visible,"preview visible");
        Check(Chat().DraftAttachments.All(a=>File.Exists(a.FilePath)),"managed copies exist");
        var draftIds=Chat().DraftAttachments.Select(a=>a.Id).ToArray();
        Render(Path.Combine(root,"draft.png"));w.Close();Open();
        Check(Chat().DraftAttachments.Select(a=>a.Id).SequenceEqual(draftIds),"draft attachments survive restart");
        Check(Chat().DraftAttachments.First().Thumbnail!=null,"thumbnail after restart");
        if(mode=="offline") {
            var pastedText=new DataObject(DataFormats.UnicodeText,"văn bản");
            var textEvent=new DataObjectPastingEventArgs(pastedText,false,DataFormats.UnicodeText);
            Get<TextBox>("requestInput").RaiseEvent(textEvent);Check(!textEvent.CommandCancelled,"plain-text paste retained");
            var project=Archive().Projects[0];Invoke("Open_Chat",project,project.PendingChat);
            Check(Chat().DraftAttachments.Count==0,"separate project drafts");
            Invoke("Open_Chat",Archive().Personal,Archive().Personal.PendingChat);
            var button=new Button{DataContext=Chat().DraftAttachments[1]};Invoke("Remove_Attachment",button,new RoutedEventArgs());
            Check(Chat().DraftAttachments.Count==1,"remove attachment");
            Get<TextBox>("requestInput").Text="";Check(Get<Button>("sendMessage").IsEnabled,"attachment-only send enabled");
            Send("");Finish();
            Check(fake.Last.CurrentMessage.Attachments.Count==1 && fake.Last.History.Count==0 && fake.Last.Scope=="personal","request includes attachment");
            Check(Chat().Title.StartsWith("Ảnh dán") && Chat().DraftAttachments.Count==0,"attachment-only title and cleared draft");
            var id=Chat().Id;var source=Chat().Messages[0];
            Send("Ảnh lúc trước");Finish();Check(fake.Last.History[0].Attachments.Count==1,"prior attachments in history");
            var originalFile=source.Attachments[0].FilePath;
            var destination=Path.Combine(root,"relocated");Directory.CreateDirectory(destination);
            Invoke("Switch_History_Folder",destination,false);
            Check(Chat().Id==id && Chat().Messages[0].Attachments[0].FilePath.StartsWith(Path.GetFullPath(destination),StringComparison.OrdinalIgnoreCase),"folder relocation uses new copy");
            File.Delete(originalFile);Check(File.Exists(Chat().Messages[0].Attachments[0].FilePath),"new copy independent of old folder");
            w.Close();Open();Get<ListBox>("chatHistory").SelectedIndex=0;Drain(()=>true,2);
            Check(Chat().Messages[0].Attachments[0].Thumbnail!=null,"relocated image after restart");
            var traversal=JObject.Parse(File.ReadAllText(Path.Combine(destination,"history.json")));
            traversal["Personal"]["Chats"][0]["Messages"][0]["Attachments"][0]["StoredFileName"]="../outside.png";
            var damaged=JsonConvert.DeserializeObject<ChatArchive>(traversal.ToString());
            var store=typeof(ChatArchive).Assembly.GetType("Engineering_Assistant.ChatAttachmentStore");
            var errors=new List<string>();
            var valid=(bool)store.GetMethod("Resolve_Paths",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{damaged,destination,errors});
            Check(!valid && errors.Count==1,"stored path traversal rejected");
            var bad=Path.Combine(root,"bad.exe");File.WriteAllText(bad,"not executable");Attach(bad);
            Check(Chat().DraftAttachments.Count==0 && Get<TextBlock>("storageStatus").Text.Contains("Chưa hỗ trợ"),"unsupported type explicit");
            Click("newPersonalChat");Attach(Path.Combine(root,"test image.png"));
            Check(Chat().DraftAttachments.Count==1 && Chat().DraftAttachments[0].Thumbnail!=null,"file picker image path");
            var drop=new DataObject(DataFormats.FileDrop,new[]{note});var dropEvent=new DataObjectPastingEventArgs(drop,false,DataFormats.FileDrop);
            Get<TextBox>("requestInput").RaiseEvent(dropEvent);
            Check(dropEvent.CommandCancelled && Chat().DraftAttachments.Count==2,"Explorer file paste");
            for(var i=0;i<9;i++)Attach(note);
            Check(Chat().DraftAttachments.Count==10 && Get<TextBlock>("storageStatus").Text.Contains("tối đa 10"),"attachment count limit");
            foreach(var attachment in Chat().DraftAttachments.ToArray())Invoke("Save_Draft_Attachments",null,attachment.Id);
            var large=Path.Combine(root,"oversized.txt");using(var file=File.Create(large))file.SetLength(20L*1024*1024+1);
            Attach(large);Check(Chat().DraftAttachments.Count==0 && Get<TextBlock>("storageStatus").Text.Contains("20 MB"),"file size limit");
            var corrupt=Path.Combine(root,"invalid.png");File.WriteAllText(corrupt,"not a PNG");Attach(corrupt);
            Check(Chat().DraftAttachments.Count==0 && Get<TextBlock>("storageStatus").Text.Contains("Không thể"),"invalid image rejected");
            var tooWide=BitmapSource.Create(8001,1,96,96,PixelFormats.Bgr32,null,new byte[8001*4],8001*4);Paste(tooWide);
            Check(Chat().DraftAttachments.Count==0 && Get<TextBlock>("storageStatus").Text.Contains("8000"),"image dimension limit");
            File.WriteAllText(note,new string('z',24001));Attach(note);
            var read=store.GetMethod("Read_Context",BindingFlags.Static|BindingFlags.NonPublic);
            var data=(JArray)read.Invoke(null,new object[]{Chat().DraftAttachments,new List<ChatAttachment>()});
            Check((bool)data[0]["truncated"] && ((string)data[0]["text"]).Length==24000,"explicit text truncation");
            File.Delete(Chat().DraftAttachments[0].FilePath);
            data=(JArray)read.Invoke(null,new object[]{Chat().DraftAttachments,new List<ChatAttachment>()});
            Check(data[0]["unavailable"]!=null,"missing source explicitly marked");
            project=Archive().Projects[0];Invoke("Open_Chat",project,project.PendingChat);Attach(pdf);Send("PDF trong chat dự án");Finish();
            var docs=(IReadOnlyList<ProjectDocument>)typeof(CoordinatorRequest).GetProperty("Documents",Priv).GetValue(fake.Last,null);
            Check(fake.Last.Scope=="project" && docs.Count==1 && docs[0].Name=="synthetic-check.pdf","project attachment delivery");
            Invoke("Open_Chat",Space(),Space().PendingChat);Send("chat khác");Finish();
            docs=(IReadOnlyList<ProjectDocument>)typeof(CoordinatorRequest).GetProperty("Documents",Priv).GetValue(fake.Last,null);
            Check(docs.Count==0,"chat attachment not shared across project chats");
            Console.WriteLine("PASS paste, previews, draft persistence, remove, attachment-only send, history isolation, relocation, traversal and unsupported file.");
            Console.WriteLine("PASS file/image bounds, image upload, Explorer paste, text truncation, missing files and project chat isolation.");
        } else {
            if(mode=="Claude")Get<ComboBox>("aiProvider").SelectedIndex=1;
            Get<ComboBox>("aiModel").SelectedItem=mode=="Claude"?"haiku":"gpt-6.2-sol";
            Send("Đọc dòng trên cùng của ảnh đính kèm và mã ghi chú trong tệp văn bản. Chỉ trả lời đúng hai mã đó, không đọc dòng dưới của ảnh.");
            var chatId=Chat().Id;Click("newPersonalChat");Finish();Check(Chat().Messages.Count==0,"completion remains in original chat");
            var saved=Archive().Personal.Chats.Single(c=>c.Id==chatId);Invoke("Open_Chat",Archive().Personal,saved);
            var text=Reply();Check(text.Contains("ORCHID-4287") && text.Contains("NIMBUS-9342"),"real image and text bytes");
            Console.WriteLine("PASS "+mode+" image plus text file.");
            w.Close();Open();Get<ListBox>("chatHistory").SelectedIndex=0;Drain(()=>true,2);
            Send("Bây giờ chỉ đọc dòng chữ màu xanh phía dưới trong ảnh tôi đã gửi ở lượt đầu.");Finish();
            Check(Reply().Contains("KITE-5172"),"image from history reread after restart");
            Console.WriteLine("PASS "+mode+" historical image after reopen.");
            Click("newPersonalChat");Attach(pdf);
            Send("Đọc PDF đính kèm. Mã vật liệu của C3 là gì? Trích nguyên văn và số trang.");Finish();
            text=Reply();Check(text.Contains("VIOLET-731") && text.Contains("Trang 2"),"personal PDF with verified evidence");
            Check(Chat().Messages[0].Progress.Any(p=>p.WorkOrder!=null && p.WorkOrder.ProjectId==null),"personal PDF scope");
            Render(Path.Combine(root,"sent.png"));
            Console.WriteLine("PASS "+mode+" personal PDF dispatch and verified page.");
        }
        w.Close();app.Shutdown();return 0;
    }
}
