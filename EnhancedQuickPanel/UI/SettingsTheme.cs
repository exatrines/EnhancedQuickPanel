using System.Text.Json;
using Dalamud.Interface;
using MirageUI.Theme;

namespace EnhancedQuickPanel.UI;

// MirageUI theme for the settings window. The panel overlay does not read it.
internal static class SettingsTheme
{
    private static readonly JsonSerializerOptions EnvelopeOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static bool _confirmDelete;

    public static MirageColorSettings Current { get; private set; } = MirageColorSettings.CreateWhite();

    private static bool IsBuiltin(string id) => MirageColorSettings.IsBuiltinTheme(id);

    public static SavedTheme Selected => Find(Config.SelectedThemeId) ?? Config.Themes[0];

    public static string DisplayName(SavedTheme theme) =>
        IsBuiltin(theme.Id) ? $"{theme.Name} ( Default )" : theme.Name;

    public static void Bind()
    {
        Config.Themes ??= [];
        var customs = Config.Themes.Where(theme => !IsBuiltin(theme.Id) && !string.IsNullOrWhiteSpace(theme.Id)).ToList();
        Config.Themes =
        [
            Builtin(
                MirageColorSettings.WhiteThemeId,
                "MirageUI White",
                MirageColorSettings.CreateBuiltin(MirageColorSettings.WhiteThemeId)),
            Builtin(
                MirageColorSettings.BlackThemeId,
                "MirageUI Black",
                MirageColorSettings.CreateBuiltin(MirageColorSettings.BlackThemeId)),
            .. customs,
        ];
        if (Find(Config.SelectedThemeId) == null)
        {
            Config.SelectedThemeId = MirageColorSettings.WhiteThemeId;
            Config.Save();
        }

        Apply();
    }

    public static void Select(string id)
    {
        if (Find(id) == null)
            return;

        CommitSelection(id);
    }

    public static MirageWindowFeature Feature() =>
        new()
        {
            Id = "theme",
            PageId = MirageWindowHeader.ThemePageId,
            Icon = FontAwesomeIcon.Palette,
            Tooltip = MirageUi.I18n.Get("window.theme"),
            OpenPageLabel = T("theme.settings"),
            ShowOnTitle = true,
            TitleKind = MirageWindowFeatureKind.Shortcut,
            TitleOpensPage = true,
            TitleOrder = 1,
            ShowOnRail = true,
            RailWhen = MirageWindowRailWhen.Both,
            RailKind = MirageWindowFeatureKind.OpenPage,
            RailOrder = 1,
            PopupTextWidth = () =>
            {
                var width = 0f;
                foreach (var theme in Config.Themes)
                    width = MathF.Max(width, ImGui.CalcTextSize(DisplayName(theme)).X);
                return width;
            },
            DrawPopup = _ =>
            {
                foreach (var theme in Config.Themes)
                {
                    var current = theme.Id == Config.SelectedThemeId;
                    if (MirageWindowHeader.PopupRow(DisplayName(theme), current, theme.Id) && !current)
                        Select(theme.Id);
                }
            },
        };

    public static void DrawPage()
    {
        SettingsChrome.DrawPadded("##eqpThemePage", DrawBody);
        MirageUi.Message.Draw(
            ref _confirmDelete,
            T("theme.delete.confirm"),
            Selected.Name,
            FontAwesomeIcon.ExclamationTriangle,
            new MirageMessageButton { Label = T("theme.cancel") },
            new MirageMessageButton
            {
                Label = T("theme.delete"),
                Primary = true,
                OnClick = DeleteSelected,
            });
    }

