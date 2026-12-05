using Dalamud.Interface;
using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;

namespace EnhancedQuickPanel.UI;

// Panel number for a page shortcut. The slot is written when the number is committed.
internal static class EqpShortcutPicker
{
    private static PanelSlot? _boundSlot;
    private static string _text = string.Empty;
    private static int _shownNumber = -1;
    private static int _activeFrame = -1;

    public static void DrawEmbedded(PanelSlot slot)
    {
        var frame = ImGui.GetFrameCount();
        var shown = EqpShortcuts.NumberFor(slot);
        var editing = ReferenceEquals(_boundSlot, slot) && _activeFrame == frame - 1;
        if (!editing)
        {
            _boundSlot = slot;
            _shownNumber = shown;
            _text = shown >= 1 ? shown.ToString() : string.Empty;
        }

        ImGui.Spacing();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(T("slot.eqp.panel"));
        ImGui.SameLine();
        ImGui.SetNextItemWidth(88f);
        using (PanelUiTextStyle.PushInputText(Config.PanelUi, "##eqpPanelNumber"))
        {
            ImGui.InputText("##eqpPanelNumber", ref _text, 5, ImGuiInputTextFlags.CharsDecimal);
            PanelUiTextStyle.NotifyInputHover("##eqpPanelNumber");
        }

        var commit = ImGui.IsItemDeactivatedAfterEdit();
        _boundSlot = slot;
        _activeFrame = ImGui.IsItemActive() ? frame : -1;

        ImGui.Spacing();
        var labelWidth = Math.Max(
            ImGui.CalcTextSize(T("config.style.pageShortcutBg")).X,
            ImGui.CalcTextSize(T("config.style.pageShortcutText")).X);
        DrawColorRow(slot, background: true, labelWidth);
        DrawColorRow(slot, background: false, labelWidth);

        if (!commit)
            return;

        if (int.TryParse(_text.Trim(), out var number)
            && number >= 1
            && number <= Config.Pages.Count)
        {
            EqpShortcuts.Assign(slot, Config.Pages[number - 1]);
            _text = number.ToString();
            _shownNumber = number;
            return;
        }

        _text = shown >= 1 ? shown.ToString() : string.Empty;
        _shownNumber = shown;
    }

    private static void DrawColorRow(PanelSlot slot, bool background, float labelWidth)
    {
        var style = Config.PanelUi;
        var label = T(background ? "config.style.pageShortcutBg" : "config.style.pageShortcutText");
        var id = background ? "Bg" : "Text";
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var frameH = ImGui.GetFrameHeight();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        ImGui.SameLine(labelWidth + spacing);

        var color = background ? EqpShortcuts.BackgroundColor(slot) : EqpShortcuts.TextColor(slot);
        var avail = ImGui.GetContentRegionAvail().X;
        var fieldWidth = MathF.Floor((avail - frameH * 2f - spacing * 5f) / 4f);
        if (fieldWidth < 1f)
            fieldWidth = 1f;

        var changed = DrawChannel($"##eqpPage{id}R", ref color.X, fieldWidth);
        ImGui.SameLine(0f, spacing);
        changed |= DrawChannel($"##eqpPage{id}G", ref color.Y, fieldWidth);
        ImGui.SameLine(0f, spacing);
        changed |= DrawChannel($"##eqpPage{id}B", ref color.Z, fieldWidth);
        ImGui.SameLine(0f, spacing);
        changed |= DrawChannel($"##eqpPage{id}A", ref color.W, fieldWidth);

        ImGui.SameLine(0f, spacing);
        if (ImGui.ColorButton(
                $"##eqpPage{id}Swatch",
                color,
                ImGuiColorEditFlags.AlphaPreview | ImGuiColorEditFlags.NoTooltip,
                new Vector2(frameH, frameH)))
            ImGui.OpenPopup($"##eqpPage{id}Popup");

        if (ImGui.IsItemHovered())
            PanelUiTooltip.Show(label);

        ImGui.SameLine(0f, spacing);
        var reset = false;
        if (CenteredIconButton.Draw(
                FontAwesomeIcon.Undo,
                $"##eqpPage{id}Reset",
                new Vector2(frameH, frameH),
                style.TextColor,
                style.TextHoverColor))
        {
            if (background)
                slot.ClearPageBg();
            else
                slot.ClearPageText();
            reset = true;
        }

        if (ImGui.IsItemHovered())
            PanelUiTooltip.Show(T("faPicker.useDefaultColor"));

        if (ImGui.BeginPopup($"##eqpPage{id}Popup"))
        {
            if (ImGui.ColorPicker4($"##eqpPage{id}Picker", ref color))
                changed = true;
            ImGui.EndPopup();
        }

        if (changed)
        {
            if (background)
                slot.SetPageBg(color);
            else
                slot.SetPageText(color);
        }

        if (changed || reset)
            Config.Save();
    }

    private static bool DrawChannel(string id, ref float value, float width)
    {
        var display = value * 255f;
        ImGui.SetNextItemWidth(width);
        var changed = ImGui.DragFloat(id, ref display, 1f, 0f, 255f, "%.0f");
        if (changed)
            value = display / 255f;
        return changed;
    }
}
