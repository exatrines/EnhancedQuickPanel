using Dalamud.Interface.Utility.Raii;
using EnhancedQuickPanel.Models;

namespace EnhancedQuickPanel.Services;

// Opens one panel page from a slot. The slot icon is that page's position.
internal static class EqpShortcuts
{
    public static PanelPage? Find(string pageId)
    {
        if (string.IsNullOrWhiteSpace(pageId))
            return null;

        foreach (var page in Config.Pages)
        {
            if (page.Id == pageId)
                return page;
        }

        return null;
    }

    public static int NumberFor(PanelSlot slot)
    {
        if (slot.Kind != PanelSlotKind.EqpShortcut)
            return 0;

        var page = Find(slot.PageId);
        if (page == null)
            return 0;

        var pages = Config.Pages;
        for (var i = 0; i < pages.Count; i++)
        {
            if (pages[i].Id == page.Id)
                return i + 1;
        }

        return 0;
    }

    public static bool IsMissing(PanelSlot slot) =>
        slot.Kind == PanelSlotKind.EqpShortcut
        && slot.IsConfigured
        && Find(slot.PageId) == null;

    public static string DisplayName(PanelSlot slot)
    {
        if (!string.IsNullOrWhiteSpace(slot.Label))
            return slot.Label.Trim();

        return Find(slot.PageId)?.DisplayName
            ?? (slot.IsConfigured ? T("slot.eqp.missing") : T("slot.kind.eqpShortcut"));
    }

    public static string Tooltip(PanelSlot slot)
    {
        if (Find(slot.PageId) != null || !slot.IsConfigured)
            return DisplayName(slot);

        var name = DisplayName(slot);
        return name == T("slot.eqp.missing") ? name : $"{name}\n{T("slot.eqp.missing")}";
    }

    public static void Assign(PanelSlot slot, PanelPage page)
    {
        slot.Label = string.Empty;
        slot.CommandType = 0;
        slot.CommandId = 0;
        slot.MacroSet = 0;
        slot.MacroIndex = 0;
        slot.ResetPluginShortcut();
        slot.ResetDalamudShortcut();
        slot.TextBody = string.Empty;
        slot.IconId = 0;

        slot.Kind = PanelSlotKind.EqpShortcut;
        slot.PageId = page.Id;
        Config.Save();
    }

    public static void Execute(PanelSlot slot)
    {
        if (slot.Kind != PanelSlotKind.EqpShortcut || Find(slot.PageId) == null)
            return;

        TrySelectPage(slot.PageId);
    }

    public static Vector4 BackgroundColor(PanelSlot slot) =>
        slot.PageUseCustomBg ? slot.PageBgColor : Config.PageShortcutBgColor;

    public static Vector4 TextColor(PanelSlot slot) =>
        slot.PageUseCustomText ? slot.PageTextColor : Config.PageShortcutTextColor;

    public static bool TryDrawIcon(ImDrawListPtr drawList, Vector2 min, Vector2 max, PanelSlot slot, uint tint)
    {
        var number = NumberFor(slot);
        if (number < 1)
            return false;

        var text = number.ToString();
        var slotSize = max - min;
        var grayed = tint == ImGui.ColorConvertFloat4ToU32(new Vector4(0.5f, 0.5f, 0.5f, 1f));
        var rounding = Math.Clamp(slotSize.X * 0.11f, 3f, 6f);
        drawList.AddRectFilled(min, max, ToColor(ApplyGray(BackgroundColor(slot), grayed)), rounding);

        var measured = ImGui.CalcTextSize(text);
        if (measured.X < 1f || measured.Y < 1f)
            return true;

        var requested = ImGui.GetFontSize() * Math.Min(slotSize.X * 0.72f / measured.X, slotSize.Y * 0.72f / measured.Y);
        var font = ImGui.GetFont();
        var drawSize = requested;
        var rasterized = false;
        if (PanelRasterFonts.TryGetLabel(font, requested, out var sharp))
        {
            font = sharp;
            drawSize = sharp.FontSize;
            rasterized = true;
        }

        Vector2 textSize;
        if (rasterized)
        {
            using (ImRaii.PushFont(font))
                textSize = ImGui.CalcTextSize(text);
        }
        else
        {
            textSize = measured * (requested / Math.Max(1f, ImGui.GetFontSize()));
        }

        var pos = min + (slotSize - textSize) * 0.5f;
        drawList.AddText(font, drawSize, pos, ToColor(ApplyGray(TextColor(slot), grayed)), text);
        return true;
    }

    private static Vector4 ApplyGray(Vector4 color, bool grayed) =>
        grayed ? new Vector4(color.X * 0.5f, color.Y * 0.5f, color.Z * 0.5f, color.W) : color;

    private static uint ToColor(Vector4 color) =>
        ImGui.ColorConvertFloat4ToU32(color);
}
