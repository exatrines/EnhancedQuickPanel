using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;
using Newtonsoft.Json;

namespace EnhancedQuickPanel;

/// <summary>Persisted plugin settings: pages, slots, styles, display mode, and context-menu options.</summary>
public sealed class Configuration
{
    public const string FileName = "DefaultConfig.json";
    public const int CurrentConfigVersion = 1;
    public const int GridSize = PanelLayout.BlockSize;
    public const int MinPageCount = 4;
    public const int NativePageCount = 4;
    public const int NativeSlotsPerPage = GridSize * GridSize;

    public void Save() => ConfigurationStore.SaveActive(this);

    public int ConfigVersion { get; set; } = CurrentConfigVersion;

    public string UiLanguage { get; set; } = "client";

    public string SelectedThemeId { get; set; } = "mirageui-white";

    public List<SavedTheme> Themes { get; set; } = [];

    public bool Enabled { get; set; } = true;

    public bool IsCollapsed { get; set; }

    public PanelDisplayMode DisplayMode { get; set; } = PanelDisplayMode.PluginOnly;

    public bool ShowEditButton { get; set; }

    public bool ShowCollapseButton { get; set; } = true;

    public bool ShowLockButton { get; set; }

    [JsonProperty("ExpandToLeft")]
    public bool CollapseButtonOnRight { get; set; }

    public bool EditButtonOnRight { get; set; } = true;

    public bool LockButtonOnRight { get; set; } = true;

    public bool PageEditorOnRight { get; set; }

    public bool SlotEditorOnRight { get; set; } = true;

    public bool ShowPageName { get; set; } = true;

    public bool SwitchPageOnPageNameWheel { get; set; } = true;

    public bool SwitchPageOnPanelWheel { get; set; }

    public bool PluginMiddleClickTogglesEnabled { get; set; } = true;

    public bool PluginRightClickOpensSlotMenu { get; set; } = true;

    public bool LockDevPluginWrench { get; set; }

    public int LayoutBlockColumns { get; set; } = 1;

    public int LayoutBlockRows { get; set; } = 1;

    public int GridColumns => PanelLayout.Columns(LayoutBlockColumns);

    public int GridRows => PanelLayout.Rows(LayoutBlockRows);

    public int SlotsPerPage => GridColumns * GridRows;

    public float ComputeGridWidth() =>
        PanelLayout.ComputeSpan(GridColumns, SlotSize, SlotPadding);

    public float ComputeGridHeight() =>
        PanelLayout.ComputeSpan(GridRows, SlotSize, SlotPadding);

    public bool ShowPageSelectorPopup { get; set; } = true;

    public bool ShowEmptySlotBorder { get; set; } = true;

    public float OverlayPosX { get; set; } = 200f;

    public float OverlayPosY { get; set; } = 200f;

    public bool OverlayLocked { get; set; }

    public bool DisableOverlayDragFromItems { get; set; }

    public float SlotSize { get; set; } = 40f;

    public float SlotPadding { get; set; } = 2f;

    public float WindowPadding { get; set; } = 15f;

    public const float MinWindowBlurStrength = 0f;

    public const float MaxWindowBlurStrength = 8f;

    public float WindowBlurStrength { get; set; }

    public float WindowBgRed { get; set; }

    public float WindowBgGreen { get; set; }

    public float WindowBgBlue { get; set; }

    public float WindowBgAlpha { get; set; } = 0.1f;

    public float SlotBgRed { get; set; } = 0.24f;

    public float SlotBgGreen { get; set; } = 0.24f;

    public float SlotBgBlue { get; set; } = 0.25f;

    public float SlotBgAlpha { get; set; } = 0.1f;

    public float SlotDropTargetRed { get; set; } = 0.45f;

    public float SlotDropTargetGreen { get; set; } = 0.62f;

    public float SlotDropTargetBlue { get; set; } = 0.28f;

    public float SlotDropTargetAlpha { get; set; } = 0.55f;

    public float CornerBadgeRed { get; set; } = 1f;

    public float CornerBadgeGreen { get; set; } = 1f;

    public float CornerBadgeBlue { get; set; } = 1f;

    public float CornerBadgeAlpha { get; set; } = 1f;

    public float CornerBadgeScale { get; set; } = 1f;

    public float DevPluginWrenchRed { get; set; } = 1f;

    public float DevPluginWrenchGreen { get; set; } = 0.84f;

    public float DevPluginWrenchBlue { get; set; } = 0.2f;

    public float DevPluginWrenchAlpha { get; set; } = 1f;

    public float SlotOutlineRed { get; set; } = 1f;

    public float SlotOutlineGreen { get; set; } = 0.85f;

    public float SlotOutlineBlue { get; set; } = 0.4f;

    public float SlotOutlineAlpha { get; set; } = 1f;

