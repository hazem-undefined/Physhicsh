using ImGuiNET;
using NativeFileDialogSharp;
using Physhicsh.Common;
using Physhicsh.Config;
using Physhicsh.Extensions;
using Physhicsh.Physics.Spawning;
using Physhicsh.Utils;
using Raylib_cs;
using System;
using System.Collections.Generic;
using System.IO;

namespace Physhicsh.UI.ImGuiWindows;

public sealed class SettingsWindow(CoreContext core, SceneIO scenes, UiContext img)
    : UiWindow(WindowId.Settings, "Settings")
{
    // Cached so we don't query monitors / allocate arrays every frame.
    private string[]? _resolutionLabels;
    private List<(int Width, int Height)> _resolutions = [];
    private int _selectedResolution;
    private UiContext _img = img;

    protected override void DrawContents()
    {
        SystemConfig cfg = SystemConfig.Instance;

        DrawToolbar();

        Section("Scene", DrawScene);
        Section("Spawn", DrawSpawn);
        Section("Graphics", () => DrawGraphics(cfg.Graphics));
        Section("Controls", () => DrawControls(cfg.Controls));
        Section("Limits", () => DrawLimits(cfg.Limits));

        DrawDangerZone();

        if (TooltipButton("Restore default",
             "Reset every setting back to its factory default.\nDoes not save automatically — press Save Config afterwards to keep it."))
        {
            _img.Confirm.Ask("Restore default",
                "Reset every setting to its factory default?\nYou still need to press Save Config to keep it.",
                onYes: () =>
                {
                    SystemConfig.RestoreToDefault();
                    _resolutionLabels = null;
                });
        }
    }

    // ---------- Top bar ----------

    private void DrawToolbar()
    {
        ImGui.TextDisabled("(?)");
        ImGuiUtils.Tooltip("Ctrl + Left Click a slider to type an exact value.");

        if (TooltipButton("Save Config",
            "Write all current settings to the config file on disk.\nRun this before closing or your changes will be lost."))
        {
            SystemConfig.SerializeSystemConfig(SystemConfig.CONFIG_FILE_PATH, SystemConfig.Instance);
        }

        ImGui.SameLine();

        if (TooltipButton("Reload Config",
            "Discard unsaved changes and reload settings from the config file."))
        {
            SystemConfig.Reload();
            _resolutionLabels = null;
        }
    }

    // ---------- Scene ----------

    private void DrawScene()
    {
        if (TooltipButton("Save Scene", "Export the current scene to a .psf file.")
            && PickScenePath(save: true) is { } savePath)
        {
            scenes.SaveScene(savePath);
        }

        ImGui.SameLine();

        if (TooltipButton("Select Scene", "Load a .psf scene file. This replaces everything currently in the scene.")
            && PickScenePath(save: false) is { } loadPath)
        {
            scenes.LoadScene(loadPath);
        }

        ImGui.SameLine();
        ImGui.TextColored(Color.Green.ToVector4(), $"{scenes.SettingsImportExportMsg}");

        ImGuiUtils.DrawColorEdit3("Background Color", core.SceneSettings.CurrentBgColor.ToSysVector3(),
            x => core.SceneSettings.CurrentBgColor = x.ToColor(),
            "The backdrop color drawn behind all physics objects.");

        ImGuiUtils.DrawSliderInt("Gravity scale", (int)core.SceneSettings.GravityScale,
            -SystemConfig.Instance.Limits.GravityScaleLimit, SystemConfig.Instance.Limits.GravityScaleLimit,
            x =>
            {
                core.SceneSettings.GravityScale = x;
                core.World.CurrentWorld.Gravity = new(0, -9.81f * core.SceneSettings.GravityScale);
            },
            "Global gravity multiplier. 0 = zero-G, 1 = normal, negative values flip gravity.\nHow far you can push the slider is set by Limits → Gravity Scale Limit.");

        GraphicsConfig graphics = SystemConfig.Instance.Graphics;

        ImGuiUtils.DrawCheckbox("GAY", graphics.Gay, x => graphics.Gay = x, "R A I N B O W.");

        if (graphics.Gay)
        {
            ImGuiUtils.DrawSliderFloat("Gay every ms", graphics.GaySpeed, 0.81f, 0.3f, v => graphics.GaySpeed = v);
        }
    }

    /// <summary>Opens a save/open dialog (leaving fullscreen first). Returns null if cancelled.</summary>
    private static string? PickScenePath(bool save)
    {
        bool wasFullscreen = SystemConfig.Instance.Graphics.Fullscreen;
        if (wasFullscreen) Raylib.ToggleFullscreen();

        try
        {
            string folder = Path.Combine(AppContext.BaseDirectory, SystemConfig.Instance.Paths.ScenesPath);
            DialogResult result = save ? Dialog.FileSave("psf", folder) : Dialog.FileOpen("psf", folder);
            return result.Path;
        }
        finally
        {
            if (wasFullscreen) Raylib.ToggleFullscreen();
        }
    }

    // ---------- Spawn ----------

    private static void DrawSpawn()
    {
        SysVec2 circleLimit = SystemConfig.Instance.Limits.CircleSpawnRadiusLimit;
        SysVec2 rectLimit = SystemConfig.Instance.Limits.RectangleSpawnSizeLimit;

        ImGuiUtils.DrawSliderFloat2("Circle radius", SpawnRules.Instance.CirclesRadius, circleLimit.X, circleLimit.Y,
            x => SpawnRules.Instance.CirclesRadius = x,
            "Radius (world units) of newly spawned circles.\nThe min/max of this slider is controlled by Limits → Circle Spawn Radius Limit.");

        ImGuiUtils.DrawSliderFloat2("Rectangles size", SpawnRules.Instance.RectSize, rectLimit.X, rectLimit.Y,
            x => SpawnRules.Instance.RectSize = x,
            "Width (X) and height (Y) of newly spawned rectangles, in world units.\nThe slider range is controlled by Limits → Rectangle Spawn Size Limit.");

        ImGuiUtils.DrawCheckbox("Random Colors", SpawnRules.Instance.UseRandomColors,
            x => SpawnRules.Instance.UseRandomColors = x,
            "Give each spawned object a random color instead of using the fixed Spawn Color below.");

        if (!SpawnRules.Instance.UseRandomColors)
        {
            ImGuiUtils.DrawColorEdit3("Spawn Color", SpawnRules.Instance.SpawnColor.ToSysVector3(),
                x => SpawnRules.Instance.SpawnColor = x.ToAetherVector3().ToColor(),
                "The color applied to every newly spawned object when Random Colors is disabled.");
        }
    }

    // ---------- Graphics ----------

    private void DrawGraphics(GraphicsConfig g)
    {
        EnsureResolutionsLoaded(g);

        if (_resolutionLabels!.Length > 0
            && ImGui.Combo("Resolution", ref _selectedResolution, _resolutionLabels, _resolutionLabels.Length))
        {
            (int w, int h) = _resolutions[_selectedResolution];
            g.SetResolution(w, h);
        }

        ImGuiUtils.DrawCheckbox("Fullscreen", g.Fullscreen, v => g.Fullscreen = v);
        ImGuiUtils.DrawCheckbox("Use Vsync", g.UseVsync, v => g.UseVsync = v);
        ImGuiUtils.DrawSliderInt("Max FPS", g.MaxFPS, 30, 360, v => g.MaxFPS = v, "Only effective when Vsync is off.");
        ImGuiUtils.DrawSliderFloat("Pixels Per Meter", g.PPM, 8f, 128f, v => g.PPM = v);

        ImGuiUtils.DrawCheckbox("Show Outline", g.ShowOutline, v => g.ShowOutline = v,
            "Draw an outline around each physics object.");

        if (g.ShowOutline)
        {
            ImGuiUtils.DrawColorEdit3("Outline Color", g.OutLineColor.ToSysVector3(), x => g.OutLineColor = x.ToColor());
        }

        ImGuiUtils.DrawCheckbox("Show Dragline", g.ShowDragLine, v => g.ShowDragLine = v,
            "Draw a line between the cursor and the object you're dragging.");

        if (g.ShowDragLine) // was checking ShowOutline before
        {
            ImGuiUtils.DrawColorEdit3("Dragline Color", g.DragLineColor.ToSysVector3(), x => g.DragLineColor = x.ToColor());
        }
    }

    private void EnsureResolutionsLoaded(GraphicsConfig g)
    {
        if (_resolutionLabels is not null) return;

        _resolutionLabels = Display.GetAvailableResolutionsStrings();
        _resolutions = Display.GetAvailableResolutions();

        int current = _resolutions.FindIndex(r => r.Width == g.ScreenWidth && r.Height == g.ScreenHeight);
        _selectedResolution = Math.Max(current, 0);
    }

    // ---------- Controls ----------

    private static void DrawControls(ControlsConfig ctl)
    {
        ImGuiUtils.DrawCheckbox("Auto Select Spawned Object", ctl.AutoSelectSpawnedObject, v => ctl.AutoSelectSpawnedObject = v,
            "Automatically select a newly spawned object so you can grab or edit it right away.");

        ImGuiUtils.DrawCheckbox("Selects On Hover", ctl.SelectOnHover, v => ctl.SelectOnHover = v,
            "Select objects just by moving the mouse over them, without clicking.");

        ImGuiUtils.DrawSliderFloat("Rotation Speed", ctl.RotationSpeed, 0f, 50f, v => ctl.RotationSpeed = v,
            "How fast objects rotate when you apply rotation input.");

        ImGuiUtils.DrawSliderFloat("Kinematic Stiffness", ctl.KinematicStiffness, 0f, 100f, v => ctl.KinematicStiffness = v);

        ImGuiUtils.DrawSliderFloat("Joint Max Force / kg", ctl.JointMaxForcePerKg, 0f, 5000f, v => ctl.JointMaxForcePerKg = v,
            "Maximum force the drag joint can apply per kilogram of object mass.\nHigher = heavier objects get pulled more firmly; lower = springier, easier to break.");

        ImGuiUtils.DrawSliderFloat("Max Pull", ctl.MaxPull, 0f, 100f, v => ctl.MaxPull = v,
            "Maximum distance the cursor can pull an object before the joint starts to stretch or snap.");

        ImGuiUtils.DrawSliderFloat("Max Speed", ctl.MaxSpeed, 0f, 200f, v => ctl.MaxSpeed = v,
            "Speed cap applied to objects while being dragged.");

        ImGuiUtils.DrawSliderFloat("Mass Addition On Pick", ctl.MassAdditionOnPick, 0f, 500f, v => ctl.MassAdditionOnPick = v,
            "Extra virtual mass added to an object while you're dragging it.");

        ImGuiUtils.DrawSliderFloat("Joint Frequency", ctl.JointFrequency, 0f, 50f, v => ctl.JointFrequency = v,
            "Spring oscillation frequency of the drag joint.\nHigher = stiffer, springier response; lower = floaty, softer feel.");
    }

    // ---------- Limits ----------

    private static void DrawLimits(LimitsConfig l)
    {
        ImGui.Text("Controls the limits of the sliders (eg. Gravity scale).");
        ImGui.Spacing();

        ImGuiUtils.DrawSliderFloat2("Circle Spawn Radius Limit", l.CircleSpawnRadiusLimit, 0f, 10000f, v => l.CircleSpawnRadiusLimit = v,
            "Min/max radius allowed for circle spawning.\nConstrains the 'Circle radius' slider in the Spawn section.");

        ImGuiUtils.DrawSliderFloat2("Rectangle Spawn Size Limit", l.RectangleSpawnSizeLimit, 0f, 10000f, v => l.RectangleSpawnSizeLimit = v,
            "Min/max width and height allowed for rectangle spawning.\nConstrains the 'Rectangles size' slider in the Spawn section.");

        ImGuiUtils.DrawSliderFloat2("Bounds Limit", l.BoundsLimit, 10f, 50000f, v => l.BoundsLimit = v,
            "Min/max range for the world boundary (wall) dimensions.\nRaise the upper bound if you want bigger play areas.");

        ImGuiUtils.DrawSliderInt("Gravity Scale Limit", l.GravityScaleLimit, 1, 1000, v => l.GravityScaleLimit = v,
            "How far the Gravity scale slider in the Scene section can go in either direction (positive value used for ±range).\nIncrease for stronger/reversed-gravity experiments.");
    }

    // ---------- Danger zone ----------

    private void DrawDangerZone()
    {
        if (!ImGui.CollapsingHeader("VERY DANGEROUS !!!")) return;

        ImGui.TextColored(new(1f, 0f, 0f, 1f), "None of the buttons here ask for confirmation.");

        if (TooltipButton("Clear All",
            "Immediately deletes every physics object in the scene.\nThere is no undo — this cannot be reversed."))
        {
            scenes.ClearAllPhysObjects();
        }
    }

    // ---------- Helpers ----------

    /// <summary>Collapsing header + indented body. Replaces both old DrawConfigSection overloads.</summary>
    private static void Section(string title, Action drawBody, string? tooltip = null)
    {
        bool open = ImGui.CollapsingHeader(title);
        ImGuiUtils.Tooltip(tooltip);
        if (!open) return;

        ImGui.Indent();
        try
        {
            drawBody();
        }
        finally
        {
            ImGui.Unindent();
        }
    }

    /// <summary>Button that shows a tooltip when hovered. Returns true when clicked.</summary>
    private static bool TooltipButton(string label, string tooltip)
    {
        bool clicked = ImGui.Button(label);
        ImGuiUtils.Tooltip(tooltip);
        return clicked;
    }
}