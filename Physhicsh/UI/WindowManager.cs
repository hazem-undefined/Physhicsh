using System;
using System.Collections.Generic;
using System.Linq;

namespace Physhicsh.UI;

public enum WindowId
{
    Settings,
    Properties,
    Debug,
    YesNo,
}

/// <summary>
/// Knows every window and which ones are open. Replaces ImGuiVault + the
/// window list that used to live in MainWindow.
/// </summary>
public sealed class WindowManager
{
    private readonly List<UiWindow> _windows = [];
    private readonly HashSet<WindowId> _open = [];

    public void Register(params UiWindow[] windows)
    {
        foreach (UiWindow window in windows)
        {
            if (_windows.Any(w => w.Id == window.Id))
                throw new InvalidOperationException($"A window with id {window.Id} is already registered.");

            window.Attach(this);
            _windows.Add(window);
        }
    }

    public bool IsOpen(WindowId id) => _open.Contains(id);
    public void Open(WindowId id) => _open.Add(id);
    public void Close(WindowId id) => _open.Remove(id);
    public void CloseAll() => _open.Clear();

    public void Toggle(WindowId id)
    {
        if (!_open.Remove(id)) _open.Add(id);
    }

    public void SetOpen(WindowId id, bool open)
    {
        if (open) Open(id);
        else Close(id);
    }

    /// <summary>Draws every open window. Call once per frame.</summary>
    public void DrawAll()
    {
        foreach (UiWindow window in _windows)
        {
            if (_open.Contains(window.Id))
                window.Render();
        }
    }
}