    public float SlotOutlineThickness { get; set; } = 2f;

    public const float PageShortcutBgChannel = 61f / 255f;

    public const float PageShortcutBgAlphaDefault = 26f / 255f;

    public float PageShortcutBgRed { get; set; } = PageShortcutBgChannel;

    public float PageShortcutBgGreen { get; set; } = PageShortcutBgChannel;

    public float PageShortcutBgBlue { get; set; } = PageShortcutBgChannel;

    public float PageShortcutBgAlpha { get; set; } = PageShortcutBgAlphaDefault;

    public float PageShortcutTextRed { get; set; } = 1f;

    public float PageShortcutTextGreen { get; set; } = 1f;

    public float PageShortcutTextBlue { get; set; } = 1f;

    public float PageShortcutTextAlpha { get; set; } = 1f;

    public float SelectedSlotBorderRed { get; set; } = 0.26f;

    public float SelectedSlotBorderGreen { get; set; } = 0.59f;

    public float SelectedSlotBorderBlue { get; set; } = 0.98f;

    public float SelectedSlotBorderAlpha { get; set; } = 1f;

    public float TooltipBgRed { get; set; } = 0.08f;

    public float TooltipBgGreen { get; set; } = 0.08f;

    public float TooltipBgBlue { get; set; } = 0.08f;

    public float TooltipBgAlpha { get; set; } = 0.9f;

    public float TooltipTextRed { get; set; } = 1f;

    public float TooltipTextGreen { get; set; } = 1f;

    public float TooltipTextBlue { get; set; } = 1f;

    public float TooltipTextAlpha { get; set; } = 1f;

    public float TooltipPadding { get; set; } = 8f;

    public const float MinTooltipTextScale = 0.5f;

    public const float MaxTooltipTextScale = 2f;

    public float TooltipTextScale { get; set; } = 1f;

    public ContextMenuStyleConfig ContextMenu { get; set; } = ContextMenuStyleConfig.CreateDefault();

    public ContextMenuItemsConfig ContextMenuItems { get; set; } = ContextMenuItemsConfig.CreateDefault();

    public OverlayLabelStyleConfig CooldownLabelStyle { get; set; } = OverlayLabelStyleConfig.CreateDefaultText();

    public OverlayLabelStyleConfig ChargeLabelStyle { get; set; } = OverlayLabelStyleConfig.CreateDefaultText();

    public OverlayLabelStyleConfig QuantityLabelStyle { get; set; } = OverlayLabelStyleConfig.CreateDefaultText();

    public OverlayLabelStyleConfig MacroGearLabelStyle { get; set; } = OverlayLabelStyleConfig.CreateDefaultMacroGear();

    public PageBarButtonStyleConfig PageBarButtons { get; set; } = PageBarButtonStyleConfig.CreateDefault();

    public PanelUiStyleConfig PanelUi { get; set; } = PanelUiStyleConfig.CreateDefault();

    public float EditModeWindowBgRed { get; set; }

    public float EditModeWindowBgGreen { get; set; }

    public float EditModeWindowBgBlue { get; set; }

    public float EditModeWindowBgAlpha { get; set; } = 0.1f;

    public float WindowBorderRed { get; set; } = 1f;

    public float WindowBorderGreen { get; set; } = 1f;

    public float WindowBorderBlue { get; set; } = 1f;

    public float WindowBorderAlpha { get; set; } = 0.35f;

    public float WindowBorderThickness { get; set; } = 1f;

    public float EditModeWindowBorderRed { get; set; } = 1f;

    public float EditModeWindowBorderGreen { get; set; } = 1f;

    public float EditModeWindowBorderBlue { get; set; } = 1f;

    public float EditModeWindowBorderAlpha { get; set; } = 0.55f;

    public float EditModeWindowBorderThickness { get; set; } = 1f;

    public Vector4 WindowBgColor => new(WindowBgRed, WindowBgGreen, WindowBgBlue, WindowBgAlpha);

    public Vector4 SlotBgColor => new(SlotBgRed, SlotBgGreen, SlotBgBlue, SlotBgAlpha);

    public Vector4 SlotDropTargetColor =>
        new(SlotDropTargetRed, SlotDropTargetGreen, SlotDropTargetBlue, SlotDropTargetAlpha);

    public Vector4 CornerBadgeColor =>
        new(CornerBadgeRed, CornerBadgeGreen, CornerBadgeBlue, CornerBadgeAlpha);

    public Vector4 DevPluginWrenchColor =>
        new(DevPluginWrenchRed, DevPluginWrenchGreen, DevPluginWrenchBlue, DevPluginWrenchAlpha);

    public Vector4 SlotOutlineColor =>
        new(SlotOutlineRed, SlotOutlineGreen, SlotOutlineBlue, SlotOutlineAlpha);

