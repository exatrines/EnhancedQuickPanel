using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;

namespace EnhancedQuickPanel.UI;

// Plugin slot name and missing-plugin warning.
internal static class PluginShortcutEditor
{
    public static void DrawUnavailableWarning(PanelSlot slot)
    {
        if (string.IsNullOrWhiteSpace(slot.PluginInternalName) || PluginShortcuts.Find(slot) != null)
            return;
        ImGui.Spacing();
        ImGui.TextWrapped(T("shortcut.unavailable"));
    }

    public static string DisplayName(PanelSlot slot)
    {
        var installed = PluginShortcuts.ListPickerEntries();
        for (var i = 0; i < installed.Count; i++)
        {
            if (!PluginShortcuts.IsSelected(installed[i], slot))
                continue;
            return PluginShortcuts.PickerLabel(installed[i], installed);
        }

        return string.IsNullOrWhiteSpace(slot.PluginInternalName)
            ? T("slot.kind.plugin")
            : slot.PluginInternalName;
    }
}
