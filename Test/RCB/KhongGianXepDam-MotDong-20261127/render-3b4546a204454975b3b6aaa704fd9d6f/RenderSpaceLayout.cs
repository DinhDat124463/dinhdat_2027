using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using kcs_rcb_app;
using Settings = kcs_rcb_core.clsRCB_SplitData.SplitSettings;

internal static class RenderSpaceLayout
{
    [STAThread]
    private static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs request)
        {
            string name = new AssemblyName(request.Name).Name;
            foreach (string extension in new[] { ".dll", ".exe" })
            {
                string file = Path.Combine(args[1], name + extension);
                if (File.Exists(file)) return Assembly.LoadFrom(file);
            }
            return null;
        };
        try
        {
            Render(args[0]);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Render(string folder)
    {
        var application = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        kcs_common.clsKCS_Config.KCS_Config_Default();
        var settings = new Settings { B = 7425, H = 5250, Scale = 25 };
        var view = new vRCB_SplitSettings(settings, 25, null);
        var group = (GroupBox)view.FindName("grpDrawingSpace");
        group.Measure(new Size(770, double.PositiveInfinity));
        int height = (int)Math.Ceiling(group.DesiredSize.Height);
        group.Arrange(new Rect(0, 0, 770, height));
        group.UpdateLayout();
        var bitmap = new RenderTargetBitmap(770, height, 96, 96, PixelFormats.Pbgra32);
        var white = new DrawingVisual();
        using (var drawing = white.RenderOpen())
            drawing.DrawRectangle(Brushes.White, null, new Rect(0, 0, 770, height));
        bitmap.Render(white);
        bitmap.Render(group);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        string filename = Path.Combine(folder, "khong-gian-xep-dam.png");
        using (var stream = File.Create(filename)) encoder.Save(stream);
        foreach (string name in new[] { "txtFrameScale", "txtB", "txtH" })
        {
            var input = (TextBox)view.FindName(name);
            var bounds = input.TransformToAncestor(group).TransformBounds(new Rect(input.RenderSize));
            Console.WriteLine(name + " " + input.Text + " " + bounds);
        }
        Console.WriteLine(filename);
        application.Shutdown();
    }
}