    public Vector4 PageShortcutBgColor =>
        new(PageShortcutBgRed, PageShortcutBgGreen, PageShortcutBgBlue, PageShortcutBgAlpha);

    public Vector4 PageShortcutTextColor =>
        new(PageShortcutTextRed, PageShortcutTextGreen, PageShortcutTextBlue, PageShortcutTextAlpha);

    public Vector4 SelectedSlotBorderColor =>
        new(SelectedSlotBorderRed, SelectedSlotBorderGreen, SelectedSlotBorderBlue, SelectedSlotBorderAlpha);

    public Vector4 TooltipBgColor => new(TooltipBgRed, TooltipBgGreen, TooltipBgBlue, TooltipBgAlpha);

    public Vector4 TooltipTextColor => new(TooltipTextRed, TooltipTextGreen, TooltipTextBlue, TooltipTextAlpha);

    public Vector4 EditModeWindowBgColor =>
        new(EditModeWindowBgRed, EditModeWindowBgGreen, EditModeWindowBgBlue, EditModeWindowBgAlpha);

    public Vector4 WindowBorderColor =>
        new(WindowBorderRed, WindowBorderGreen, WindowBorderBlue, WindowBorderAlpha);

    public Vector4 EditModeWindowBorderColor =>
        new(EditModeWindowBorderRed, EditModeWindowBorderGreen, EditModeWindowBorderBlue, EditModeWindowBorderAlpha);

    public void SetWindowBlurStrength(float strength) =>
        WindowBlurStrength = Math.Clamp(strength, MinWindowBlurStrength, MaxWindowBlurStrength);

    public void SetWindowBgColor(Vector4 color)
    {
        WindowBgRed = color.X;
        WindowBgGreen = color.Y;
        WindowBgBlue = color.Z;
        WindowBgAlpha = color.W;
    }

    public void SetSlotBgColor(Vector4 color)
    {
        SlotBgRed = color.X;
        SlotBgGreen = color.Y;
        SlotBgBlue = color.Z;
        SlotBgAlpha = color.W;
    }

    public void SetCornerBadgeColor(Vector4 color)
    {
        CornerBadgeRed = color.X;
        CornerBadgeGreen = color.Y;
        CornerBadgeBlue = color.Z;
        CornerBadgeAlpha = color.W;
    }

    public void SetCornerBadgeScale(float scale) =>
        CornerBadgeScale = scale <= 0f
            ? 1f
            : Math.Clamp(scale, SlotCornerBadgeDrawer.MinScale, SlotCornerBadgeDrawer.MaxScale);

    public void SetDevPluginWrenchColor(Vector4 color)
    {
        DevPluginWrenchRed = color.X;
        DevPluginWrenchGreen = color.Y;
        DevPluginWrenchBlue = color.Z;
        DevPluginWrenchAlpha = color.W;
    }

    public void SetSlotOutlineColor(Vector4 color)
    {
        SlotOutlineRed = color.X;
        SlotOutlineGreen = color.Y;
        SlotOutlineBlue = color.Z;
        SlotOutlineAlpha = color.W;
    }

    public void SetSlotOutlineThickness(float thickness) =>
        SlotOutlineThickness = Math.Clamp(
            thickness,
            SlotOutlineDrawer.MinThickness,
            SlotOutlineDrawer.MaxThickness);

    public void SetPageShortcutBgColor(Vector4 color)
    {
        PageShortcutBgRed = color.X;
        PageShortcutBgGreen = color.Y;
        PageShortcutBgBlue = color.Z;
        PageShortcutBgAlpha = color.W;
    }

    public void SetPageShortcutTextColor(Vector4 color)
    {
        PageShortcutTextRed = color.X;
        PageShortcutTextGreen = color.Y;
        PageShortcutTextBlue = color.Z;
        PageShortcutTextAlpha = color.W;
    }

    public void SetTooltipBgColor(Vector4 color)
    {
        TooltipBgRed = color.X;
        TooltipBgGreen = color.Y;
        TooltipBgBlue = color.Z;
        TooltipBgAlpha = color.W;
    }

    public void SetTooltipTextColor(Vector4 color)
    {
        TooltipTextRed = color.X;
        TooltipTextGreen = color.Y;
        TooltipTextBlue = color.Z;
        TooltipTextAlpha = color.W;
    }

    public void SetTooltipTextScale(float scale) =>
        TooltipTextScale = Math.Clamp(scale, MinTooltipTextScale, MaxTooltipTextScale);

    public void SetEditModeWindowBgColor(Vector4 color)
    {
        EditModeWindowBgRed = color.X;
        EditModeWindowBgGreen = color.Y;
        EditModeWindowBgBlue = color.Z;
        EditModeWindowBgAlpha = color.W;
    }

    public void SetWindowBorderColor(Vector4 color)
    {
        WindowBorderRed = color.X;
        WindowBorderGreen = color.Y;
        WindowBorderBlue = color.Z;
        WindowBorderAlpha = color.W;
    }

