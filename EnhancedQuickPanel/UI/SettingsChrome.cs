using Dalamud.Interface;

namespace EnhancedQuickPanel.UI;

// Title-bar theme, language, and plugin page for the settings window.
internal static class SettingsChrome
{
    public static MirageWindowFeature[] Features() =>
    [
        new()
        {
            Id = MirageWindowHeader.PluginPageId,
            PageId = MirageWindowHeader.PluginPageId,
            Icon = FontAwesomeIcon.Heart,
            ShowOnTitle = true,
            TitleKind = MirageWindowFeatureKind.OpenPage,
            TitleOrder = 0,
        },
        SettingsTheme.Feature(),
        LanguageFeature(),
    ];

    public static void DrawPadded(string id, Action draw)
    {
        var pad = new Vector2(16f, 12f) * ImGuiHelpers.GlobalScale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, pad);
        var open = ImGui.BeginChild(id, ImGui.GetContentRegionAvail(), false, ImGuiWindowFlags.AlwaysUseWindowPadding);
        ImGui.PopStyleVar();
        try
        {
            if (open)
                draw();
        }
        finally
        {
            ImGui.EndChild();
        }
    }

    public static void DrawLanguagePage()
    {
        DrawPadded("##eqpLanguagePage", () =>
        {
            MirageUi.Text(T("language.title"), MirageUi.Color.Title, fontSize: MirageUi.FontSize.Large);
            var labels = new[] { T("language.en"), T("language.ja") };
            var selected = MirageUi.I18n.IsJapanese ? labels[1] : labels[0];
            if (!MirageUi.Dropdown(T("language.title"), ref selected, labels, id: "uiLanguage", allowClear: false))
                return;

            I18n.SetLanguage(selected == labels[1] ? "ja" : "en");
        });
    }

    private static MirageWindowFeature LanguageFeature() =>
        new()
        {
            Id = "language",
            PageId = MirageWindowHeader.LanguagePageId,
            Icon = FontAwesomeIcon.Language,
            Tooltip = MirageUi.I18n.Get("window.language"),
            OpenPageLabel = T("language.settings"),
            ShowOnTitle = true,
            TitleKind = MirageWindowFeatureKind.Shortcut,
            TitleOpensPage = true,
            TitleOrder = 2,
            ShowOnRail = true,
            RailWhen = MirageWindowRailWhen.Both,
            RailKind = MirageWindowFeatureKind.OpenPage,
            RailOrder = 0,
            PopupTextWidth = () =>
            {
                var english = ImGui.CalcTextSize(T("language.en")).X;
                var japanese = ImGui.CalcTextSize(T("language.ja")).X;
                return MathF.Max(english, japanese);
            },
            DrawPopup = _ =>
            {
                if (MirageWindowHeader.PopupRow(T("language.en"), !MirageUi.I18n.IsJapanese, "en"))
                    I18n.SetLanguage("en");
                if (MirageWindowHeader.PopupRow(T("language.ja"), MirageUi.I18n.IsJapanese, "ja"))
                    I18n.SetLanguage("ja");
            },
        };
}
