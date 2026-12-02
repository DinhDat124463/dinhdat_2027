using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using kcs_rcb_core;
using S = kcs_rcb_core.clsSYS_VAR;

internal static class RenderJoinLegend
{
    [STAThread]
    private static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs request)
        {
            string filename = Path.Combine(args[1], new AssemblyName(request.Name).Name + ".dll");
            if (File.Exists(filename)) return Assembly.LoadFrom(filename);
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
        var settings = new S.cSTR_Config_Settings();
        settings.Set_Default();
        S.SYS_Config_Settings = settings;
        var seed = new S.cSTR_Beam
        {
            id = 1,
            Name = "D1",
            Quantity = 1,
            Model = clsRCB_Project.Create_Default_Model(settings)
        };
        var view = new vRCB_BeamDesigner(seed, 1, settings);
        var legend = (Border)view.FindName("selectionLegend");
        legend.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        int width = (int)Math.Ceiling(legend.DesiredSize.Width);
        int height = (int)Math.Ceiling(legend.DesiredSize.Height);
        legend.Arrange(new Rect(0, 0, width, height));
        legend.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(legend);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        string filename = Path.Combine(folder, "chu-giai-noi-thep.png");
        using (var stream = File.Create(filename)) encoder.Save(stream);
        Console.WriteLine(filename);
        Console.WriteLine("Legend size " + width + " x " + height);
        application.Shutdown();
    }
}