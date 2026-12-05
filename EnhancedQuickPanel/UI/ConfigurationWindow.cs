using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;
using MirageUI.Theme;

namespace EnhancedQuickPanel.UI;

// Settings and Style tabs. Chrome follows MirageUI; page colors do not style the panel overlay.
public sealed class ConfigurationWindow : Window
{
    private static readonly Vector2 ExpandedSize = new(900f, 630f);

    private static string TitleBar
    {
        get
        {
            var version = typeof(ConfigurationWindow).Assembly.GetName().Version;
            var suffix = version != null ? $" v{version.ToString(3)}" : string.Empty;
            return $"Enhanced Quick Panel{suffix}";
        }
    }

    private string _selectedTabId = "settings";
    private bool _chromeCollapsed;
    private bool _railCollapsed;
    private ImRaii.ColorDisposable? _themeScope;

    public ConfigurationWindow()
        : base("Enhanced Quick Panel###eqpConfig", ImGuiWindowFlags.NoDecoration)
    {
        AllowBackgroundBlur = false;
        ApplyFixedSize(collapsed: false);
    }

    public override void PreDraw()
    {
        ApplyFixedSize(_chromeCollapsed);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        _themeScope = MirageTheme.PushCustom(MirageTheme.ResolveAppliedColors());
    }

    public override void PostDraw()
    {
        MirageWindowCapture.Copy();
        MirageTheme.Pop(_themeScope);
        _themeScope = null;
        ImGui.PopStyleVar();
    }

    public override void Draw() => AddonAccess.Safe(DrawContent);

