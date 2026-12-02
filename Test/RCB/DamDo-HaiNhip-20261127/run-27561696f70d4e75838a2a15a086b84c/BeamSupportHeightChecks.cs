using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using kcs_rcb_core;
using Newtonsoft.Json;
using S = kcs_rcb_core.clsSYS_VAR;
using SupportType = kcs_common.clsSYS_TYPE.ENUM_BeamSupportType;

internal static class BeamSupportHeightChecks
{
    private static int checks;

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        checks++;
        Console.WriteLine("PASS " + message);
    }

    private static S.cSTR_RCB_INFO Model(S.cSTR_Config_Settings settings)
    {
        var model = clsRCB_Project.Create_Default_Model(settings);
        var heights = new decimal[] { 500, 700, 1200, 450 };
        for (int index = 0; index < heights.Length; index++)
            model.List_Beam[index].Section.H = heights[index];
        return model;
    }

    private static string Json(object value)
    {
        return JsonConvert.SerializeObject(value);
    }

    [STAThread]
    public static int Main()
    {
        try
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var settings = new S.cSTR_Config_Settings();
            settings.Set_Default();
            S.SYS_Config_Settings = settings;
            var model = Model(settings);
            for (int index = 0; index < model.List_Support.Count; index++)
            {
                model.List_Support[index].type = SupportType.BEAM;
                model.List_Support[index].section.H = 999;
                model.List_Support[index].section.Dy = 35;
            }
            model.List_Support[2].type = SupportType.COLUMN;
            model.List_Support[2].section.H = 1900;
            model.List_Support[4].type = SupportType.CONSOLE;
            clsFunc_RCB.Normalize_Input(model);
            var expected = new decimal[] { 500, 700, 1900, 1200, 450 };
            for (int index = 0; index < expected.Length; index++)
            {
                Check(model.List_Support[index].section.H == expected[index],
                    "Normalized support " + index + " uses its adjacent span height rule");
                Check(model.List_Support[index].section.B == 300 &&
                    model.List_Support[index].section.Dx == 150 &&
                    model.List_Support[index].section.Dy == 35,
                    "Height synchronization preserves support B, Dx, and Dy");
            }
            Check(model.List_Support[1].section.H != 1200,
                "A taller nonadjacent span does not control the support");
            var loaded = JsonConvert.DeserializeObject<S.cSTR_RCB_INFO>(Json(model));
            loaded.List_Support[1].section.H = 900;
            clsFunc_RCB.Normalize_Input(loaded);
            Check(loaded.List_Support[1].section.H == 700,
                "A saved stale support height is recalculated when normalizing the model");
            var invalid = JsonConvert.DeserializeObject<S.cSTR_RCB_INFO>(Json(model));
            invalid.List_Beam[0].Section.H = 0;
            Check(!clsFunc_RCB.Validate_Input(invalid).IsValid,
                "Invalid adjoining span data is reported instead of supplying a manual support height");

            var original = Model(settings);
            string originalJson = Json(original);
            var editor = new ucRCB_GeometryEditor();
            editor.BindBeam(original);
            editor.SelectSupport(1);
            var supportType = (ComboBox)editor.FindName("cbbSupportType");
            var supportHeight = (TextBox)editor.FindName("txtSupportH");
            S.cSTR_RCB_GeometryChange requested = null;
            editor.ApplyRequested += change => requested = change;
            supportType.SelectedValue = SupportType.BEAM;
            Check(supportHeight.IsReadOnly && supportHeight.Text == "700",
                "Selecting Beam support immediately shows automatic H=700 for adjacent H500/H700");
            Check(requested != null && requested.SupportType == SupportType.BEAM &&
                requested.Section.H == 700,
                "The normal selection event submits the calculated support height");
            Check(Json(original) == originalJson,
                "Selecting the type creates a request while preserving the source model");

            var messages = new List<string> { "stale" };
            S.cSTR_RCB_INFO selected = null;
            Check(clsRCB_EditService.Try_Update_Geometry_Ex_Create_Candidate(
                original, requested, ref selected, ref messages) && !messages.Contains("stale"),
                "The geometry candidate accepts the support selection through the existing edit service");
            Check(selected.List_Support[1].section.H == 700 && Json(original) == originalJson,
                "The accepted candidate uses H700 and source remains intact");

            var changedSection = JsonConvert.DeserializeObject<S.cSTR_RCB_Section_Info>(
                Json(selected.List_Beam[0].Section));
            changedSection.H = 800;
            var changeSpan = new S.cSTR_RCB_GeometryChange
            {
                Target = S.ENUM_RCB_GeometryTarget.Beam,
                Index = 0,
                Section = changedSection,
                BeamType = selected.List_Beam[0].Type_Beam,

            };
            S.cSTR_RCB_INFO changed = null;
            string selectedJson = Json(selected);
            Check(clsRCB_EditService.Try_Update_Geometry_Ex_Create_Candidate(
                selected, changeSpan, ref changed, ref messages),
                "Changing adjoining span H uses the normal geometry edit path");
            Check(changed.List_Support[1].section.H == 800 && Json(selected) == selectedJson,
                "Increasing one adjoining span updates the support and preserves the prior candidate");
            editor.BindBeam(changed);
            editor.SelectSupport(1);
            Check(supportHeight.Text == "800" && supportHeight.IsReadOnly,
                "Rebinding after a span edit refreshes the displayed automatic height");

            changedSection.H = 400;
            S.cSTR_RCB_INFO decreased = null;
            Check(clsRCB_EditService.Try_Update_Geometry_Ex_Create_Candidate(
                changed, changeSpan, ref decreased, ref messages) &&
                decreased.List_Support[1].section.H == 700,
                "Decreasing the edited span selects the other adjoining span's H700");
            supportType.SelectedValue = SupportType.COLUMN;
            Check(!supportHeight.IsReadOnly, "Column support keeps its editable height");

            var flat = clsRCB_Project.Create_Default_Model(settings);
            flat.List_Support[1].type = SupportType.BEAM;
            flat.List_Support[1].section.H = 900;
            string flatJson = Json(flat);
            S.cSTR_RCB_RenderResult rendered = null;
            Check(clsFunc_RCB.Try_Render_Beam(flat, settings, new cSTR_RBS_NoteSettingsFile(),
                ref rendered, ref messages, null), "The public native renderer accepts the updated support rule");
            var supportRegion = rendered.SupportRegions[1];
            decimal renderedHeight = supportRegion.Max(point => point.Y) - supportRegion.Min(point => point.Y);
            Check(renderedHeight == 500,
                "The actual rendered support is H500 for two H500 spans, replacing the stale H900");
            Check(Json(flat) == flatJson,
                "Native rendering derives the support on its copy and preserves the source beam");
            Check(rendered.RenderedModel.List_Support[1].section.H == 500,
                "The rendered model and native support region share H500");
            var reloaded = JsonConvert.DeserializeObject<S.cSTR_RCB_INFO>(Json(rendered.RenderedModel));
            clsFunc_RCB.Normalize_Input(reloaded);
            Check(reloaded.List_Support[1].section.H == 500,
                "The calculated height survives saving and reopening the model");

            flat.List_Beam[1].Section.H = 700;
            Check(clsFunc_RCB.Try_Render_Beam(flat, settings, new cSTR_RBS_NoteSettingsFile(),
                ref rendered, ref messages, null), "Native rendering handles unequal adjoining heights");
            supportRegion = rendered.SupportRegions[1];
            renderedHeight = supportRegion.Max(point => point.Y) - supportRegion.Min(point => point.Y);
            Check(renderedHeight == 700, "Native support geometry uses max(H500,H700)=H700");
            application.Shutdown();
            Console.WriteLine("PASS " + checks + " focused checks.");
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}