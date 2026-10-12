using EnhancedQuickPanel.Models;
using EnhancedQuickPanel.Services;
using EnhancedQuickPanel.Services.MacroIcon;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Lumina.Excel.Sheets;
using GameAction = Lumina.Excel.Sheets.Action;

namespace EnhancedQuickPanel.UI;

// Sheet catalogs and live lists for the slot kind picker.
internal static unsafe class HotbarSlotCatalog
{
    internal enum CombatGroup
    {
        Tank = 1,
        Healer = 2,
        Melee = 3,
        PhysRanged = 4,
        MagRanged = 5,
        Crafter = 6,
        Gatherer = 7,
    }

    internal readonly record struct NamedId(uint Id, string Name, int Sort = 0);
    internal readonly record struct ItemCategory(uint Id, string Name, byte Major, byte Minor);
    internal readonly record struct Row(
        RaptureHotbarModule.HotbarSlotType Type,
        uint CommandId,
        string Name,
        uint IconId,
        byte MacroSet = 0,
        byte MacroIndex = 0,
        uint ItemCategoryId = 0,
        string SearchHint = "");

    private const byte ItemMajorOther = 7;
    internal const byte ItemMajorHousing = 8;
    internal static readonly CombatGroup[] CombatGroups = Enum.GetValues<CombatGroup>();

    private const uint EmoteCategoryGeneral = 1;
    private const uint EmoteCategorySpecial = 2;
    private const uint EmoteCategoryExpression = 3;
    private static readonly HashSet<uint> HousingCategoryIds =
    [
        57, 64, 65, 66, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 77, 78, 79, 80, 82, 95,
    ];

    internal static readonly List<NamedId> Jobs = [];
    internal static readonly Dictionary<uint, List<Row>> JobRows = [];
    internal static readonly Dictionary<uint, List<Row>> RoleRows = [];
    internal static readonly List<NamedId> EmoteCategories = [];
    internal static readonly Dictionary<uint, List<Row>> EmoteRows = [];
    internal static readonly List<NamedId> MainCommandCategories = [];
    internal static readonly Dictionary<uint, List<Row>> MainCommandRows = [];
    internal static List<Row> GeneralRows = [];
    internal static List<Row> ExtraRows = [];
    internal static List<Row> MountRows = [];
    internal static List<Row> CompanionRows = [];
    internal static List<Row> PetRows = [];
    internal static List<Row> SquadronRows = [];
    internal static List<Row> BuddyRows = [];
    internal static List<Row> PerformRows = [];
    internal static List<Row> AllActionRows = [];
    internal static List<Row> ItemRows = [];
    internal static List<ItemCategory> ItemCategories = [];
    internal static List<Row> FieldMarkers = [];
    internal static List<Row> TargetMarkers = [];

    private static bool _ready;

    internal static void EnsureReady()
    {
        if (_ready)
            return;

        BuildJobAndRoleActions();
        BuildEmotes();
        BuildMainCommands();
        GeneralRows = BuildNamedRows<GeneralAction>(
            RaptureHotbarModule.HotbarSlotType.GeneralAction,
            row => row.Name.ToString(),
            row => (uint)row.Icon);
        ExtraRows = BuildNamedRows<ExtraCommand>(
            RaptureHotbarModule.HotbarSlotType.ExtraCommand,
            row => row.Name.ToString(),
            row => (uint)row.Icon);
        MountRows = BuildNamedRows<Mount>(
            RaptureHotbarModule.HotbarSlotType.Mount,
            row => row.Singular.ToString(),
            row => (uint)row.Icon);
        CompanionRows = BuildNamedRows<Companion>(
            RaptureHotbarModule.HotbarSlotType.Companion,
            row => row.Singular.ToString(),
            row => (uint)row.Icon);
        PetRows = BuildNamedRows<PetAction>(
            RaptureHotbarModule.HotbarSlotType.PetAction,
            row => row.Name.ToString(),
            row => (uint)row.Icon);
        SquadronRows = BuildNamedRows<BgcArmyAction>(
            RaptureHotbarModule.HotbarSlotType.BgcArmyAction,
            row => row.Name.ToString(),
            row => (uint)row.Icon);
        BuddyRows = BuildNamedRows<BuddyAction>(
            RaptureHotbarModule.HotbarSlotType.BuddyAction,
            row => row.Name.ToString(),
            row => (uint)row.Icon);
        PerformRows = BuildNamedRows<Perform>(
            RaptureHotbarModule.HotbarSlotType.PerformanceInstrument,
            row => row.Name.ToString(),
            row => (uint)row.Icon);
        BuildAllActionRows();

        TargetMarkers = BuildNamedRows<Marker>(
            RaptureHotbarModule.HotbarSlotType.Marker,
            row => row.Name.ToString(),
            row => (uint)row.Icon);
        FieldMarkers = BuildNamedRows<FieldMarker>(
            RaptureHotbarModule.HotbarSlotType.FieldMarker,
            row => row.Name.ToString(),
            row => (uint)row.UiIcon);
        BuildItems();
        _ready = true;
    }

