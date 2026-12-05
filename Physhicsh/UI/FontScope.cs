
using ImGuiNET;

using System;

/// <summary>Pushes a font on creation and pops it on dispose. Does nothing for a null font.</summary>
public readonly struct FontScope : IDisposable
{
    private readonly bool _pushed;

    public FontScope(ImFontPtr font)
    {
        _pushed = font.IsLoaded();
        if (_pushed) ImGui.PushFont(font);
    }

    public void Dispose()
    {
        if (_pushed) ImGui.PopFont();
    }
}