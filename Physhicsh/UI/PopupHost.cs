using ImGuiNET;
using System;
using System.Collections.Generic;

namespace Physhicsh.UI;

/// <summary>
/// Context menus / popups. Call <see cref="Show"/> from anywhere (e.g. the game update),
/// the popup is drawn on the next <see cref="Render"/>. The body is re-run every frame
/// while the popup is open, and the popup is forgotten once ImGui closes it.
/// </summary>
public sealed class PopupHost
{
    private sealed class Popup(string id)
    {
        public string Id { get; } = id;
        public SysVec2 Position;
        public Action<MenuBuilder> Build = _ => { };
        public bool OpenRequested;
        public bool CloseRequested;
    }

    private readonly Dictionary<string, Popup> _popups = [];
    private readonly List<Popup> _frameSnapshot = []; // lets bodies call Show/Close while we iterate
    private readonly MenuBuilder _menu = new();

    public bool AnyOpen => _popups.Count > 0;

    public void Show(string id, SysVec2 screenPos, Action<MenuBuilder> build)
    {
        if (!_popups.TryGetValue(id, out Popup? popup))
            _popups[id] = popup = new Popup(id);

        popup.Position = screenPos;
        popup.Build = build;
        popup.OpenRequested = true;
        popup.CloseRequested = false;
    }

    /// <summary>Popup with a raw ImGui body instead of a menu.</summary>
    public void Show(string id, SysVec2 screenPos, Action body) => Show(id, screenPos, _ => body());

    public void Close(string id)
    {
        if (_popups.TryGetValue(id, out Popup? popup))
            popup.CloseRequested = true;
    }

    /// <summary>Must be called inside a window (UiContext provides the host window).</summary>
    public void Render()
    {
        _frameSnapshot.Clear();
        _frameSnapshot.AddRange(_popups.Values);

        foreach (Popup popup in _frameSnapshot)
        {
            if (popup.OpenRequested)
            {
                ImGui.SetNextWindowPos(popup.Position);
                ImGui.OpenPopup(popup.Id);
                popup.OpenRequested = false;
            }

            // ImGui closed it (click outside, Esc, item clicked) -> forget it.
            if (!ImGui.BeginPopup(popup.Id))
            {
                _popups.Remove(popup.Id);
                continue;
            }

            try
            {
                if (popup.CloseRequested) ImGui.CloseCurrentPopup();
                else popup.Build(_menu);
            }
            finally
            {
                ImGui.EndPopup();
            }

            if (popup.CloseRequested)
                _popups.Remove(popup.Id);
        }
    }
}