    internal static List<Row> Map(Dictionary<uint, List<Row>> map, uint id) =>
        map.TryGetValue(id, out var rows) ? rows : [];

    internal static CombatGroup GroupFromSort(int sort) => (CombatGroup)(sort / 1000);

    internal static bool HasJobGroup(CombatGroup group)
    {
        foreach (var job in Jobs)
        {
            if (GroupFromSort(job.Sort) == group)
                return true;
        }

        return false;
    }

    internal static string CombatGroupLabel(CombatGroup group) =>
        group switch
        {
            CombatGroup.Tank => T("hotbarPicker.group.tank"),
            CombatGroup.Healer => T("hotbarPicker.group.healer"),
            CombatGroup.Melee => T("hotbarPicker.group.melee"),
            CombatGroup.PhysRanged => T("hotbarPicker.group.physRanged"),
            CombatGroup.MagRanged => T("hotbarPicker.group.magRanged"),
            CombatGroup.Crafter => T("hotbarPicker.group.crafter"),
            CombatGroup.Gatherer => T("hotbarPicker.group.gatherer"),
            _ => group.ToString(),
        };

    internal static List<Row> GearSets()
    {
        var rows = new List<Row>();
        if (!GameModuleGuard.TryGetGearsetModule(out var module))
            return rows;

        for (var i = 0; i < 100; i++)
        {
            if (!module->IsValidGearset(i))
                continue;

            var entry = module->GetGearset(i);
            if (entry == null)
                continue;

            var name = entry->NameString;
            if (string.IsNullOrWhiteSpace(name))
                name = T("slot.tooltip.gearSet", i + 1);

            var probe = new PanelSlot
            {
                Kind = PanelSlotKind.Action,
                CommandType = (byte)RaptureHotbarModule.HotbarSlotType.GearSet,
                CommandId = (uint)i,
            };
            rows.Add(
                new Row(
                    RaptureHotbarModule.HotbarSlotType.GearSet,
                    (uint)i,
                    $"{i + 1}. {name}",
                    SlotIconResolver.ResolveIcon(probe).IconId));
        }

        return rows;
    }

    internal static List<Row> Macros(byte macroSet)
    {
        var rows = new List<Row>();
        if (!GameModuleGuard.TryGetMacroModule(out var module))
            return rows;

        for (byte i = 0; i < 100; i++)
        {
            try
            {
                var macro = module->GetMacro(macroSet, i);
                if (macro == null || IsMacroUnused(macro))
                    continue;

                var name = $"#{i}";
                var macroName = SeStringText.ReadPlainText(macro->Name);
                if (!string.IsNullOrWhiteSpace(macroName))
                    name = $"#{i}  {macroName}";

                var probe = new PanelSlot
                {
                    Kind = PanelSlotKind.Macro,
                    MacroSet = macroSet,
                    MacroIndex = i,
                };
                rows.Add(
                    new Row(
                        RaptureHotbarModule.HotbarSlotType.Macro,
                        MacroSlotResolver.EncodeHotbarCommandId(macroSet, i),
                        name,
                        SlotIconResolver.ResolveIcon(probe).IconId,
                        macroSet,
                        i,
                        SearchHint: MacroSearchHint(macro)));
            }
            catch (Exception ex)
            {
                PluginServices.Log.Debug($"[EQP] Macro picker read failed (set={macroSet} index={i}): {ex.Message}");
            }
        }

        return rows;
    }

