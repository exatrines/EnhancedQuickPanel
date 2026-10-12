using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using ClientUiState = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState;
using ClientPlayerState = FFXIVClientStructs.FFXIV.Client.Game.UI.PlayerState;

namespace EnhancedQuickPanel.UI;

// Searchable list/grid for hotbar-backed slot contents.
internal static unsafe class HotbarSlotPicker
{
    private const float IconSize = 28f;
    private const float RowHeight = 40f;
    private const float GridCellSize = 40f;
    private const ImGuiComboFlags ComboHeightFlags = ImGuiComboFlags.HeightLargest;

    private enum BrowseKind
    {
        All,
        Job,
        Role,
        Emote,
        General,
        MainCommand,
        Extra,
        Mount,
        Companion,
        Pet,
        Squadron,
        Buddy,
        Perform,
    }

    private static readonly List<int> VisibleRows = [];
    private static readonly List<int> GridRowIndices = [];

    private static PanelSlot? _boundSlot;
    private static SlotEditorContent _boundContent;
    private static string _search = string.Empty;
    private static BrowseKind _browseKind = BrowseKind.All;
    private static uint _browseFilter;
    private static uint _itemCategoryId;
    private static byte _macroSet;

    public static void DrawEmbedded(PanelSlot slot, SlotEditorContent content, bool expanded)
    {
        if (!ReferenceEquals(_boundSlot, slot) || _boundContent != content)
        {
            _boundSlot = slot;
            _boundContent = content;
            _search = string.Empty;
        }

        HotbarSlotCatalog.EnsureReady();
        ImGui.Spacing();

        var iconGrid = content is SlotEditorContent.Action
            or SlotEditorContent.FieldMarker
            or SlotEditorContent.TargetMarker;
        var hasSearch = content is not (SlotEditorContent.FieldMarker or SlotEditorContent.TargetMarker);
        if (hasSearch)
            DrawFilters(content, expanded);

        var rows = CollectRows(content);
        VisibleRows.Clear();
        for (var i = 0; i < rows.Count; i++)
        {
            if (!hasSearch || Matches(rows[i]))
                VisibleRows.Add(i);
        }

        if (iconGrid)
            DrawIconGrid(slot, rows);
        else
            DrawList(slot, rows);
    }

    private static List<HotbarSlotCatalog.Row> CollectRows(SlotEditorContent content) =>
        content switch
        {
            SlotEditorContent.Action => FilterActions(),
            SlotEditorContent.FieldMarker => HotbarSlotCatalog.FieldMarkers,
            SlotEditorContent.TargetMarker => HotbarSlotCatalog.TargetMarkers,
            SlotEditorContent.Item => FilterItems(),
            SlotEditorContent.GearSet => HotbarSlotCatalog.GearSets(),
            SlotEditorContent.Macro => HotbarSlotCatalog.Macros(_macroSet),
            _ => [],
        };

    private static List<HotbarSlotCatalog.Row> FilterActions() =>
        _browseKind switch
        {
            BrowseKind.All => HotbarSlotCatalog.AllActionRows,
            BrowseKind.Job => HotbarSlotCatalog.Map(HotbarSlotCatalog.JobRows, _browseFilter),
            BrowseKind.Role => HotbarSlotCatalog.Map(HotbarSlotCatalog.RoleRows, _browseFilter),
            BrowseKind.Emote => HotbarSlotCatalog.Map(HotbarSlotCatalog.EmoteRows, _browseFilter),
            BrowseKind.General => HotbarSlotCatalog.GeneralRows,
            BrowseKind.MainCommand => HotbarSlotCatalog.Map(HotbarSlotCatalog.MainCommandRows, _browseFilter),
            BrowseKind.Extra => HotbarSlotCatalog.ExtraRows,
            BrowseKind.Mount => HotbarSlotCatalog.MountRows,
            BrowseKind.Companion => HotbarSlotCatalog.CompanionRows,
            BrowseKind.Pet => HotbarSlotCatalog.PetRows,
            BrowseKind.Squadron => HotbarSlotCatalog.SquadronRows,
            BrowseKind.Buddy => HotbarSlotCatalog.BuddyRows,
            BrowseKind.Perform => HotbarSlotCatalog.PerformRows,
            _ => [],
        };

