using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;

namespace EnhancedQuickPanel.UI;

// Slot editor: kind combo, name field, and content pickers.
internal enum SlotEditorContent
{
    TextCommand,
    Dalamud,
    EqpShortcut,
    Plugin,
    Action,
    Item,
    GearSet,
    FieldMarker,
    TargetMarker,
    Macro,
}

internal static class SlotEditor
{
    private static readonly SlotEditorContent[] Contents =
    [
        SlotEditorContent.TextCommand,
        SlotEditorContent.Dalamud,
        SlotEditorContent.EqpShortcut,
        SlotEditorContent.Plugin,
        SlotEditorContent.Action,
        SlotEditorContent.Item,
        SlotEditorContent.GearSet,
        SlotEditorContent.FieldMarker,
        SlotEditorContent.TargetMarker,
        SlotEditorContent.Macro,
    ];

    private static PanelSlot? _comboSlot;
    private static SlotEditorContent _comboContent;
    private static bool _comboOverride;

    public static void Draw(PanelSlot slot, ref bool slotEditorExpanded)
    {
        OutlineColorPicker.NotifySlot(slot);
        FontAwesomePicker.NotifySlot(slot);
        var content = CurrentContent(slot);
        DrawHeaderBar(slot, ref slotEditorExpanded, content);
        using (new PanelUiEditFieldStyleScope(Config.PanelUi))
        {
            if (FontAwesomePicker.IsOpenFor(slot))
            {
                FontAwesomePicker.DrawEmbedded(slot, slotEditorExpanded);
                return;
            }

            if (OutlineColorPicker.IsOpenFor(slot))
            {
                OutlineColorPicker.DrawEmbedded(slot);
                return;
            }

            switch (content)
            {
                case SlotEditorContent.Action:
                case SlotEditorContent.Item:
                case SlotEditorContent.GearSet:
                case SlotEditorContent.FieldMarker:
                case SlotEditorContent.TargetMarker:
                case SlotEditorContent.Macro:
                    HotbarSlotPicker.DrawEmbedded(slot, content, slotEditorExpanded);
                    break;
                case SlotEditorContent.Dalamud:
                    DalamudShortcutPicker.DrawEmbedded(slot);
                    break;
                case SlotEditorContent.EqpShortcut:
                    EqpShortcutPicker.DrawEmbedded(slot);
                    break;
                case SlotEditorContent.Plugin:
                    using (PanelUiTextStyle.PushText(Config.PanelUi))
                        PluginShortcutEditor.DrawUnavailableWarning(slot);
                    PluginShortcutPicker.DrawEmbedded(slot);
                    break;
                case SlotEditorContent.TextCommand:
                    DrawTextArea(slot);
                    break;
            }
        }
    }

    private static void DrawHeaderBar(PanelSlot slot, ref bool slotEditorExpanded, SlotEditorContent content)
    {
        var style = Config.PanelUi;
        var isPlugin = content == SlotEditorContent.Plugin;
        var iconInteractive = content is SlotEditorContent.TextCommand
            or SlotEditorContent.Plugin
            or SlotEditorContent.Dalamud;
        var trailingButtonCount = isPlugin ? 1 : 2;
        var blockHeight = ImGui.GetFrameHeight() * 2f + ImGui.GetStyle().ItemSpacing.Y;
        var iconButtonSize = new Vector2(blockHeight, blockHeight);
        var actionButtonSize = new Vector2(ImGui.GetFrameHeight(), ImGui.GetFrameHeight());
        var spacing = ImGui.GetStyle().ItemSpacing.X;
        var cornerOpen = FontAwesomePicker.IsOpenFor(slot);
        var outlineOpen = OutlineColorPicker.IsOpenFor(slot);

        using (new PanelUiEditFieldStyleScope(style))
        {
            if (cornerOpen)
                FontAwesomePicker.DrawHeaderIcon(slot, iconButtonSize);
            else
            {
                SlotIconPicker.DrawIconButton(
                    slot,
                    iconButtonSize,
                    interactive: iconInteractive && !outlineOpen);
            }
            ImGui.SameLine(0f, spacing);

            var contentWidth = ImGui.GetContentRegionAvail().X;
            var kindButtons = 2;
            var nameButtons = 1 + trailingButtonCount;
            var kindRowWidth = Math.Max(
                32f,
                contentWidth - actionButtonSize.X * kindButtons - spacing * kindButtons);
            var nameRowWidth = Math.Max(
                32f,
                contentWidth - actionButtonSize.X * nameButtons - spacing * nameButtons);

            ImGui.BeginGroup();

            if (DrawModeToggle(
                    FontAwesomeIcon.BorderAll,
                    "##eqpSlotCornerToggle",
                    T("slot.corner.edit"),
                    actionButtonSize,
                    style,
                    cornerOpen))
            {
                if (cornerOpen)
                    FontAwesomePicker.Close();
                else
                {
                    OutlineColorPicker.Close();
                    FontAwesomePicker.Open(slot);
                }
            }

            ImGui.SameLine(0f, spacing);
            ImGui.PushItemWidth(kindRowWidth);
            DrawKindCombo(slot);
            ImGui.PopItemWidth();
            content = CurrentContent(slot);
            isPlugin = content == SlotEditorContent.Plugin;

            ImGui.SameLine(0f, spacing);
            var expandOutward = Config.SlotEditorOnRight;
            var expandIcon = slotEditorExpanded
                ? (expandOutward ? FontAwesomeIcon.AngleDoubleLeft : FontAwesomeIcon.AngleDoubleRight)
                : (expandOutward ? FontAwesomeIcon.AngleDoubleRight : FontAwesomeIcon.AngleDoubleLeft);
            if (CenteredIconButton.Draw(
                    expandIcon,
                    "##eqpSlotEditorExpand",
                    actionButtonSize,
                    style.TextColor,
                    style.TextHoverColor))
                slotEditorExpanded = !slotEditorExpanded;

            if (DrawModeToggle(
                    FontAwesomeIcon.BorderNone,
                    "##eqpSlotOutlineToggle",
                    T("slot.outline.toggle"),
                    actionButtonSize,
                    style,
                    outlineOpen))
            {
                if (outlineOpen)
                    OutlineColorPicker.Close();
                else
                {
                    FontAwesomePicker.Close();
                    OutlineColorPicker.Open(slot);
                }
            }

            ImGui.SameLine(0f, spacing);
            DrawNameField(slot, nameRowWidth, style, content);

            ImGui.SameLine(0f, spacing);
            DrawTrailingActions(slot, actionButtonSize, style, isPlugin);

            ImGui.EndGroup();
        }
    }

