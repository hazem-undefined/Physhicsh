using ImGuiNET;
using Physhicsh.Common;
using Physhicsh.Physics.PhysicsObjects;
using Raylib_cs;
using System.Collections.Generic;

namespace Physhicsh.UI.ImGuiWindows;

public class DebugWindow(CoreContext c, ObjectRegistry reg, EditorState ed) : UiWindow(WindowId.Debug, "##debug", ImGuiWindowFlags.NoTitleBar)
{
    private readonly CoreContext _c = c;
    private readonly ObjectRegistry _reg = reg;
    private readonly EditorState _ed = ed;

    protected override void DrawContents()
    {
        ImGui.Text($"FPS: {Raylib.GetFPS().ToString()}");
        ImGui.Text($"Frametime: {Raylib.GetFrameTime().ToString()}");
        ImGui.Text($"Count: {_reg.PhysicsObjects.Count}");
        ImGui.Text($"Physics: {_c.Profiler["PHYSICS"]}ms, Update: {_c.Profiler["UPDATE"]}ms");
        ImGui.Text($"Last step count: {_c.World.LastStepCount}");
        ImGui.Text($"Camera: offset={_c.Camera.Offset} offset={_c.Camera.Target} offset={_c.Camera.Zoom} offset={_c.Camera.Rotation} ");
        foreach (KeyValuePair<string, object> dtext in _c.Profiler.DebugTexts)
        {
            ImGui.Text($"{dtext.Key}: {dtext.Value}");
        }
        ImGui.Text($"Picked: {_ed.PickedObject}");
        ImGui.Text($"Properties: {_ed.PropertiesObject}");
        ImGui.Separator();
        PhysicsObject? p = _ed.PickedObject;

        if (p?.Body is not null)
        {
            ImGui.Text($"Picked: {_ed.PickedObject}");
            ImGui.Text($"awake={p.Body.Awake} pos={p.Body.Position} lin={p.Body.LinearVelocity} ang={p.Body.AngularVelocity:F2} contacts={p.Body.ContactList != null}");
            ImGui.Text($"Holding Position: {_ed.PickedObject.Body.Position}");
            ImGui.Text($"BodyType: {_ed.PickedObject.Body.BodyType}");
            ImGui.Text($"IsBullet: {_ed.PickedObject.Body.IsBullet}");
        }

        if (_ed.PropertiesObject is not null)
        {
            ImGui.Text($"Properties object: {_ed.PropertiesObject}");
        }
    }
}