    private static void DrawBody()
    {
        MirageUi.Text(T("theme.title"), MirageUi.Color.Title, fontSize: MirageUi.FontSize.Large);
        DrawToolbar(ImGuiHelpers.GlobalScale);

        var locked = IsBuiltin(Config.SelectedThemeId);
        if (locked)
            ImGui.BeginDisabled();

        var theme = Current;
        EditColor(T("theme.main"), theme.GetColor(MirageUi.Color.Title), false, value =>
        {
            value.W = 1f;
            theme.SetColor(MirageUi.Color.Title, value);
        });
        EditColor(T("theme.accent"), theme.GetColor(MirageUi.Color.Accent), false, theme.ApplyAccent);
        EditColor(T("theme.text"), theme.GetColor(MirageUi.Color.Default), false, value =>
        {
            value.W = 1f;
            theme.SetColor(MirageUi.Color.Default, value);
        });
        EditColor(T("theme.background"), theme.WindowBg, true, value =>
        {
            theme.WindowBg = value;
            theme.TitleBg = value;
        });
        EditColor(T("theme.panels"), theme.ChromeBg, true, value => theme.ChromeBg = value);
        EditColor(T("theme.page"), theme.PageBg, true, value => theme.PageBg = value);
        EditColor(T("theme.separator"), theme.Separator, true, value => theme.Separator = value);

        var blur = theme.BlurStrength;
        if (MirageUi.SliderFloat(T("theme.blur"), ref blur, 0f, MirageColorSettings.MaxBlurStrength, "%.0f"))
        {
            theme.BlurStrength = blur;
            SaveCurrent();
        }

        var size = theme.UiFontSizePt;
        if (MirageUi.SliderFloat(T("theme.size"), ref size, 10f, 18f, "%.0f pt"))
        {
            theme.UiFontSizePt = size;
            SaveCurrent();
        }

        if (locked)
            ImGui.EndDisabled();
    }

    private static void EditColor(string label, Vector4 color, bool alpha, Action<Vector4> apply)
    {
        var flags = alpha ? ImGuiColorEditFlags.AlphaBar : ImGuiColorEditFlags.NoAlpha;
        if (!MirageUi.ColorEdit4(label, ref color, flags))
            return;

        apply(color);
        SaveCurrent();
    }

    private static void DrawToolbar(float scale)
    {
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var button = MirageUi.ResolveControlHeight();
        var trailing = button * 5f + gap * 6f + 1f;
        var dropdownWidth = MathF.Max(120f * scale, ImGui.GetContentRegionAvail().X - trailing);
        var selected = Selected;
        if (MirageUi.BeginDropdown("", DisplayName(selected), "themePick", dropdownWidth))
        {
            foreach (var theme in Config.Themes)
            {
                var current = theme.Id == Config.SelectedThemeId;
                if (ImGui.Selectable($"{DisplayName(theme)}##{theme.Id}", current) && !current)
                    Select(theme.Id);
                if (current)
                    ImGui.SetItemDefaultFocus();
            }

            MirageUi.EndDropdown();
        }

        ImGui.SameLine(0f, gap);
        if (MirageUi.IconButton(FontAwesomeIcon.Plus, id: "themeAdd", tooltip: T("theme.add")))
            Add();

        ImGui.SameLine(0f, gap);
        if (MirageUi.IconButton(FontAwesomeIcon.Copy, id: "themeDuplicate", tooltip: T("theme.duplicate")))
            DuplicateSelected();

        ImGui.SameLine(0f, gap);
        var builtin = IsBuiltin(Config.SelectedThemeId);
        if (MirageUi.IconButton(
                FontAwesomeIcon.Trash,
                id: "themeDelete",
                tooltip: T(builtin ? "theme.delete.builtin" : "theme.delete"),
                enabled: !builtin))
            _confirmDelete = true;

        ImGui.SameLine(0f, gap);
        var lineTop = ImGui.GetCursorScreenPos();
        var inset = 4f * scale;
        ImGui.GetWindowDrawList().AddLine(
            lineTop + new Vector2(0f, inset),
            lineTop + new Vector2(0f, button - inset),
            ImGui.GetColorU32(ImGuiCol.Separator));
        ImGui.Dummy(new Vector2(1f, button));

        ImGui.SameLine(0f, gap);
        if (MirageUi.IconButton(FontAwesomeIcon.FileExport, id: "themeExport", tooltip: T("theme.export")))
            ExportSelected();

        ImGui.SameLine(0f, gap);
        if (MirageUi.IconButton(FontAwesomeIcon.FileImport, id: "themeImport", tooltip: T("theme.import")))
            ImportClipboard();
    }

