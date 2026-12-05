using ImGuiNET;

namespace Physhicsh.UI;

/// <summary>
/// Replaces ImGuiContext + ImGuiUI. Holds the three UI services and draws them
/// in one call: <c>_ui.Render()</c> between rlImGui.Begin() and rlImGui.End().
/// </summary>
public sealed class UiContext
{
    public UiFont Font { get; } = new();
    public WindowManager Windows { get; } = new();
    public PopupHost Popups { get; } = new();
    public ConfirmDialog Confirm { get; } = new();

    public void Render()
    {
        using FontScope _ = Font.Push();

        Windows.DrawAll();
        DrawPopupHost();
    }

    // Invisible full-screen window whose only job is to give popups an ID scope.
    private void DrawPopupHost()
    {
        ImGuiIOPtr io = ImGui.GetIO();

        ImGui.SetNextWindowPos(SysVec2.Zero);
        ImGui.SetNextWindowSize(io.DisplaySize);
        ImGui.Begin("##ui_host",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground |
            ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoSavedSettings |
            ImGuiWindowFlags.NoBringToFrontOnFocus);

        try
        {
            Popups.Render();
            Confirm.Render();
        }
        finally
        {
            ImGui.End();
        }
    }
}