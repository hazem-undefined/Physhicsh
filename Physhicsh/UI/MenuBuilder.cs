using ImGuiNET;
using System;

namespace Physhicsh.UI;

/// <summary>Fluent wrapper over ImGui menu items. Every method returns the builder.</summary>
public sealed class MenuBuilder
{
    public MenuBuilder Item(string label, Action onClick, string? shortcut = null, bool enabled = true)
    {
        if (ImGui.MenuItem(label, shortcut, false, enabled))
            onClick();
        return this;
    }

    // Keeps old call sites like Item("Label", "Ctrl+X", () => ...) working.
    public MenuBuilder Item(string label, string? shortcut, Action onClick) => Item(label, onClick, shortcut);

    public MenuBuilder Checkbox(string label, Func<bool> get, Action<bool> set)
    {
        bool value = get();
        if (ImGui.MenuItem(label, string.Empty, ref value))
            set(value);
        return this;
    }

    public MenuBuilder Disabled(string label, string? shortcut = null)
    {
        ImGui.MenuItem(label, shortcut, false, false);
        return this;
    }

    public MenuBuilder Separator()
    {
        ImGui.Separator();
        return this;
    }

    public MenuBuilder SubMenu(string label, Action<MenuBuilder> build)
    {
        if (!ImGui.BeginMenu(label)) return this;

        try
        {
            build(this);
        }
        finally
        {
            ImGui.EndMenu();
        }
        return this;
    }
}