    private static bool DrawModeToggle(
        FontAwesomeIcon icon,
        string id,
        string tooltip,
        Vector2 size,
        PanelUiStyleConfig style,
        bool active)
    {
        var clicked = CenteredIconButton.Draw(
            icon,
            id,
            size,
            style.TextColor,
            style.TextHoverColor,
            backgroundColor: active ? MirageUi.GetColor(MirageUi.Color.Accent) : null);

        if (ImGui.IsItemHovered())
            PanelUiTooltip.Show(tooltip);

        return clicked;
    }

    private static void DrawNameField(
        PanelSlot slot,
        float nameRowWidth,
        PanelUiStyleConfig style,
        SlotEditorContent content)
    {
        if (content == SlotEditorContent.TextCommand)
        {
            var label = slot.Label;
            ImGui.PushItemWidth(nameRowWidth);
            using (PanelUiTextStyle.PushInputText(style, "##eqpSlotEditorName"))
            {
                if (ImGui.InputTextWithHint("##eqpSlotEditorName", T("common.name"), ref label, 64))
                {
                    slot.Label = label;
                    Config.Save();
                }

                PanelUiTextStyle.NotifyInputHover("##eqpSlotEditorName");
            }

            ImGui.PopItemWidth();
            return;
        }

        ImGui.PushItemWidth(nameRowWidth);
        using (ImRaii.Disabled())
        using (PanelUiTextStyle.PushTextDisabled(style))
        {
            var displayName = ResolveDisplayName(slot, content);
            ImGui.InputTextWithHint("##eqpSlotEditorName", T("common.name"), ref displayName, 64, ImGuiInputTextFlags.ReadOnly);
        }

        ImGui.PopItemWidth();
    }

    private static void DrawTrailingActions(
        PanelSlot slot,
        Vector2 actionButtonSize,
        PanelUiStyleConfig style,
        bool isPlugin)
    {
        if (!isPlugin)
        {
            var canExecute = slot.IsConfigured;
            if (CenteredIconButton.Draw(
                    FontAwesomeIcon.Play,
                    "##eqpSlotEditorExecute",
                    actionButtonSize,
                    style.TextColor,
                    style.TextHoverColor,
                    enabled: canExecute)
                && canExecute)
                SlotExecutor.Execute(slot);

            ImGui.SameLine(0f, ImGui.GetStyle().ItemSpacing.X);
        }

        var shiftHeld = ImGui.GetIO().KeyShift;
        if (CenteredIconButton.Draw(
                FontAwesomeIcon.Trash,
                "##eqpSlotEditorClear",
                actionButtonSize,
                style.TextColor,
                style.TextHoverColor,
                enabled: shiftHeld,
                disabledTooltip: T("common.deleteHint"))
            && shiftHeld)
            ClearSlotContents(slot);
    }

    private static SlotEditorContent CurrentContent(PanelSlot slot)
    {
        if (!ReferenceEquals(_comboSlot, slot))
        {
            _comboSlot = slot;
            _comboOverride = false;
        }

        return _comboOverride ? _comboContent : InferContent(slot);
    }

    private static void DrawKindCombo(PanelSlot slot)
    {
        var current = CurrentContent(slot);
        using (new PanelUiDropdownStyleScope(Config.PanelUi))
        using (PanelUiTextStyle.PushText(Config.PanelUi))
        {
            if (!ImGui.BeginCombo("##eqpSlotEditorKind", ContentLabel(current), ImGuiComboFlags.HeightLargest))
                return;

            foreach (var content in Contents)
            {
                if (ImGui.Selectable(ContentLabel(content), content == current) && content != current)
                    SelectContent(slot, content);
            }

            ImGui.EndCombo();
        }
    }

