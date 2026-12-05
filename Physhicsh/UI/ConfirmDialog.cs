using ImGuiNET;
using System;

namespace Physhicsh.UI;

/// <summary>
/// Yes/No modal. Call <see cref="Ask"/> once (e.g. when a button is clicked); the dialog
/// then stays on screen across frames until the user answers.
/// </summary>
public sealed class ConfirmDialog
{
    private const string PopupId = "##confirm_dialog";

    private string _title = "";
    private string _message = "";
    private Action? _onYes;
    private Action? _onNo;
    private bool _active;
    private bool _openRequested;

    public bool IsActive => _active;

    public void Ask(string title, string message, Action onYes, Action? onNo = null)
    {
        _title = title;
        _message = message;
        _onYes = onYes;
        _onNo = onNo;
        _active = true;
        _openRequested = true;
    }

    /// <summary>Must be called every frame inside a window (UiContext does this).</summary>
    public void Render()
    {
        if (!_active) return;

        string popupName = $"{_title}{PopupId}"; // visible title + stable id

        if (_openRequested)
        {
            ImGui.OpenPopup(popupName);
            _openRequested = false;
        }

        ImGui.SetNextWindowPos(ImGui.GetMainViewport().GetWorkCenter(), ImGuiCond.Appearing, new SysVec2(0.1f, 0.1f));

        if (!ImGui.BeginPopupModal(popupName, ImGuiWindowFlags.AlwaysAutoResize))
        {
            _active = false; // closed by ImGui, treat as cancelled
            return;
        }

        bool? answer = null;

        ImGui.TextWrapped(_message);
        ImGui.Separator();

        if (ImGui.Button("Yes", new SysVec2(120, 0))) answer = true;
        ImGui.SameLine();
        if (ImGui.Button("No", new SysVec2(120, 0)) || ImGui.IsKeyPressed(ImGuiKey.Escape)) answer = false;

        if (answer is not null)
            ImGui.CloseCurrentPopup();

        ImGui.EndPopup();

        if (answer is null) return;

        // Reset BEFORE invoking, so a callback can call Ask() again.
        Action? callback = answer.Value ? _onYes : _onNo;
        _active = false;
        _onYes = _onNo = null;
        callback?.Invoke();
    }
}