    private static void SaveCurrent()
    {
        var entry = Find(Config.SelectedThemeId);
        if (entry == null || IsBuiltin(entry.Id))
            return;

        entry.Json = MirageColorSettingsJson.Export(Current);
        Config.Save();
    }

    private static void Add() =>
        AddTheme("Theme", MirageColorSettingsJson.Export(MirageColorSettings.CreateWhite()));

    private static void DuplicateSelected() =>
        AddTheme(Selected.Name, MirageColorSettingsJson.Export(Current));

    private static void DeleteSelected()
    {
        if (IsBuiltin(Config.SelectedThemeId))
            return;

        var index = Config.Themes.FindIndex(theme => theme.Id == Config.SelectedThemeId);
        if (index < 0)
            return;

        Config.Themes.RemoveAt(index);
        CommitSelection(Config.Themes[Math.Max(0, index - 1)].Id);
    }

    private static void ExportSelected()
    {
        using var colors = JsonDocument.Parse(MirageColorSettingsJson.Export(Current));
        var envelope = new ThemeEnvelope
        {
            Name = Selected.Name,
            Theme = colors.RootElement.Clone(),
        };
        ImGui.SetClipboardText(JsonSerializer.Serialize(envelope, EnvelopeOptions));
    }

    private static void ImportClipboard()
    {
        var text = ImGui.GetClipboardText();
        if (string.IsNullOrWhiteSpace(text) || !TryParse(text, out var name, out var themeJson))
        {
            PluginServices.Log.Warning("Theme clipboard is empty or not a theme.");
            return;
        }

        AddTheme(name, themeJson);
    }

    private static void Apply()
    {
        var entry = Find(Config.SelectedThemeId) ?? Config.Themes[0];
        Config.SelectedThemeId = entry.Id;
        if (IsBuiltin(entry.Id))
        {
            Current = MirageColorSettings.CreateBuiltin(entry.Id);
            return;
        }

        if (MirageColorSettingsJson.TryImport(entry.Json, out var loaded))
            Current = loaded;
    }

    private static void CommitSelection(string id)
    {
        Config.SelectedThemeId = id;
        Apply();
        Config.Save();
    }

    private static SavedTheme? Find(string id) =>
        Config.Themes.Find(theme => theme.Id == id);

    private static void AddTheme(string name, string json)
    {
        var added = new SavedTheme
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = UniqueName(name),
            Json = json,
        };
        Config.Themes.Add(added);
        CommitSelection(added.Id);
    }

    private static SavedTheme Builtin(string id, string name, MirageColorSettings factory) =>
        new()
        {
            Id = id,
            Name = name,
            Json = MirageColorSettingsJson.Export(factory),
        };

    private static string UniqueName(string name)
    {
        var taken = new HashSet<string>(Config.Themes.Select(theme => theme.Name), StringComparer.Ordinal);
        var stem = string.IsNullOrWhiteSpace(name) ? "Theme" : name.Trim();
        if (!taken.Contains(stem))
            return stem;

        for (var number = 2; ; number++)
        {
            var candidate = $"{stem} {number}";
            if (!taken.Contains(candidate))
                return candidate;
        }
    }

    private static bool TryParse(string text, out string name, out string themeJson)
    {
        name = "";
        themeJson = "";
        try
        {
            var envelope = JsonSerializer.Deserialize<ThemeEnvelope>(text, EnvelopeOptions);
            if (envelope?.Theme.ValueKind == JsonValueKind.Object)
            {
                var raw = envelope.Theme.GetRawText();
                if (!MirageColorSettingsJson.TryImport(raw, out _))
                    return false;

                name = string.IsNullOrWhiteSpace(envelope.Name) ? "Theme" : envelope.Name;
                themeJson = raw;
                return true;
            }
        }
        catch (JsonException)
        {
        }

        if (!MirageColorSettingsJson.TryImport(text, out _))
            return false;

        name = "Theme";
        themeJson = text;
        return true;
    }

    private sealed class ThemeEnvelope
    {
        public string? Name { get; set; }

        public JsonElement Theme { get; set; }
    }
}