    private static void BuildAllActionRows()
    {
        AllActionRows = [];
        var seen = new HashSet<(RaptureHotbarModule.HotbarSlotType Type, uint Id)>();

        void AddRange(List<Row> rows)
        {
            foreach (var row in rows)
            {
                if (!seen.Add((row.Type, row.CommandId)))
                    continue;
                AllActionRows.Add(row);
            }
        }

        foreach (var job in Jobs)
            AddRange(Map(JobRows, job.Id));
        foreach (var group in CombatGroups)
            AddRange(Map(RoleRows, (uint)group));
        foreach (var category in EmoteCategories)
            AddRange(Map(EmoteRows, category.Id));
        AddRange(GeneralRows);
        foreach (var category in MainCommandCategories)
            AddRange(Map(MainCommandRows, category.Id));
        AddRange(ExtraRows);
        AddRange(MountRows);
        AddRange(CompanionRows);
        AddRange(PetRows);
        AddRange(SquadronRows);
        AddRange(BuddyRows);
        AddRange(PerformRows);
    }

    private static void BuildJobAndRoleActions()
    {
        Jobs.Clear();
        JobRows.Clear();
        RoleRows.Clear();

        var jobSheet = PluginServices.Data.GetExcelSheet<ClassJob>();
        var actionSheet = PluginServices.Data.GetExcelSheet<GameAction>();
        var craftSheet = PluginServices.Data.GetExcelSheet<CraftAction>();
        if (jobSheet == null)
            return;

        var jobMeta = new Dictionary<uint, NamedId>();
        foreach (var job in jobSheet)
        {
            if (job.RowId == 0)
                continue;

            var name = job.Name.ToString().Trim();
            if (string.IsNullOrWhiteSpace(name))
                continue;

            jobMeta[job.RowId] = new NamedId(job.RowId, name, JobSortKey(job));
        }

        if (actionSheet != null)
        {
            foreach (var row in actionSheet)
            {
                if (!row.IsPlayerAction || row.IsPvP)
                    continue;

                var name = row.Name.ToString().Trim();
                if (string.IsNullOrWhiteSpace(name) || row.Icon == 0)
                    continue;

                var entry = new Row(
                    RaptureHotbarModule.HotbarSlotType.Action,
                    row.RowId,
                    name,
                    (uint)row.Icon);
                if (row.IsRoleAction)
                {
                    var category = row.ClassJobCategory.ValueNullable;
                    if (category == null || !TryCombatGroup(category.Value, out var group))
                        continue;

                    AddMappedRow(RoleRows, (uint)group, entry);
                }
                else
                {
                    var jobId = row.ClassJob.RowId;
                    if (jobId == 0)
                        continue;

                    AddMappedRow(JobRows, jobId, entry);
                }
            }
        }

        if (craftSheet != null)
        {
            foreach (var row in craftSheet)
            {
                var name = row.Name.ToString().Trim();
                if (string.IsNullOrWhiteSpace(name) || row.Icon == 0)
                    continue;

                var jobId = row.ClassJob.RowId;
                if (jobId == 0)
                    continue;

                AddMappedRow(
                    JobRows,
                    jobId,
                    new Row(
                        RaptureHotbarModule.HotbarSlotType.CraftAction,
                        row.RowId,
                        name,
                        (uint)row.Icon));
            }
        }

        foreach (var (id, meta) in jobMeta)
        {
            if (JobRows.ContainsKey(id))
                Jobs.Add(meta);
        }

        Jobs.Sort((a, b) => a.Sort != b.Sort ? a.Sort.CompareTo(b.Sort) : a.Id.CompareTo(b.Id));
    }

    private static int JobSortKey(ClassJob job) =>
        ((int)JobCombatGroup(job) * 1000) + (int)job.RowId;

    private static CombatGroup JobCombatGroup(ClassJob job) =>
        job.JobType switch
        {
            1 => CombatGroup.Tank,
            2 or 6 => CombatGroup.Healer,
            3 => CombatGroup.Melee,
            4 => CombatGroup.PhysRanged,
            5 => CombatGroup.MagRanged,
            _ => job.RowId switch
            {
                1 or 3 => CombatGroup.Tank,
                2 or 4 or 29 => CombatGroup.Melee,
                5 => CombatGroup.PhysRanged,
                6 => CombatGroup.Healer,
                7 or 26 => CombatGroup.MagRanged,
                16 or 17 or 18 => CombatGroup.Gatherer,
                _ => CombatGroup.Crafter,
            },
        };

