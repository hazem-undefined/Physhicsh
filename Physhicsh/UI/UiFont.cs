using ImGuiNET;
using System;
using System.IO;
using System.Linq;

namespace Physhicsh.UI;

/// <summary>
/// Owns the UI font. If no TTF can be found the default ImGui font is used,
/// so a missing font never crashes the app.
/// </summary>
public sealed class UiFont
{
    private const string PreferredFile = "fonts/arial.ttf";
    private const string FontsFolder = "fonts";

    private ImFontPtr _font;

    public bool IsLoaded => _font.IsLoaded();

    /// <summary>Call from rlImGui.SetupUserFonts.</summary>
    public void Load(ImGuiIOPtr io, float size = 18f)
    {
        string? path = FindFontFile();
        if (path is not null)
            _font = io.Fonts.AddFontFromFileTTF(path, size);
    }

    /// <summary>Use with `using var _ = font.Push();`. Safe even when no font was loaded.</summary>
    public FontScope Push() => new(_font);

    private static string? FindFontFile()
    {
        string preferred = Path.Combine(AppContext.BaseDirectory, PreferredFile);
        if (File.Exists(preferred)) return preferred;

        string folder = Path.Combine(AppContext.BaseDirectory, FontsFolder);
        return Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.ttf").FirstOrDefault()
            : null;
    }
}