    private static List<HotbarSlotCatalog.Row> FilterItems()
    {
        if (_itemCategoryId == 0)
            return HotbarSlotCatalog.ItemRows;

        var filtered = new List<HotbarSlotCatalog.Row>();
        foreach (var row in HotbarSlotCatalog.ItemRows)
        {
            if (row.ItemCategoryId == _itemCategoryId)
                filtered.Add(row);
        }

        return filtered;
    }

    private static bool Matches(HotbarSlotCatalog.Row row)
    {
        if (string.IsNullOrWhiteSpace(_search))
            return true;

        var query = _search.Trim();
        if (row.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            return true;
        return !string.IsNullOrEmpty(row.SearchHint)
            && row.SearchHint.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private static void DrawFilters(SlotEditorContent content, bool expanded)
    {
        var hasCombo = content is SlotEditorContent.Action
            or SlotEditorContent.Item
            or SlotEditorContent.Macro;
        if (hasCombo)
        {
            var spacing = ImGui.GetStyle().ItemSpacing.X;
            var avail = ImGui.GetContentRegionAvail().X;
            var comboWidth = Math.Max(1f, (avail - spacing) * (expanded ? 0.25f : 0.5f));
            if (content == SlotEditorContent.Action)
                DrawActionGroupCombo(comboWidth);
            else if (content == SlotEditorContent.Item)
                DrawItemCategoryCombo(comboWidth);
            else
                DrawMacroSetCombo(comboWidth);

            ImGui.SameLine();
        }

        PanelUiPickerList.DrawSearch("##eqpHotbarPickerSearch", T("hotbarPicker.search"), ref _search);
    }

    private static void DrawActionGroupCombo(float width)
    {
        using (new PanelUiDropdownStyleScope(Config.PanelUi))
        using (PanelUiTextStyle.PushText(Config.PanelUi))
        {
            ImGui.SetNextItemWidth(width);
            if (!ImGui.BeginCombo("##eqpHotbarPickerActionGroup", BrowsePreview(), ComboHeightFlags))
                return;

            if (ImGui.Selectable(T("hotbarPicker.actionAll"), _browseKind == BrowseKind.All))
                SetBrowse(BrowseKind.All);

            DrawJobMenu();
            DrawRoleMenu();
            DrawEmoteMenu();
            DrawCommandMenu();
            DrawMountMenu();
            DrawOtherMenu();
            ImGui.EndCombo();
        }
    }

    private static void DrawJobMenu()
    {
        if (!ImGui.BeginMenu(T("hotbarPicker.menu.jobs")))
            return;

        foreach (var group in HotbarSlotCatalog.CombatGroups)
        {
            if (!HotbarSlotCatalog.HasJobGroup(group))
                continue;

            if (!ImGui.BeginMenu(HotbarSlotCatalog.CombatGroupLabel(group)))
                continue;

            foreach (var job in HotbarSlotCatalog.Jobs)
            {
                if (HotbarSlotCatalog.GroupFromSort(job.Sort) != group)
                    continue;

                if (ImGui.Selectable(job.Name, _browseKind == BrowseKind.Job && _browseFilter == job.Id))
                    SetBrowse(BrowseKind.Job, job.Id);
            }

            ImGui.EndMenu();
        }

        ImGui.EndMenu();
    }

    private static void DrawRoleMenu()
    {
        if (!ImGui.BeginMenu(T("hotbarPicker.menu.role")))
            return;

        foreach (var group in HotbarSlotCatalog.CombatGroups)
        {
            if (!HotbarSlotCatalog.RoleRows.ContainsKey((uint)group))
                continue;

            if (ImGui.Selectable(
                    HotbarSlotCatalog.CombatGroupLabel(group),
                    _browseKind == BrowseKind.Role && _browseFilter == (uint)group))
                SetBrowse(BrowseKind.Role, (uint)group);
        }

        ImGui.EndMenu();
    }

    private static void DrawEmoteMenu()
    {
        if (!ImGui.BeginMenu(T("hotbarPicker.menu.emotes")))
            return;

        foreach (var category in HotbarSlotCatalog.EmoteCategories)
        {
            if (ImGui.Selectable(category.Name, _browseKind == BrowseKind.Emote && _browseFilter == category.Id))
                SetBrowse(BrowseKind.Emote, category.Id);
        }

        ImGui.EndMenu();
    }

    private static void DrawCommandMenu()
    {
        if (!ImGui.BeginMenu(T("hotbarPicker.menu.commands")))
            return;

        if (ImGui.Selectable(T("hotbarPicker.category.general"), _browseKind == BrowseKind.General))
            SetBrowse(BrowseKind.General);

        if (ImGui.BeginMenu(T("hotbarPicker.category.mainCommand")))
        {
            foreach (var category in HotbarSlotCatalog.MainCommandCategories)
            {
                if (ImGui.Selectable(
                        category.Name,
                        _browseKind == BrowseKind.MainCommand && _browseFilter == category.Id))
                    SetBrowse(BrowseKind.MainCommand, category.Id);
            }

            ImGui.EndMenu();
        }

        if (ImGui.Selectable(T("hotbarPicker.category.extra"), _browseKind == BrowseKind.Extra))
            SetBrowse(BrowseKind.Extra);

        ImGui.EndMenu();
    }

    private static void DrawMountMenu()
    {
        if (!ImGui.BeginMenu(T("hotbarPicker.menu.mounts")))
            return;

        if (ImGui.Selectable(T("macroIcon.category.mount"), _browseKind == BrowseKind.Mount))
            SetBrowse(BrowseKind.Mount);
        if (ImGui.Selectable(T("hotbarPicker.category.companion"), _browseKind == BrowseKind.Companion))
            SetBrowse(BrowseKind.Companion);

        ImGui.EndMenu();
    }

    private static void DrawOtherMenu()
    {
        if (!ImGui.BeginMenu(T("hotbarPicker.menu.other")))
            return;

        if (ImGui.Selectable(T("macroIcon.category.pet"), _browseKind == BrowseKind.Pet))
            SetBrowse(BrowseKind.Pet);
        if (ImGui.Selectable(T("hotbarPicker.category.squadron"), _browseKind == BrowseKind.Squadron))
            SetBrowse(BrowseKind.Squadron);
        if (ImGui.Selectable(T("macroIcon.category.buddy"), _browseKind == BrowseKind.Buddy))
            SetBrowse(BrowseKind.Buddy);
        if (ImGui.Selectable(T("hotbarPicker.category.performance"), _browseKind == BrowseKind.Perform))
            SetBrowse(BrowseKind.Perform);

        ImGui.EndMenu();
    }

    private static void SetBrowse(BrowseKind kind, uint filter = 0)
    {
        _browseKind = kind;
        _browseFilter = filter;
    }

    private static string BrowsePreview() =>
        _browseKind switch
        {
            BrowseKind.All => T("hotbarPicker.actionAll"),
            BrowseKind.Job => NamedLabel(HotbarSlotCatalog.Jobs, _browseFilter),
            BrowseKind.Role => HotbarSlotCatalog.CombatGroupLabel((HotbarSlotCatalog.CombatGroup)_browseFilter),
            BrowseKind.Emote => NamedLabel(HotbarSlotCatalog.EmoteCategories, _browseFilter),
            BrowseKind.General => T("hotbarPicker.category.general"),
            BrowseKind.MainCommand => NamedLabel(HotbarSlotCatalog.MainCommandCategories, _browseFilter),
            BrowseKind.Extra => T("hotbarPicker.category.extra"),
            BrowseKind.Mount => T("macroIcon.category.mount"),
            BrowseKind.Companion => T("hotbarPicker.category.companion"),
            BrowseKind.Pet => T("macroIcon.category.pet"),
            BrowseKind.Squadron => T("hotbarPicker.category.squadron"),
            BrowseKind.Buddy => T("macroIcon.category.buddy"),
            BrowseKind.Perform => T("hotbarPicker.category.performance"),
            _ => T("slot.kind.action"),
        };

    private static string NamedLabel(List<HotbarSlotCatalog.NamedId> items, uint id)
    {
        foreach (var item in items)
        {
            if (item.Id == id)
                return item.Name;
        }

        return T("slot.kind.action");
    }

    private static void DrawItemCategoryCombo(float width)
    {
        using (new PanelUiDropdownStyleScope(Config.PanelUi))
        using (PanelUiTextStyle.PushText(Config.PanelUi))
        {
            ImGui.SetNextItemWidth(width);
            if (!ImGui.BeginCombo("##eqpHotbarPickerItemCategory", ItemCategoryLabel(_itemCategoryId), ComboHeightFlags))
                return;

            if (ImGui.Selectable(T("hotbarPicker.itemAll"), _itemCategoryId == 0))
                _itemCategoryId = 0;
            if (ImGui.Selectable(T("hotbarPicker.itemKey"), _itemCategoryId == uint.MaxValue))
                _itemCategoryId = uint.MaxValue;

            byte currentMajor = 0;
            var menuOpen = false;
            foreach (var category in HotbarSlotCatalog.ItemCategories)
            {
                if (category.Major != currentMajor)
                {
                    if (menuOpen)
                        ImGui.EndMenu();
                    currentMajor = category.Major;
                    menuOpen = ImGui.BeginMenu(ItemMajorLabel(currentMajor));
                }

                if (!menuOpen)
                    continue;

                if (ImGui.Selectable(category.Name, _itemCategoryId == category.Id))
                    _itemCategoryId = category.Id;
            }

            if (menuOpen)
                ImGui.EndMenu();

            ImGui.EndCombo();
        }
    }

    private static string ItemMajorLabel(byte major) =>
        major switch
        {
            1 => T("hotbarPicker.item.weapons"),
            2 => T("hotbarPicker.item.tools"),
            3 => T("hotbarPicker.item.armor"),
            4 => T("hotbarPicker.item.accessories"),
            5 => T("hotbarPicker.item.medicines"),
            6 => T("hotbarPicker.item.materials"),
            HotbarSlotCatalog.ItemMajorHousing => T("hotbarPicker.item.housing"),
            _ => T("hotbarPicker.item.other"),
        };

    private static void DrawMacroSetCombo(float width)
    {
        var label = _macroSet == 0 ? T("slot.kind.macroPersonal") : T("slot.kind.macroShared");
        using (new PanelUiDropdownStyleScope(Config.PanelUi))
        using (PanelUiTextStyle.PushText(Config.PanelUi))
        {
            ImGui.SetNextItemWidth(width);
            if (!ImGui.BeginCombo("##eqpHotbarPickerMacroSet", label, ComboHeightFlags))
                return;

            if (ImGui.Selectable(T("slot.kind.macroPersonal"), _macroSet == 0))
                _macroSet = 0;
            if (ImGui.Selectable(T("slot.kind.macroShared"), _macroSet == 1))
                _macroSet = 1;
            ImGui.EndCombo();
        }
    }

    private static string ItemCategoryLabel(uint id)
    {
        if (id == 0)
            return T("hotbarPicker.itemAll");
        if (id == uint.MaxValue)
            return T("hotbarPicker.itemKey");
        foreach (var category in HotbarSlotCatalog.ItemCategories)
        {
            if (category.Id == id)
                return category.Name;
        }

        return T("hotbarPicker.itemAll");
    }

    private static void DrawList(PanelSlot slot, List<HotbarSlotCatalog.Row> rows)
    {
        if (!BeginPickerChild("##eqpHotbarPickerList"))
            return;

        var rowStride = RowHeight + ImGui.GetStyle().ItemSpacing.Y;
        ImGuiClip.ClippedDraw(VisibleRows, (index, _) =>
        {
            DrawRow(slot, rows[index], index);
        }, rowStride);
        ImGui.EndChild();
    }

    private static void DrawIconGrid(PanelSlot slot, List<HotbarSlotCatalog.Row> rows)
    {
        if (!BeginPickerChild("##eqpHotbarPickerIcons"))
            return;

        DrawClippedIconRows(slot, rows);
        ImGui.EndChild();
    }

    private static bool BeginPickerChild(string id)
    {
        var open = PanelUiPickerList.Begin(id);
        if (!open)
        {
            ImGui.EndChild();
            return false;
        }

        if (VisibleRows.Count == 0)
        {
            ImGui.TextDisabled(T("hotbarPicker.empty"));
            ImGui.EndChild();
            return false;
        }

        return true;
    }

    private static void DrawClippedIconRows(PanelSlot slot, List<HotbarSlotCatalog.Row> rows)
    {
        var spacingX = ImGui.GetStyle().ItemSpacing.X;
        var spacingY = ImGui.GetStyle().ItemSpacing.Y;
        var innerWidth = ImGui.GetContentRegionAvail().X;
        var innerHeight = ImGui.GetContentRegionAvail().Y;
        var layout = MeasureIconGrid(innerWidth, innerHeight, spacingX, spacingY);

        GridRowIndices.Clear();
        for (var i = 0; i < layout.RowCount; i++)
            GridRowIndices.Add(i);

        ImGuiClip.ClippedDraw(GridRowIndices, (gridRow, _) =>
        {
            var start = gridRow * layout.Columns;
            var end = Math.Min(start + layout.Columns, VisibleRows.Count);
            for (var col = 0; col < end - start; col++)
            {
                if (col > 0)
                    ImGui.SameLine(0f, spacingX);

                var index = VisibleRows[start + col];
                DrawIconCell(slot, rows[index], index, layout.CellSize);
            }
        }, layout.RowStride);
    }

    private readonly record struct IconGridLayout(int Columns, int RowCount, float CellSize, float RowStride);

    private static IconGridLayout MeasureIconGrid(
        float innerWidth,
        float innerHeight,
        float spacingX,
        float spacingY)
    {
        var width = innerWidth;
        if (ImGui.GetScrollMaxY() <= 1f)
        {
            var trial = MeasureIconGridWidth(width, spacingX, spacingY);
            if (trial.RowCount * trial.RowStride > innerHeight)
                width = Math.Max(GridCellSize, width - ImGui.GetStyle().ScrollbarSize);
        }

        return MeasureIconGridWidth(width, spacingX, spacingY);
    }

    private static IconGridLayout MeasureIconGridWidth(float innerWidth, float spacingX, float spacingY)
    {
        var columns = Math.Max(1, (int)((innerWidth + spacingX) / (GridCellSize + spacingX)));
        var rowCount = (VisibleRows.Count + columns - 1) / columns;
        var cellSize = Math.Max(1f, (innerWidth - spacingX * (columns - 1)) / columns);
        return new IconGridLayout(columns, rowCount, cellSize, cellSize + spacingY);
    }

    private static void DrawIconCell(PanelSlot slot, HotbarSlotCatalog.Row row, int index, float cellSize)
    {
        ImGui.PushID($"eqpHotbarPickerIcon-{row.Type}-{row.CommandId}-{index}");
        ImGui.InvisibleButton("##cell", new Vector2(cellSize, cellSize));
        if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
            Assign(slot, row);

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            SetNameIdTooltip(row);

        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var drawList = ImGui.GetWindowDrawList();
        if (IsSelected(slot, row))
            drawList.AddRect(min, max, ImGui.GetColorU32(ImGuiCol.Text), 3f, ImDrawFlags.None, 2f);

        var unowned = IsUnownedCollectable(row);
        var tint = unowned
            ? ImGui.ColorConvertFloat4ToU32(new Vector4(0.5f, 0.5f, 0.5f, 1f))
            : uint.MaxValue;
        DrawTextureIcon(
            drawList,
            row,
            min + new Vector2(2f, 2f),
            max - new Vector2(2f, 2f),
            tint);
        ImGui.PopID();
    }

    private static void SetNameIdTooltip(HotbarSlotCatalog.Row row)
    {
        var tooltip = $"{row.Name}\nID: {row.CommandId}";
        if (IsUnownedCollectable(row))
            tooltip += $"\n{T("hotbarPicker.unowned")}";
        PanelUiTooltip.Show(tooltip);
    }

    private static void DrawRow(PanelSlot slot, HotbarSlotCatalog.Row row, int index)
    {
        var selected = IsSelected(slot, row);
        var id = $"##eqpHotbarPickerRow-{row.Type}-{row.CommandId}-{row.MacroSet}-{row.MacroIndex}-{index}";
        var avail = ImGui.GetContentRegionAvail().X;
        if (ImGui.Selectable(id, selected, ImGuiSelectableFlags.None, new Vector2(avail, RowHeight)))
            Assign(slot, row);

        var min = ImGui.GetItemRectMin();
        var drawList = ImGui.GetWindowDrawList();
        var iconMin = min + new Vector2(4f, (RowHeight - IconSize) * 0.5f);
        var iconMax = iconMin + new Vector2(IconSize, IconSize);
        DrawTextureIcon(drawList, row, iconMin, iconMax);

        var textX = iconMax.X + 8f - min.X;
        drawList.AddText(min + new Vector2(textX, (RowHeight - ImGui.GetTextLineHeight()) * 0.5f), ImGui.GetColorU32(ImGuiCol.Text), row.Name);
    }

    private static void DrawTextureIcon(
        ImDrawListPtr drawList,
        HotbarSlotCatalog.Row row,
        Vector2 min,
        Vector2 max,
        uint tint = uint.MaxValue)
    {
        var icon = new ResolvedSlotIcon(
            row.IconId,
            InventorySlotHelper.IsHighQuality(row.Type, row.CommandId));
        if (icon.IsValid
            && SlotTextureResolver.TryGetSlotTexture(icon, out var texture)
            && SafeTextureDraw.TryAddImage(drawList, texture, min, max, tint))
            return;

        var mark = "?";
        var markSize = ImGui.CalcTextSize(mark);
        drawList.AddText(min + (max - min - markSize) * 0.5f, ImGui.GetColorU32(ImGuiCol.TextDisabled), mark);
    }

    private static bool IsUnownedCollectable(HotbarSlotCatalog.Row row)
    {
        if (row.Type is not (RaptureHotbarModule.HotbarSlotType.Mount
            or RaptureHotbarModule.HotbarSlotType.Companion))
            return false;

        if (!GameModuleGuard.IsClientReady)
            return true;

        if (row.Type == RaptureHotbarModule.HotbarSlotType.Mount)
        {
            var playerState = ClientPlayerState.Instance();
            return playerState == null || !playerState->IsMountUnlocked(row.CommandId);
        }

        var uiState = ClientUiState.Instance();
        return uiState == null || !uiState->IsCompanionUnlocked(row.CommandId);
    }

    private static bool IsSelected(PanelSlot slot, HotbarSlotCatalog.Row row)
    {
        if (row.Type == RaptureHotbarModule.HotbarSlotType.Macro)
            return slot.Kind == PanelSlotKind.Macro
                && slot.MacroSet == row.MacroSet
                && slot.MacroIndex == row.MacroIndex;

        return slot.Kind == PanelSlotKind.Action
            && slot.CommandType == (byte)row.Type
            && slot.CommandId == row.CommandId;
    }

    private static void Assign(PanelSlot slot, HotbarSlotCatalog.Row row)
    {
        if (row.Type == RaptureHotbarModule.HotbarSlotType.Macro)
        {
            SlotDragDropHandler.ApplyHotbarSlot(
                slot,
                RaptureHotbarModule.HotbarSlotType.Macro,
                MacroSlotResolver.EncodeHotbarCommandId(row.MacroSet, row.MacroIndex));
        }
        else
            SlotDragDropHandler.ApplyHotbarSlot(slot, row.Type, row.CommandId);

        Config.Save();
    }
}
