using ImGuiNET;
using Physhicsh.Common;

namespace Physhicsh.UI.ImGuiWindows;

public class PropertiesWindow(UiContext imgContx, EditorState ed) : UiWindow(WindowId.Properties, "Properties")
{
    private readonly UiContext _img = imgContx;
    private readonly EditorState _ed = ed;

    protected override void DrawContents()
    {
        //if (ImGui.SmallButton("X"))
        //{
        //    _img.Windows.Close(WindowId.Properties);
        //    _ed.PropertiesObject = null;
        //    return;
        //}
        if (_ed.PropertiesObject is not null)
        {
            _ed.PropertiesObject.Properties();
        }
        else
        {
            ImGui.Text("No object.");
        }
    }
}
