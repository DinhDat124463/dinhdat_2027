using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using kcs_rcb_core;
using Newtonsoft.Json;
using S = kcs_rcb_core.clsSYS_VAR;
using SupportType = kcs_common.clsSYS_TYPE.ENUM_BeamSupportType;

internal static class BeamAlignmentChecks
{
    private static int checks;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
        Console.WriteLine("PASS " + message);
    }

    private static string Json(object value)
    {
        return JsonConvert.SerializeObject(value);
    }

    private static void Click(ucRCB_GeometryEditor editor, string name)
    {
        ((Button)editor.FindName(name)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    private static void SaveEditorRow(ucRCB_GeometryEditor editor, string folder)
    {
        var input = (TextBox)editor.FindName("txtBeamDx");
        var fieldGrid = (FrameworkElement)((FrameworkElement)input.Parent).Parent;
        fieldGrid.Measure(new Size(360, double.PositiveInfinity));
        int height = (int)Math.Ceiling(fieldGrid.DesiredSize.Height);
        fieldGrid.Arrange(new Rect(0, 0, 360, height));
        fieldGrid.UpdateLayout();
        var bitmap = new RenderTargetBitmap(360, height, 96, 96, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var drawing = background.RenderOpen())
            drawing.DrawRectangle(Brushes.White, null, new Rect(0, 0, 360, height));
        bitmap.Render(background);
        bitmap.Render(fieldGrid);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = File.Create(Path.Combine(folder, "can-dx-theo-goi-dau.png")))
            encoder.Save(stream);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var application = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            kcs_common.clsKCS_Config.KCS_Config_Default();
            var settings = new S.cSTR_Config_Settings();
            settings.Set_Default();
            S.SYS_Config_Settings = settings;
            var model = clsRCB_Project.Create_Default_Model(settings);
            model.List_Support[0].section.H = 400;
            model.List_Support[1].section.H = 600;
            model.List_Support[2].section.H = 1000;
            var source = Json(model);
            var editor = new ucRCB_GeometryEditor();
            editor.BindBeam(model);
            editor.ShowBeam(0);
            var input = (TextBox)editor.FindName("txtBeamDx");
            S.cSTR_RCB_GeometryChange request = null;
            int requestCount = 0;
            editor.ApplyRequested += change => { request = change; requestCount++; };
            var errors = new List<string>();
            editor.ValidationFailed += messages => { errors = messages; };
            var buttons = new[] { "btnBeamAlignLeft", "btnBeamAlignCenter", "btnBeamAlignRight" };
            var expected = new decimal[] { 200, 150, 100 };
            for (int index = 0; index < buttons.Length; index++)
            {
                Click(editor, buttons[index]);
                Check(request != null && request.Section.Dx == expected[index],
                    buttons[index] + " computes Dx=" + expected[index] + " using first support H400");
                Check(request.Index == 0 && input.Text == expected[index].ToString(CultureInfo.InvariantCulture),
                    "The textbox and request identify the selected span");
                var singleSpan = typeof(S.cSTR_RCB_GeometryChange).GetProperty("ApplyToSelectedSpanOnly",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Check((bool)singleSpan.GetValue(request, null),
                    "Alignment uses the existing selected-span-only edit path");
                var messages = new List<string> { "stale" };
                S.cSTR_RCB_INFO updated = null;
                Check(clsRCB_EditService.Try_Update_Geometry_Ex_Create_Candidate(model, request,
                    ref updated, ref messages) && !messages.Contains("stale"),
                    "The standard geometry edit service accepts the alignment request");
                Check(updated.List_Beam[0].Section.Dx == expected[index] &&
                    updated.List_Beam.Skip(1).All(span => span.Section.Dx == 150),
                    "Only the selected span receives the new Dx");
                Check(Json(model) == source, "Alignment preserves the source beam before acceptance");
            }

            editor.ShowBeam(1);
            Click(editor, "btnBeamAlignLeft");
            Check(request.Index == 1 && request.Section.Dx == 300,
                "The next span references its own first support H600, ignoring the other support H1000");
            Click(editor, "btnBeamAlignRight");
            Check(request.Section.Dx == 0, "Right alignment uses B300 minus half of the first support H600");

            editor.ShowBeam(0);
            ((TextBox)editor.FindName("txtBeamB")).Text = "350";
            Click(editor, "btnBeamAlignRight");
            Check(request.Section.B == 350 && request.Section.Dx == 150,
                "Alignment reads the current width being edited");
            editor.BindBeam(model);
            editor.ShowBeam(0);

            var wide = clsRCB_Project.Create_Default_Model(settings);
            editor.BindBeam(wide);
            editor.ShowBeam(0);
            foreach (string name in new[] { "btnBeamAlignLeft", "btnBeamAlignRight" })
            {
                Click(editor, name);
                decimal dx = name == "btnBeamAlignLeft" ? 450 : -150;
                Check(request.Section.Dx == dx,
                    "A wide support yields the correct unclamped offset " + dx);
                var messages = new List<string>();
                S.cSTR_RCB_INFO updated = null;
                Check(clsRCB_EditService.Try_Update_Geometry_Ex_Create_Candidate(wide, request,
                    ref updated, ref messages), "The normal edit path accepts an axis outside the beam");
                S.cSTR_RCB_RenderResult rendered = null;
                Check(clsFunc_RCB.Try_Render_Beam(updated, settings, new cSTR_RBS_NoteSettingsFile(),
                    ref rendered, ref messages, null), "The public native renderer accepts Dx=" + dx + " " + string.Join(" ", messages));
                Check(rendered.RenderedModel.List_Beam[0].Section.Dx == dx,
                    "Rendered model preserves the selected edge alignment");
                var reopened = JsonConvert.DeserializeObject<S.cSTR_RCB_INFO>(Json(updated));
                Check(reopened.List_Beam[0].Section.Dx == dx,
                    "The alignment offset survives model persistence");
            }

            var noPlanWidth = clsRCB_Project.Create_Default_Model(settings);
            noPlanWidth.List_Support[0].type = SupportType.BEAM;
            editor.BindBeam(noPlanWidth);
            editor.ShowBeam(0);
            int before = requestCount;
            Click(editor, "btnBeamAlignLeft");
            Check(requestCount == before && errors.Count > 0 && input.Text == "150",
                "A support with no transverse plan width reports an error without applying an incorrect vertical dimension");
            Click(editor, "btnBeamAlignCenter");
            Check(requestCount == before + 1 && request.Section.Dx == 150,
                "Center alignment remains available on the shared axis");

            editor.BindBeam(model);
            editor.ShowBeam(0);
            ((TextBox)editor.FindName("txtBeamB")).Text = "0";
            before = requestCount;
            Click(editor, "btnBeamAlignRight");
            Check(requestCount == before && errors.Count > 0,
                "An invalid beam width is rejected without a geometry request");
            editor.BindBeam(model);
            editor.ShowBeam(0);
            Click(editor, "btnBeamAlignLeft");
            SaveEditorRow(editor, args[0]);
            Console.WriteLine("PASS " + checks + " focused checks.");
            Console.WriteLine(args[0]);
            application.Shutdown();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}