    private static bool TryCombatGroup(ClassJobCategory category, out CombatGroup group)
    {
        var tank = category.GLA || category.MRD || category.PLD || category.WAR || category.DRK || category.GNB;
        var healer = category.CNJ || category.WHM || category.SCH || category.AST || category.SGE;
        var melee = category.PGL || category.LNC || category.ROG
            || category.MNK || category.DRG || category.NIN || category.SAM || category.RPR || category.VPR;
        var physRanged = category.ARC || category.BRD || category.MCH || category.DNC;
        var magRanged = category.THM || category.ACN
            || category.BLM || category.SMN || category.RDM || category.BLU || category.PCT;
        var crafter = category.CRP || category.BSM || category.ARM || category.GSM
            || category.LTW || category.WVR || category.ALC || category.CUL;
        var gatherer = category.MIN || category.BTN || category.FSH;

        group = default;
        var count = 0;
        if (tank)
        {
            group = CombatGroup.Tank;
            count++;
        }

        if (healer)
        {
            group = CombatGroup.Healer;
            count++;
        }

        if (melee)
        {
            group = CombatGroup.Melee;
            count++;
        }

        if (physRanged)
        {
            group = CombatGroup.PhysRanged;
            count++;
        }

        if (magRanged)
        {
            group = CombatGroup.MagRanged;
            count++;
        }

        if (crafter)
        {
            group = CombatGroup.Crafter;
            count++;
        }

        if (gatherer)
        {
            group = CombatGroup.Gatherer;
            count++;
        }

        return count == 1;
    }

    private static void BuildEmotes()
    {
        EmoteCategories.Clear();
        EmoteRows.Clear();
        var sheet = PluginServices.Data.GetExcelSheet<Emote>();
        if (sheet == null)
            return;

        foreach (var row in sheet)
        {
            var name = row.Name.ToString().Trim();
            if (string.IsNullOrWhiteSpace(name) || row.Icon == 0)
                continue;

            var categoryId = row.EmoteCategory.RowId;
            if (categoryId != EmoteCategorySpecial && categoryId != EmoteCategoryExpression)
                categoryId = EmoteCategoryGeneral;

            AddMappedRow(
                EmoteRows,
                categoryId,
                new Row(
                    RaptureHotbarModule.HotbarSlotType.Emote,
                    row.RowId,
                    name,
                    (uint)row.Icon));
        }

        FillCategories(EmoteCategories, EmoteRows, id =>
            id == EmoteCategoryGeneral
                ? T("hotbarPicker.emote.general")
                : PluginServices.Data.GetExcelSheet<EmoteCategory>()?.GetRowOrDefault(id)?.Name.ToString());
    }

    private static void BuildMainCommands()
    {
        MainCommandCategories.Clear();
        MainCommandRows.Clear();
        var sheet = PluginServices.Data.GetExcelSheet<MainCommand>();
        if (sheet == null)
            return;

        foreach (var row in sheet)
        {
            var name = row.Name.ToString().Trim();
            if (string.IsNullOrWhiteSpace(name) || row.Icon == 0)
                continue;

            var categoryId = row.MainCommandCategory.RowId;
            if (categoryId == 0)
                continue;

            AddMappedRow(
                MainCommandRows,
                categoryId,
                new Row(
                    RaptureHotbarModule.HotbarSlotType.MainCommand,
                    row.RowId,
                    name,
                    (uint)row.Icon));
        }

        FillCategories(MainCommandCategories, MainCommandRows, id =>
            PluginServices.Data.GetExcelSheet<MainCommandCategory>()?.GetRowOrDefault(id)?.Name.ToString());
    }

    private static void FillCategories(
        List<NamedId> dest,
        Dictionary<uint, List<Row>> rows,
        Func<uint, string?> getName)
    {
        foreach (var id in rows.Keys)
        {
            var name = getName(id)?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
                name = id.ToString();
            dest.Add(new NamedId(id, name, (int)id));
        }

        dest.Sort((a, b) => a.Id.CompareTo(b.Id));
    }

    private static void AddMappedRow(Dictionary<uint, List<Row>> map, uint key, Row row)
    {
        if (!map.TryGetValue(key, out var list))
        {
            list = [];
            map[key] = list;
        }

        list.Add(row);
    }

