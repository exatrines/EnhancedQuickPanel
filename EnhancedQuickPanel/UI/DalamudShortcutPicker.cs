using Dalamud.Interface;
using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;

namespace EnhancedQuickPanel.UI;

// Dalamud shortcut list for the slot editor.
internal static class DalamudShortcutPicker
{
    private const float IconSize = 28f;
    private const float RowHeight = 40f;

    private static string _search = string.Empty;
    private static PanelSlot? _boundSlot;

    public static void DrawEmbedded(PanelSlot slot)
    {
        if (!ReferenceEquals(_boundSlot, slot))
        {
            _boundSlot = slot;
            _search = string.Empty;
        }

        ImGui.Spacing();
        PanelUiPickerList.DrawSearch("##eqpDalamudPickerSearch", T("hotbarPicker.search"), ref _search);

        if (PanelUiPickerList.Begin("##eqpDalamudPickerList"))
        {
            var any = false;
            for (var i = 0; i < DalamudShortcuts.All.Length; i++)
            {
                var entry = DalamudShortcuts.All[i];
                if (!Matches(entry))
                    continue;

                any = true;
                DrawRow(slot, entry, i);
            }

            if (!any)
                ImGui.TextDisabled(T("hotbarPicker.empty"));
        }

        ImGui.EndChild();
    }

    private static bool Matches(DalamudCommand entry)
    {
        if (string.IsNullOrWhiteSpace(_search))
            return true;
        return T(entry.LabelKey).Contains(_search.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static void DrawRow(PanelSlot slot, DalamudCommand entry, int index)
    {
        var selected = slot.Kind == PanelSlotKind.Dalamud && slot.DalamudShortcut == entry.Kind;
        var id = $"##eqpDalamudPickerRow-{entry.Kind}-{index}";
        var avail = ImGui.GetContentRegionAvail().X;
        if (ImGui.Selectable(id, selected, ImGuiSelectableFlags.None, new Vector2(avail, RowHeight)))
            DalamudShortcuts.Assign(slot, entry);

        var min = ImGui.GetItemRectMin();
        var drawList = ImGui.GetWindowDrawList();
        var iconMin = min + new Vector2(4f, (RowHeight - IconSize) * 0.5f);
        var fontSize = IconSize;
        var glyph = entry.Icon.ToIconString();
        var textSize = SlotCornerBadgeDrawer.Measure(entry.Icon, fontSize);
        var iconPos = iconMin + (new Vector2(IconSize, IconSize) - textSize) * 0.5f;
        drawList.AddText(UiBuilder.IconFont, fontSize, iconPos, ImGui.GetColorU32(ImGuiCol.Text), glyph);

        var textX = iconMin.X + IconSize + 8f - min.X;
        drawList.AddText(
            min + new Vector2(textX, (RowHeight - ImGui.GetTextLineHeight()) * 0.5f),
            ImGui.GetColorU32(ImGuiCol.Text),
            T(entry.LabelKey));
    }
}