    private void ApplyFixedSize(bool collapsed)
    {
        var size = collapsed
            ? new Vector2(ExpandedSize.X, MirageWindowHeader.BarHeight)
            : ExpandedSize;
        Size = size;
        SizeCondition = ImGuiCond.Always;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = size,
            MaximumSize = size,
        };
    }

    private void DrawContent()
    {
        MirageWindowHeader.Section[] sections =
        [
            new("settings", T("config.tab.settings"), FontAwesomeIcon.Cog),
            new("style", T("config.tab.style"), FontAwesomeIcon.PaintBrush),
        ];
        var features = SettingsChrome.Features();
        var pageId = string.IsNullOrEmpty(_selectedTabId) ? "settings" : _selectedTabId;
        MirageWindowHeader.Draw(this, TitleBar, ref _chromeCollapsed, 0f, ref pageId, features);
        MirageWindowHeader.DrawRail(sections, ref pageId, ref _railCollapsed, showSections: !_chromeCollapsed, features);
        _selectedTabId = pageId;
        if (!_chromeCollapsed)
            DrawPage(pageId, MirageWindowHeader.RailWidth(_railCollapsed, sections, features));

        MirageWindowHeader.DragClientArea(this);
    }

    private void DrawPage(string pageId, float rail)
    {
        ImGui.SetCursorPos(new Vector2(rail, MirageWindowHeader.BarHeight));
        MirageWindowHeader.FillContentPage();
        MirageWindowHeader.DrawRailDivider(rail);

        if (pageId == MirageWindowHeader.PluginPageId)
        {
            SettingsChrome.DrawPadded("##eqpPluginPage", static () => MirageUi.DrawPluginPage());
            return;
        }

        if (pageId == MirageWindowHeader.LanguagePageId)
        {
            SettingsChrome.DrawLanguagePage();
            return;
        }

        if (pageId == MirageWindowHeader.ThemePageId)
        {
            SettingsTheme.DrawPage();
            return;
        }

        SettingsChrome.DrawPadded("##eqpConfigPage", DrawMainContent);
    }

    private void DrawMainContent()
    {
        switch (_selectedTabId)
        {
            case "style":
                DrawStylePage();
                break;
            default:
                DrawSettingsPage();
                break;
        }
    }

    private void DrawSettingsPage()
    {
        DrawQuickPanelSettings();
        DrawLayoutSettings();
        DrawEditModeSettings();
        DrawHeaderSettings();
        DrawOtherSettings();
        DrawPluginShortcutSettings();
        DrawContextMenuItemsSettings();
    }

    private void DrawQuickPanelSettings()
    {
        MirageUi.SubHeader(T("config.quickPanel.title"));
        MirageUi.Text(T("config.quickPanel.description"), MirageUi.Color.Secondary);

        var replaceNative = Config.DisplayMode == PanelDisplayMode.PluginOnly;
        if (MirageUi.Checkbox(T("config.quickPanel.replaceNative"), ref replaceNative))
        {
            PanelDisplayCoordinator.SetDisplayMode(
                replaceNative ? PanelDisplayMode.PluginOnly : PanelDisplayMode.NativeOnly);
        }
    }

    private void DrawEditModeSettings()
    {
        MirageUi.SubHeader(T("config.editMode.title"));
        MirageUi.Text(T("config.editMode.description"), MirageUi.Color.Secondary);

        DrawEditorSideSetting(
            "config.editMode.pageList",
            "eqpPageEditorSide",
            Config.PageEditorOnRight,
            value => Config.PageEditorOnRight = value);
        DrawEditorSideSetting(
            "config.editMode.slotEditor",
            "eqpSlotEditorSide",
            Config.SlotEditorOnRight,
            value => Config.SlotEditorOnRight = value);
    }

    private static void DrawEditorSideSetting(
        string labelKey,
        string sideId,
        bool onRight,
        Action<bool> assign)
    {
        MirageUi.Text(T(labelKey));
        var side = onRight ? 1 : 0;
        var leftChanged = MirageUi.Radio($"{T("config.header.sideLeft")}##{sideId}L", ref side, 0);
        ImGui.SameLine();
        var rightChanged = MirageUi.Radio($"{T("config.header.sideRight")}##{sideId}R", ref side, 1);
        if (!leftChanged && !rightChanged)
            return;

        assign(side == 1);
        Config.Save();
    }

    private void DrawHeaderSettings()
    {
        MirageUi.SubHeader(T("config.header.title"));
        MirageUi.Text(T("config.header.description"), MirageUi.Color.Secondary);

        DrawPageNameButtonSetting();
        DrawHeaderButtonSetting(
            "config.header.showEditButton",
            Config.ShowEditButton,
            value => Config.ShowEditButton = value,
            "eqpEditSide",
            Config.EditButtonOnRight,
            value => Config.EditButtonOnRight = value,
            disableSideWhenHidden: true);
        DrawHeaderButtonSetting(
            "config.header.showCollapseButton",
            Config.ShowCollapseButton,
            value => Config.ShowCollapseButton = value,
            "eqpCollapseSide",
            Config.CollapseButtonOnRight,
            value => Config.CollapseButtonOnRight = value,
            disableSideWhenHidden: false);
        DrawHeaderButtonSetting(
            "config.header.showLockButton",
            Config.ShowLockButton,
            value => Config.ShowLockButton = value,
            "eqpLockSide",
            Config.LockButtonOnRight,
            value => Config.LockButtonOnRight = value,
            disableSideWhenHidden: true);
    }

    private static void DrawPageNameButtonSetting()
    {
        var shown = Config.ShowPageName;
        using (var group = MirageUi.CheckboxGroup(T("config.header.showPageName"), ref shown))
        {
            if (group.Changed)
            {
                Config.ShowPageName = shown;
                Config.Save();
            }

            using (MirageUi.DisabledIf(!shown))
            {
                CheckboxSetting(
                    "config.header.openPageSelectorOnClick",
                    Config.ShowPageSelectorPopup,
                    value => Config.ShowPageSelectorPopup = value);
                CheckboxSetting(
                    "config.header.switchPageOnScroll",
                    Config.SwitchPageOnPageNameWheel,
                    value => Config.SwitchPageOnPageNameWheel = value);
            }
        }
    }

    private static void DrawHeaderButtonSetting(
        string checkboxKey,
        bool shown,
        Action<bool> assignShown,
        string sideId,
        bool onRight,
        Action<bool> assignOnRight,
        bool disableSideWhenHidden)
    {
        var current = shown;
        using (var group = MirageUi.CheckboxGroup(T(checkboxKey), ref current))
        {
            if (group.Changed)
            {
                assignShown(current);
                Config.Save();
            }

            var side = onRight ? 1 : 0;
            using (MirageUi.DisabledIf(disableSideWhenHidden && !current))
            {
                var leftChanged = MirageUi.Radio($"{T("config.header.sideLeft")}##{sideId}L", ref side, 0);
                ImGui.SameLine();
                var rightChanged = MirageUi.Radio($"{T("config.header.sideRight")}##{sideId}R", ref side, 1);
                if (leftChanged || rightChanged)
                {
                    assignOnRight(side == 1);
                    Config.Save();
                }
            }
        }
    }

    private void DrawOtherSettings()
    {
        MirageUi.SubHeader(T("config.other.title"));
        CheckboxSetting(
            "config.other.switchPageOnPanelScroll",
            Config.SwitchPageOnPanelWheel,
            value => Config.SwitchPageOnPanelWheel = value);
        CheckboxSetting(
            "config.other.showEmptySlotBorder",
            Config.ShowEmptySlotBorder,
            value => Config.ShowEmptySlotBorder = value);
        CheckboxSetting(
            "config.other.disableOverlayDragFromItems",
            Config.DisableOverlayDragFromItems,
            value => Config.DisableOverlayDragFromItems = value);
    }

    private void DrawPluginShortcutSettings()
    {
        MirageUi.SubHeader(T("config.pluginShortcut.title"));
        CheckboxSetting(
            "config.pluginShortcut.middleClickToggle",
            Config.PluginMiddleClickTogglesEnabled,
            value => Config.PluginMiddleClickTogglesEnabled = value);

        CheckboxSetting(
            "config.pluginShortcut.rightClickOpenSettings",
            !Config.PluginRightClickOpensSlotMenu,
            value => Config.PluginRightClickOpensSlotMenu = !value);

        var lockWrench = Config.LockDevPluginWrench;
        using (var group = MirageUi.CheckboxGroup(T("config.pluginShortcut.lockDevWrench"), ref lockWrench))
        {
            if (group.Changed)
            {
                Config.LockDevPluginWrench = lockWrench;
                Config.Save();
            }

            if (lockWrench)
            {
                var wrenchColor = Config.DevPluginWrenchColor;
                if (MirageUi.ColorEdit4(T("config.pluginShortcut.devWrenchColor"), ref wrenchColor))
                {
                    Config.SetDevPluginWrenchColor(wrenchColor);
                    Config.Save();
                }
            }
        }
    }

    private static void CheckboxSetting(string key, bool value, Action<bool> assign)
    {
        var current = value;
        if (!MirageUi.Checkbox(T(key), ref current))
            return;

        assign(current);
        Config.Save();
    }

    private static readonly (int Columns, int Rows)[] LayoutOptions =
    [
        (1, 1),
        (1, 2),
        (2, 1),
        (2, 2),
    ];

    private void DrawLayoutSettings()
    {
        MirageUi.SubHeader(T("config.layout.title"));
        MirageUi.Text(T("config.layout.description"), MirageUi.Color.Secondary);

        Config.EnsureDefaults();
        var labels = LayoutOptions.Select(option => FormatLayoutLabel(option.Columns, option.Rows)).ToArray();
        var selected = FormatLayoutLabel(Config.LayoutBlockColumns, Config.LayoutBlockRows);
        if (!MirageUi.Dropdown(T("config.layout.size"), ref selected, labels, id: "eqpLayoutSize", allowClear: false))
            return;

        for (var i = 0; i < labels.Length; i++)
        {
            if (labels[i] != selected)
                continue;

            var option = LayoutOptions[i];
            if (!PanelLayoutApply.TryApply(option.Columns, option.Rows, out var error))
                Notifications.Warning(error);
            return;
        }
    }

    private static string FormatLayoutLabel(int blockColumns, int blockRows) =>
        $"{PanelLayout.Columns(blockColumns)}×{PanelLayout.Rows(blockRows)}";

    private void DrawContextMenuItemsSettings()
    {
        MirageUi.SubHeader(T("config.contextMenuItems.title"));
        MirageUi.Text(T("config.contextMenuItems.description"), MirageUi.Color.Secondary);

        var items = Config.ContextMenuItems;
        var changed = false;
        void Checkbox(string key, bool visible, Action<bool> assign)
        {
            var value = visible;
            if (MirageUi.Checkbox(T(key), ref value))
            {
                assign(value);
                changed = true;
            }
        }

        Checkbox("contextMenu.settings", items.IsSettingsVisible, value => items.ShowSettings = value);
        Checkbox("contextMenu.switchPage", items.IsSwitchPageVisible, value => items.ShowSwitchPage = value);
        Checkbox("contextMenu.importPage", items.IsImportPageVisible, value => items.ShowImportPage = value);
        Checkbox("contextMenu.exportPage", items.IsExportPageVisible, value => items.ShowExportPage = value);
        Checkbox("contextMenu.importNative", items.IsImportNativeVisible, value => items.ShowImportNative = value);
        Checkbox("contextMenu.edit", items.IsEditVisible, value => items.ShowEdit = value);
        Checkbox("contextMenu.collapse", items.IsCollapseVisible, value => items.ShowCollapse = value);
        Checkbox("contextMenu.lock", items.IsLockVisible, value => items.ShowLock = value);
        Checkbox("contextMenu.close", items.IsCloseVisible, value => items.ShowClose = value);

        if (changed)
            Config.Save();
    }

    private void DrawStylePage()
    {
        DrawStyleImportExportSection();
        DrawStyleLayoutSection();
        DrawStyleWindowSection();
        DrawStyleSlotSection();
        DrawStyleTooltipSection();
        DrawStylePanelUiSection();
        DrawStyleContextMenuSection();
    }

    private int _selectedStylePresetIndex;

    private void DrawStyleImportExportSection()
    {
        MirageUi.SubHeader(T("config.style.importExport"));

        MirageUi.Text(T("config.style.importExportDescription"), MirageUi.Color.Secondary);

        var buttonWidth = CalcTwoButtonWidth(T("common.export"), T("common.import"));
        if (MirageUi.PrimaryButton(T("common.export"), width: buttonWidth))
            PanelStyleImportExport.ExportToClipboard();

        ImGui.SameLine();
        if (MirageUi.SecondaryButton(T("common.import"), width: buttonWidth))
            PanelStyleImportExport.ImportFromClipboard();

        DrawStylePresetRow();
    }

    private void DrawStylePresetRow()
    {
        var presets = PanelStylePresets.All;
        if (presets.Length == 0)
        {
            MirageUi.Text(T("config.style.presetUnavailable"), MirageUi.Color.Warning);
            return;
        }

        MirageUi.Text(T("config.style.presetDescription"), MirageUi.Color.Secondary);

        _selectedStylePresetIndex = Math.Clamp(_selectedStylePresetIndex, 0, presets.Length - 1);
        var selectedPreset = presets[_selectedStylePresetIndex];

        var applyLabel = T("config.style.presetImport");
        if (MirageUi.BeginDropdown("", PanelStylePresets.GetLabel(selectedPreset), "eqpStylePreset", 200f))
        {
            for (var i = 0; i < presets.Length; i++)
            {
                var preset = presets[i];
                if (MirageUi.DropdownItem(PanelStylePresets.GetLabel(preset), i == _selectedStylePresetIndex))
                    _selectedStylePresetIndex = i;
            }

            MirageUi.EndDropdown();
        }

        ImGui.SameLine();
        if (MirageUi.PrimaryButton(applyLabel))
            PanelStylePresets.ApplyFromUi(_selectedStylePresetIndex);
    }

    private static float CalcTwoButtonWidth(string a, string b)
    {
        var framePadding = ImGui.GetStyle().FramePadding.X * 2f;
        var widest = Math.Max(ImGui.CalcTextSize(a).X, ImGui.CalcTextSize(b).X);
        return widest + framePadding + 12f;
    }

    private static void SaveStyleIfChanged(bool changed)
    {
        if (changed)
            Config.Save();
    }

    private void DrawStyleLayoutSection()
    {
        MirageUi.SubHeader(T("config.style.layout"));

        var changed = false;

        var slotSize = Config.SlotSize;
        if (MirageUi.SliderFloat(T("config.style.slotSize"), ref slotSize, 28f, 64f))
        {
            Config.SlotSize = slotSize;
            changed = true;
        }

        var slotPadding = Config.SlotPadding;
        if (MirageUi.SliderFloat(T("config.style.iconSpacing"), ref slotPadding, 0f, 32f))
        {
            Config.SlotPadding = slotPadding;
            changed = true;
        }

        var windowPadding = Config.WindowPadding;
        if (MirageUi.SliderFloat(T("config.style.windowPadding"), ref windowPadding, 0f, 32f))
        {
            Config.WindowPadding = windowPadding;
            changed = true;
        }

        SaveStyleIfChanged(changed);
    }

    private void DrawStyleWindowSection()
    {
        MirageUi.SubHeader(T("config.style.window"));

        var changed = false;

        var windowBlur = Config.WindowBlurStrength;
        if (MirageUi.SliderFloat(
                T("config.style.windowBlur"),
                ref windowBlur,
                Configuration.MinWindowBlurStrength,
                Configuration.MaxWindowBlurStrength,
                "%.1f",
                "eqpWindowBlur",
                info: T("config.style.windowBlurInfo")))
        {
            Config.SetWindowBlurStrength(windowBlur);
            changed = true;
        }

        MirageUi.Text(T("config.style.windowNormal"), MirageUi.Color.Secondary);

        var windowBg = Config.WindowBgColor;
        if (MirageUi.ColorEdit4(T("config.style.windowBg"), ref windowBg))
        {
            Config.SetWindowBgColor(windowBg);
            changed = true;
        }

        var windowBorder = Config.WindowBorderColor;
        if (MirageUi.ColorEdit4(T("config.style.windowBorder"), ref windowBorder))
        {
            Config.SetWindowBorderColor(windowBorder);
            changed = true;
        }

        var windowBorderThickness = Config.WindowBorderThickness;
        if (MirageUi.SliderFloat(
                T("config.style.borderThickness"),
                ref windowBorderThickness,
                0f,
                8f,
                id: "eqpWindowBorder"))
        {
            Config.WindowBorderThickness = windowBorderThickness;
            changed = true;
        }

        MirageUi.Text(T("config.style.windowEditMode"), MirageUi.Color.Secondary);

        var editModeWindowBg = Config.EditModeWindowBgColor;
        if (MirageUi.ColorEdit4(T("config.style.editModeBg"), ref editModeWindowBg))
        {
            Config.SetEditModeWindowBgColor(editModeWindowBg);
            changed = true;
        }

        var editModeWindowBorder = Config.EditModeWindowBorderColor;
        if (MirageUi.ColorEdit4(T("config.style.editModeBorder"), ref editModeWindowBorder))
        {
            Config.SetEditModeWindowBorderColor(editModeWindowBorder);
            changed = true;
        }

        var editModeWindowBorderThickness = Config.EditModeWindowBorderThickness;
        if (MirageUi.SliderFloat(
                T("config.style.editBorderThickness"),
                ref editModeWindowBorderThickness,
                0f,
                8f,
                id: "eqpEditModeWindowBorder"))
        {
            Config.EditModeWindowBorderThickness = editModeWindowBorderThickness;
            changed = true;
        }

        SaveStyleIfChanged(changed);
    }

    private void DrawStyleSlotSection()
    {
        MirageUi.SubHeader(T("config.style.slots"));

        var changed = false;

        var slotBg = Config.SlotBgColor;
        if (MirageUi.ColorEdit4(T("config.style.slotBg"), ref slotBg))
        {
            Config.SetSlotBgColor(slotBg);
            changed = true;
        }

        var slotDropTargetBg = Config.SlotDropTargetColor;
        if (MirageUi.ColorEdit4(T("config.style.dropTargetHighlight"), ref slotDropTargetBg))
        {
            Config.SlotDropTargetRed = slotDropTargetBg.X;
            Config.SlotDropTargetGreen = slotDropTargetBg.Y;
            Config.SlotDropTargetBlue = slotDropTargetBg.Z;
            Config.SlotDropTargetAlpha = slotDropTargetBg.W;
            changed = true;
        }

        var cornerBadge = Config.CornerBadgeColor;
        MirageUi.Text(T("config.style.cornerBadge"), MirageUi.Color.Secondary);
        if (MirageUi.ColorEdit4(T("config.style.color"), ref cornerBadge, id: "eqpCornerBadge"))
        {
            Config.SetCornerBadgeColor(cornerBadge);
            changed = true;
        }

        var cornerBadgeScale = Config.CornerBadgeScale;
        if (MirageUi.SliderFloat(
                T("config.style.cornerBadgeSize"),
                ref cornerBadgeScale,
                SlotCornerBadgeDrawer.MinScale,
                SlotCornerBadgeDrawer.MaxScale,
                id: "eqpCornerBadgeScale"))
        {
            Config.SetCornerBadgeScale(cornerBadgeScale);
            changed = true;
        }

        var slotOutline = Config.SlotOutlineColor;
        MirageUi.Text(T("config.style.slotOutline"), MirageUi.Color.Secondary);
        if (MirageUi.ColorEdit4(T("config.style.color"), ref slotOutline, id: "eqpSlotOutline"))
        {
            Config.SetSlotOutlineColor(slotOutline);
            changed = true;
        }

        var slotOutlineThickness = Config.SlotOutlineThickness;
        if (MirageUi.SliderFloat(
                T("config.style.slotOutlineThickness"),
                ref slotOutlineThickness,
                SlotOutlineDrawer.MinThickness,
                SlotOutlineDrawer.MaxThickness,
                id: "eqpSlotOutlineThickness"))
        {
            Config.SetSlotOutlineThickness(slotOutlineThickness);
            changed = true;
        }

        MirageUi.Text(T("config.style.pageShortcut"), MirageUi.Color.Secondary);

        var pageBg = Config.PageShortcutBgColor;
        if (MirageUi.ColorEdit4(T("config.style.pageShortcutBg"), ref pageBg, id: "eqpPageShortcutBg"))
        {
            Config.SetPageShortcutBgColor(pageBg);
            changed = true;
        }

        var pageText = Config.PageShortcutTextColor;
        if (MirageUi.ColorEdit4(T("config.style.pageShortcutText"), ref pageText, id: "eqpPageShortcutText"))
        {
            Config.SetPageShortcutTextColor(pageText);
            changed = true;
        }

        SaveStyleIfChanged(changed);

        SaveStyleIfChanged(DrawOverlayLabelStyles());
    }

    private void DrawStyleTooltipSection()
    {
        MirageUi.SubHeader(T("config.style.tooltip"));

        var changed = false;

        var tooltipBg = Config.TooltipBgColor;
        if (MirageUi.ColorEdit4(T("config.style.tooltipBg"), ref tooltipBg))
        {
            Config.SetTooltipBgColor(tooltipBg);
            changed = true;
        }

        var tooltipText = Config.TooltipTextColor;
        if (MirageUi.ColorEdit4(T("config.style.tooltipText"), ref tooltipText))
        {
            Config.SetTooltipTextColor(tooltipText);
            changed = true;
        }

        var tooltipTextScale = Config.TooltipTextScale;
        if (MirageUi.SliderFloat(
                T("config.style.tooltipTextSize"),
                ref tooltipTextScale,
                Configuration.MinTooltipTextScale,
                Configuration.MaxTooltipTextScale,
                id: "eqpTooltipTextScale"))
        {
            Config.SetTooltipTextScale(tooltipTextScale);
            changed = true;
        }

        var tooltipPadding = Config.TooltipPadding;
        if (MirageUi.SliderFloat(T("config.style.tooltipPadding"), ref tooltipPadding, 0f, 32f))
        {
            Config.TooltipPadding = tooltipPadding;
            changed = true;
        }

        SaveStyleIfChanged(changed);
    }

    private void DrawStylePanelUiSection()
    {
        MirageUi.SubHeader(T("config.style.panelUi"));
        DrawPanelUiSettings();
    }

    private void DrawStyleContextMenuSection()
    {
        MirageUi.SubHeader(T("config.style.contextMenu"));
        DrawContextMenuSettings();
    }

    private void DrawContextMenuSettings()
    {
        var style = Config.ContextMenu;
        style.EnsureDefaults();
        var changed = false;

        var padding = style.Padding;
        if (MirageUi.SliderFloat(T("config.contextMenu.padding"), ref padding, 0f, 16f, id: "eqpContextMenuPadding"))
        {
            style.Padding = padding;
            changed = true;
        }

        var bgColor = style.BgColor;
        if (MirageUi.ColorEdit4(T("config.contextMenu.bg"), ref bgColor, id: "eqpContextMenuBg"))
        {
            style.SetBgColor(bgColor);
            changed = true;
        }

        var textColor = style.TextColor;
        if (MirageUi.ColorEdit4(T("config.contextMenu.text"), ref textColor, id: "eqpContextMenuText"))
        {
            style.SetTextColor(textColor);
            changed = true;
        }

        var textHoverColor = style.TextHoverColor;
        if (MirageUi.ColorEdit4(T("config.contextMenu.textHover"), ref textHoverColor, id: "eqpContextMenuTextHover"))
        {
            style.SetTextHoverColor(textHoverColor);
            changed = true;
        }

        var buttonBgColor = style.ButtonBgColor;
        if (MirageUi.ColorEdit4(T("config.contextMenu.buttonBg"), ref buttonBgColor, id: "eqpContextMenuButtonBg"))
        {
            style.SetButtonBgColor(buttonBgColor);
            changed = true;
        }

        var buttonBgHoverColor = style.ButtonBgHoverColor;
        if (MirageUi.ColorEdit4(
                T("config.contextMenu.buttonBgHover"),
                ref buttonBgHoverColor,
                id: "eqpContextMenuButtonBgHover"))
        {
            style.SetButtonBgHoverColor(buttonBgHoverColor);
            changed = true;
        }

        if (changed)
            Config.Save();
    }

    private void DrawPanelUiSettings()
    {
        var style = Config.PanelUi;
        var changed = false;

        MirageUi.Text(T("config.style.panelUiDescription"), MirageUi.Color.Secondary);

        var textColor = style.TextColor;
        if (MirageUi.ColorEdit4(T("config.style.panelUiText"), ref textColor, id: "eqpPanelUiText"))
        {
            style.SetTextColor(textColor);
            changed = true;
        }

        var textHoverColor = style.TextHoverColor;
        if (MirageUi.ColorEdit4(T("config.style.panelUiTextHover"), ref textHoverColor, id: "eqpPanelUiTextHover"))
        {
            style.SetTextHoverColor(textHoverColor);
            changed = true;
        }

        var buttonBgColor = style.ButtonBgColor;
        if (MirageUi.ColorEdit4(T("config.style.panelUiButtonBg"), ref buttonBgColor, id: "eqpPanelUiButtonBg"))
        {
            style.SetButtonBgColor(buttonBgColor);
            changed = true;
        }

        var buttonBgHoverColor = style.ButtonBgHoverColor;
        if (MirageUi.ColorEdit4(
                T("config.style.panelUiButtonBgHover"),
                ref buttonBgHoverColor,
                id: "eqpPanelUiButtonBgHover"))
        {
            style.SetButtonBgHoverColor(buttonBgHoverColor);
            changed = true;
        }

        if (changed)
            Config.Save();
    }

    private const ImGuiColorEditFlags OverlayColorPickerFlags = ImGuiColorEditFlags.AlphaBar;

    private static bool DrawOverlayLabelStyles()
    {
        var changed = false;
        changed |= DrawOverlayLabelStyleBlock("cd", T("config.style.overlayCooldown"), Config.CooldownLabelStyle);
        changed |= DrawOverlayLabelStyleBlock("ch", T("config.style.overlayCharge"), Config.ChargeLabelStyle);
        changed |= DrawOverlayLabelStyleBlock("qt", T("config.style.overlayQuantity"), Config.QuantityLabelStyle);
        changed |= DrawOverlayLabelStyleBlock("mg", T("config.style.overlayMacroGear"), Config.MacroGearLabelStyle);
        return changed;
    }

    private static bool DrawOverlayLabelStyleBlock(
        string id,
        string title,
        OverlayLabelStyleConfig style)
    {
        var changed = false;

        MirageUi.Text(title, MirageUi.Color.Secondary);

        var textSize = style.TextSizeScale;
        if (MirageUi.SliderFloat(T("config.style.overlayTextSize"), ref textSize, 0.5f, 2f, id: $"{id}TextSize"))
        {
            style.TextSizeScale = textSize;
            changed = true;
        }

        var textColor = style.TextColor;
        if (MirageUi.ColorEdit4(
                T("config.style.overlayTextColor"),
                ref textColor,
                OverlayColorPickerFlags,
                id: $"{id}TextColor"))
        {
            style.SetTextColor(textColor);
            changed = true;
        }

        var edgeThickness = style.EdgeThickness;
        if (MirageUi.SliderFloat(
                T("config.style.overlayEdgeThickness"),
                ref edgeThickness,
                0f,
                4f,
                id: $"{id}EdgeThickness"))
        {
            style.EdgeThickness = edgeThickness;
            changed = true;
        }

        var edgeColor = style.EdgeColor;
        if (MirageUi.ColorEdit4(
                T("config.style.overlayEdgeColor"),
                ref edgeColor,
                OverlayColorPickerFlags,
                id: $"{id}EdgeColor"))
        {
            style.SetEdgeColor(edgeColor);
            changed = true;
        }

        return changed;
    }
}
