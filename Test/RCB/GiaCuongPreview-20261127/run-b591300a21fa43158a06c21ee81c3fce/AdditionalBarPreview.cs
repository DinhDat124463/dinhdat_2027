using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using kcs_rcb_core;
using Newtonsoft.Json;
using Settings = kcs_rcb_core.clsSYS_VAR.cSTR_Config_Settings;

internal static class AdditionalBarPreview
{
    private static int checks;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }

    private static List<Line> Layer(Canvas canvas, int layer)
    {
        double y = 56 + layer * 32;
        return canvas.Children.OfType<Line>()
            .Where(line => line.Y1 == y && line.Y2 == y && line.StrokeThickness == 2)
            .OrderBy(line => line.X1).ToList();
    }

    private static string Geometry(Canvas canvas, int layer)
    {
        return string.Join("|", Layer(canvas, layer).Select(line =>
            line.X1.ToString("R", CultureInfo.InvariantCulture) + "," +
            line.X2.ToString("R", CultureInfo.InvariantCulture)));
    }

    private static string Geometry(Canvas canvas)
    {
        return string.Join(";", Enumerable.Range(0, 3).Select(layer => Geometry(canvas, layer)));
    }

    private static void Save(FrameworkElement element, string filename, int width, int height)
    {
        element.Measure(new Size(width, height));
        element.Arrange(new Rect(0, 0, width, height));
        element.UpdateLayout();
        var background = new DrawingVisual();
        using (var drawing = background.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
        }
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(background);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(filename)) encoder.Save(stream);
    }

    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var settings = new Settings();
            settings.Set_Default();
            settings.MainTop = 7;
            settings.MainTop_2 = 8;
            settings.MainTop_3 = 9;
            settings.MainBottom = 5;
            settings.MainBottom_2 = 4;
            settings.MainBottom_3 = 3;
            var source = JsonConvert.SerializeObject(settings);
            var view = new vRCB_AnchorSettings(settings, null, 1);
            var page = (Grid)view.FindName("tabAdditionalBarLength");
            var support = (Canvas)view.FindName("canvasSupportBarLengthPreview");
            var span = (Canvas)view.FindName("canvasSpanBarLengthPreview");
            Check(page.Visibility == Visibility.Visible, "The normal additional-length tab opens");
            Check(Enumerable.Range(0, 3).All(layer => Layer(support, layer).Count == 2 &&
                Layer(span, layer).Count == 1), "Each illustration loads all three layers");
            Save(page, System.IO.Path.Combine(args[0], "gia-cuong-preview.png"), 850, 480);

            var groups = new[] {
                new[] { "txtMainTopDivisor", "txtMainTopDivisor2", "txtMainTopDivisor3" },
                new[] { "txtMainBottomDivisor", "txtMainBottomDivisor2", "txtMainBottomDivisor3" }
            };
            var canvases = new[] { support, span };
            for (int group = 0; group < groups.Length; group++)
            {
                for (int layer = 0; layer < 3; layer++)
                {
                    var canvas = canvases[group];
                    var other = canvases[1 - group];
                    var before = Enumerable.Range(0, 3).Select(index => Geometry(canvas, index)).ToArray();
                    var otherBefore = Geometry(other);
                    var input = (TextBox)view.FindName(groups[group][layer]);
                    string original = input.Text;
                    int divisor = 11 + layer;
                    input.Text = divisor.ToString(CultureInfo.InvariantCulture);
                    var lines = Layer(canvas, layer);
                    double distance = 320.0 / divisor;
                    Check(lines.Count == (group == 0 ? 2 : 1), "The edited layer retains its correct bar type");
                    if (group == 0)
                    {
                        Check(Math.Abs(lines[0].X2 - (40 + distance)) < 0.0001 &&
                            Math.Abs(lines[1].X1 - (360 - distance)) < 0.0001,
                            "The support layer changes both projections immediately");
                    }
                    else
                    {
                        Check(Math.Abs(lines[0].X1 - (40 + distance)) < 0.0001 &&
                            Math.Abs(lines[0].X2 - (360 - distance)) < 0.0001,
                            "The span layer changes both cutoffs immediately");
                    }
                    Check(Enumerable.Range(0, 3).Where(index => index != layer)
                        .All(index => Geometry(canvas, index) == before[index]),
                        "Editing one layer keeps the other two layer geometries");
                    Check(Geometry(other) == otherBefore, "Editing one group keeps the other illustration");
                    input.Text = "";
                    Check(Layer(canvas, layer).Count == 0 &&
                        Enumerable.Range(0, 3).Where(index => index != layer)
                            .All(index => Geometry(canvas, index) == before[index]),
                        "A temporarily empty value clears only its layer");
                    input.Text = original;
                }
            }
            Check(JsonConvert.SerializeObject(settings) == source, "Typing previews keeps source settings intact");
            ((TextBox)view.FindName("txtMainTopDivisor2")).Text = "4";
            ((TextBox)view.FindName("txtMainBottomDivisor3")).Text = "6";
            Save(page, System.IO.Path.Combine(args[0], "gia-cuong-lop-2-va-3.png"), 850, 480);
            ((TextBox)view.FindName("txtMainBottomDivisor")).Text = "1";
            Check(Layer(span, 0).Count == 0, "A short middle segment never produces an inverted bar");
            Check(support.Children.OfType<Line>().Concat(span.Children.OfType<Line>())
                .All(line => !double.IsNaN(line.X1) && !double.IsNaN(line.X2) &&
                    line.X1 >= 0 && line.X1 <= 400 && line.X2 >= 0 && line.X2 <= 400),
                "All illustration coordinates stay finite and inside the canvas");
            application.Shutdown();
            Console.WriteLine("PASS " + checks + " checks for six independent layer inputs, invalid input, and source preservation.");
            Console.WriteLine(args[0]);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}