    private static List<Row> BuildNamedRows<T>(
        RaptureHotbarModule.HotbarSlotType type,
        Func<T, string> getName,
        Func<T, uint> getIcon)
        where T : struct, Lumina.Excel.IExcelRow<T>
    {
        var sheet = PluginServices.Data.GetExcelSheet<T>();
        if (sheet == null)
            return [];

        var rows = new List<Row>();
        foreach (var row in sheet)
        {
            var name = getName(row).Trim();
            if (string.IsNullOrWhiteSpace(name))
                continue;

            var icon = getIcon(row);
            if (icon == 0)
                continue;

            rows.Add(new Row(type, row.RowId, name, icon));
        }

        return rows;
    }

    private static void BuildItems()
    {
        ItemRows = [];
        var categories = new Dictionary<uint, ItemCategory>();
        var itemSheet = PluginServices.Data.GetExcelSheet<Item>();
        if (itemSheet != null)
        {
            foreach (var row in itemSheet)
            {
                var name = row.Name.ToString().Trim();
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                var categoryId = row.ItemUICategory.RowId;
                if (categoryId != 0 && !categories.ContainsKey(categoryId)
                    && row.ItemUICategory.ValueNullable is { } ui)
                {
                    var categoryName = ui.Name.ToString().Trim();
                    if (!string.IsNullOrWhiteSpace(categoryName))
                    {
                        categories[categoryId] = new ItemCategory(
                            categoryId,
                            categoryName,
                            ItemGroup(categoryId, ui.OrderMajor),
                            ui.OrderMinor);
                    }
                }

                ItemRows.Add(
                    new Row(
                        RaptureHotbarModule.HotbarSlotType.Item,
                        row.RowId,
                        name,
                        row.Icon,
                        ItemCategoryId: categoryId));
                if (row.CanBeHq)
                {
                    ItemRows.Add(
                        new Row(
                            RaptureHotbarModule.HotbarSlotType.Item,
                            row.RowId + InventorySlotHelper.HqItemIdOffset,
                            $"{name} HQ",
                            row.Icon,
                            ItemCategoryId: categoryId));
                }
            }
        }

        var eventSheet = PluginServices.Data.GetExcelSheet<EventItem>();
        if (eventSheet != null)
        {
            foreach (var row in eventSheet)
            {
                var name = row.Singular.ToString().Trim();
                if (string.IsNullOrWhiteSpace(name))
                    name = row.Name.ToString().Trim();
                if (string.IsNullOrWhiteSpace(name) || row.Icon == 0)
                    continue;

                ItemRows.Add(
                    new Row(
                        RaptureHotbarModule.HotbarSlotType.EventItem,
                        row.RowId,
                        name,
                        row.Icon,
                        ItemCategoryId: uint.MaxValue));
            }
        }

        ItemCategories = categories.Values
            .OrderBy(category => category.Major == ItemMajorOther ? 9 : category.Major)
            .ThenBy(category => category.Minor)
            .ThenBy(category => category.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static byte ItemGroup(uint categoryId, byte orderMajor) =>
        HousingCategoryIds.Contains(categoryId) ? ItemMajorHousing : orderMajor;

    private static bool IsMacroUnused(RaptureMacroModule.Macro* macro)
    {
        if (!string.IsNullOrWhiteSpace(SeStringText.ReadPlainText(macro->Name)))
            return false;

        for (var lineIndex = 0; lineIndex < 15; lineIndex++)
        {
            if (!macro->Lines[lineIndex].IsEmpty)
                return false;
        }

        return true;
    }

    private static string MacroSearchHint(RaptureMacroModule.Macro* macro)
    {
        if (!MacroIconResolver.TryParseMiconFromMacro(macro, out var parsed)
            || string.IsNullOrWhiteSpace(parsed.Name))
            return string.Empty;

        if (!MacroIconLookup.TryResolve(parsed.Category, parsed.Name, out var entry))
            return parsed.Name;

        var hint = parsed.Name;
        if (!string.IsNullOrWhiteSpace(entry.Name)
            && !entry.Name.Equals(parsed.Name, StringComparison.OrdinalIgnoreCase))
            hint += " " + entry.Name;
        if (!string.IsNullOrWhiteSpace(entry.Detail)
            && !entry.Detail.Equals(parsed.Name, StringComparison.OrdinalIgnoreCase)
            && !entry.Detail.Equals(entry.Name, StringComparison.OrdinalIgnoreCase))
            hint += " " + entry.Detail;
        return hint;
    }
}