    public void SetEditModeWindowBorderColor(Vector4 color)
    {
        EditModeWindowBorderRed = color.X;
        EditModeWindowBorderGreen = color.Y;
        EditModeWindowBorderBlue = color.Z;
        EditModeWindowBorderAlpha = color.W;
    }

    public List<PanelPage> Pages { get; set; } = CreateDefaultPages();

    public static Configuration CreateNew()
    {
        var config = new Configuration { ConfigVersion = CurrentConfigVersion };
        config.FillMissing();
        config.Validate();
        return config;
    }

    public static List<PanelPage> CreateDefaultPages() =>
        CreateDefaultPages(NativeSlotsPerPage);

    public static List<PanelPage> CreateDefaultPages(int slotCount)
    {
        var pages = new List<PanelPage>(MinPageCount);
        for (var i = 0; i < MinPageCount; i++)
            pages.Add(CreateEmptyPage(slotCount, T("page.defaultName", i + 1)));

        return pages;
    }

    public void EnsureDefaults()
    {
        FillMissing();
        Validate();
    }

    public void FillMissing()
    {
        Pages ??= CreateDefaultPages(SlotsPerPage);

        if (Pages.Count == 0)
            Pages.Add(CreateEmptyPage(SlotsPerPage, T("page.defaultName", 1)));

        var pageIds = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < Pages.Count; i++)
        {
            FillPageSlots(Pages[i], SlotsPerPage);
            if (string.IsNullOrWhiteSpace(Pages[i].Name))
                Pages[i].Name = T("page.defaultName", i + 1);
            if (string.IsNullOrWhiteSpace(Pages[i].Id) || !pageIds.Add(Pages[i].Id))
            {
                Pages[i].Id = Guid.NewGuid().ToString("N");
                pageIds.Add(Pages[i].Id);
            }
        }

        CooldownLabelStyle ??= OverlayLabelStyleConfig.CreateDefaultText();
        ChargeLabelStyle ??= OverlayLabelStyleConfig.CreateDefaultText();
        QuantityLabelStyle ??= OverlayLabelStyleConfig.CreateDefaultText();
        MacroGearLabelStyle ??= OverlayLabelStyleConfig.CreateDefaultMacroGear();
        PageBarButtons ??= PageBarButtonStyleConfig.CreateDefault();
        PanelUi ??= PanelUiStyleConfig.FromPageBarStyle(PageBarButtons);
        ContextMenu ??= ContextMenuStyleConfig.CreateDefault();
        ContextMenuItems ??= ContextMenuItemsConfig.CreateDefault();
    }

    public void Validate()
    {
        if (DisplayMode != PanelDisplayMode.NativeOnly && DisplayMode != PanelDisplayMode.PluginOnly)
            DisplayMode = PanelDisplayMode.PluginOnly;

        LayoutBlockColumns = PanelLayout.ClampBlocks(LayoutBlockColumns);
        LayoutBlockRows = PanelLayout.ClampBlocks(LayoutBlockRows);

        ContextMenu?.EnsureDefaults();

        SetSlotOutlineThickness(SlotOutlineThickness);
        SetCornerBadgeScale(CornerBadgeScale);
        SetTooltipTextScale(TooltipTextScale);
        SetWindowBlurStrength(WindowBlurStrength);

        if (Pages is null)
            return;

        foreach (var page in Pages)
        {
            if (page.Slots is null)
                continue;

            foreach (var slot in page.Slots)
                slot.Sanitize();
        }
    }

    public void AddPage(string? name = null)
    {
        EnsureDefaults();
        var pageName = string.IsNullOrWhiteSpace(name)
            ? GetNextPageName()
            : name.Trim();
        Pages.Add(CreateEmptyPage(SlotsPerPage, pageName));
    }

    public string GetNextPageName()
    {
        EnsureDefaults();

        return T("page.defaultName", Pages.Count + 1);
    }

    public bool CanRemovePage(int pageIndex) =>
        pageIndex >= 0 && pageIndex < Pages.Count && Pages.Count > 1;

    public bool TryRemovePage(int pageIndex)
    {
        if (!CanRemovePage(pageIndex))
            return false;

        Pages.RemoveAt(pageIndex);
        return true;
    }

    public static PanelPage CreateEmptyPage(int slotCount, string? name = null)
    {
        var page = new PanelPage
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = name ?? string.Empty,
        };

        FillPageSlots(page, slotCount);
        return page;
    }

    private static void FillPageSlots(PanelPage page, int slotCount)
    {
        page.Slots ??= [];
        while (page.Slots.Count < slotCount)
            page.Slots.Add(new PanelSlot());
    }
}

public sealed class SavedTheme
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Json { get; set; } = string.Empty;
}
