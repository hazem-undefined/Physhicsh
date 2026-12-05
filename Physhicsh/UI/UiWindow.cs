using ImGuiNET;

namespace Physhicsh.UI;

/// <summary>
/// Base class for every window. Handles Begin/End (End is ALWAYS called, even when
/// the window is collapsed), the title-bar close button, and open/closed state.
/// Subclasses only implement <see cref="DrawContents"/>.
/// </summary>
public abstract class UiWindow(WindowId id, string title, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
{
    public WindowId Id { get; } = id;
    public string Title { get; } = title;

    private WindowManager? _manager;

    internal void Attach(WindowManager manager) => _manager = manager;

    /// <summary>Closes this window from inside DrawContents (or anywhere else).</summary>
    protected void Close() => _manager?.Close(Id);

    internal void Render()
    {
        bool open = true;
        bool visible = ImGui.Begin(Title, ref open, flags);

        try
        {
            if (visible) DrawContents();
        }
        finally
        {
            ImGui.End(); // must run whether or not Begin returned true
        }

        if (!open) Close(); // user pressed the title-bar X
    }

    protected abstract void DrawContents();
}