    private static void SelectContent(PanelSlot slot, SlotEditorContent content)
    {
        FontAwesomePicker.Close();
        OutlineColorPicker.Close();
        if (content != SlotEditorContent.TextCommand)
        {
            _comboSlot = slot;
            _comboContent = content;
            _comboOverride = true;
            return;
        }

        _comboOverride = false;
        ApplyTextCommandKind(slot);
    }

    private static void ApplyTextCommandKind(PanelSlot slot)
    {
        slot.Label = string.Empty;
        slot.CommandType = 0;
        slot.CommandId = 0;
        slot.MacroSet = 0;
        slot.MacroIndex = 0;
        slot.ResetPluginShortcut();
        slot.ResetDalamudShortcut();
        slot.ResetEqpShortcut();
        slot.Kind = string.IsNullOrWhiteSpace(slot.TextBody)
            ? PanelSlotKind.Empty
            : PanelSlotKind.TextCommand;
        Config.Save();
    }

    private static void DrawTextArea(PanelSlot slot)
    {
        ImGui.Spacing();

        var style = Config.PanelUi;
        var text = slot.TextBody;
        var textAreaHeight = Math.Max(80f, ImGui.GetContentRegionAvail().Y);
        using (PanelUiTextStyle.PushInputText(style, "##eqpSlotEditorTextBody"))
        {
            if (ImGui.InputTextMultiline("##eqpSlotEditorTextBody", ref text, 4096, new Vector2(-1f, textAreaHeight)))
            {
                slot.TextBody = text;
                slot.Kind = string.IsNullOrWhiteSpace(text)
                    ? PanelSlotKind.Empty
                    : PanelSlotKind.TextCommand;
                Config.Save();
            }

            PanelUiTextStyle.NotifyInputHover("##eqpSlotEditorTextBody");
        }
    }

    internal static void ClearSlotContents(PanelSlot slot)
    {
        _comboOverride = false;
        slot.Clear();
        Config.Save();
    }

    private static string ContentLabel(SlotEditorContent content) =>
        content switch
        {
            SlotEditorContent.TextCommand => T("slot.kind.textCommand"),
            SlotEditorContent.Dalamud => T("slot.kind.dalamud"),
            SlotEditorContent.EqpShortcut => T("slot.kind.eqpShortcut"),
            SlotEditorContent.Plugin => T("slot.kind.plugin"),
            SlotEditorContent.Action => T("slot.kind.action"),
            SlotEditorContent.Item => T("slot.kind.item"),
            SlotEditorContent.GearSet => T("slot.kind.gearSet"),
            SlotEditorContent.FieldMarker => T("slot.kind.fieldMarker"),
            SlotEditorContent.TargetMarker => T("slot.kind.targetMarker"),
            SlotEditorContent.Macro => T("slot.kind.macro"),
            _ => content.ToString(),
        };

    private static SlotEditorContent InferContent(PanelSlot slot) =>
        slot.Kind switch
        {
            PanelSlotKind.Plugin => SlotEditorContent.Plugin,
            PanelSlotKind.Dalamud => SlotEditorContent.Dalamud,
            PanelSlotKind.EqpShortcut => SlotEditorContent.EqpShortcut,
            PanelSlotKind.Macro => SlotEditorContent.Macro,
            PanelSlotKind.Action => InferActionContent(
                (RaptureHotbarModule.HotbarSlotType)slot.CommandType),
            _ => SlotEditorContent.TextCommand,
        };

    private static SlotEditorContent InferActionContent(RaptureHotbarModule.HotbarSlotType type)
    {
        if (InventorySlotHelper.IsItemSlotType(type)
            || type == RaptureHotbarModule.HotbarSlotType.McGuffin)
            return SlotEditorContent.Item;
        return type switch
        {
            RaptureHotbarModule.HotbarSlotType.GearSet => SlotEditorContent.GearSet,
            RaptureHotbarModule.HotbarSlotType.FieldMarker => SlotEditorContent.FieldMarker,
            RaptureHotbarModule.HotbarSlotType.Marker => SlotEditorContent.TargetMarker,
            _ => SlotEditorContent.Action,
        };
    }

    private static string ResolveDisplayName(PanelSlot slot, SlotEditorContent content)
    {
        if (InferContent(slot) != content)
            return ContentLabel(content);

        if (content == SlotEditorContent.Plugin)
            return PluginShortcutEditor.DisplayName(slot);

        if (content == SlotEditorContent.EqpShortcut)
            return EqpShortcuts.DisplayName(slot);

        if (!string.IsNullOrWhiteSpace(slot.Label))
            return slot.Label.Trim();

        var tooltip = SlotIconResolver.ResolveTooltip(slot);
        return string.IsNullOrWhiteSpace(tooltip)
            ? ContentLabel(content)
            : tooltip;
    }
}
