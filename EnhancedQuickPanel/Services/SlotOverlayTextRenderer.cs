using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using EnhancedQuickPanel.Models;

namespace EnhancedQuickPanel.Services;

/// <summary>Draws overlay label text and the macro gear icon on a slot.</summary>
internal static class SlotOverlayTextRenderer
{
    private readonly record struct LabelFont(ImFontPtr Font, float Size, bool Rasterized);

    private static readonly Vector2[] EdgeOffsets =
    [
        new(1f, 0f),
        new(-1f, 0f),
        new(0f, 1f),
        new(0f, -1f),
        new(0.707f, 0.707f),
        new(-0.707f, 0.707f),
        new(0.707f, -0.707f),
        new(-0.707f, -0.707f),
    ];

    public static Vector2 MeasureTextSize(string text, ImFontPtr font, float fontSize, float letterSpacing)
    {
        if (string.IsNullOrEmpty(text))
            return Vector2.Zero;

        var labelFont = Resolve(font, fontSize);
        if (Math.Abs(letterSpacing) < 0.001f)
            return Measure(labelFont, text);

        var width = 0f;
        var height = 0f;
        for (var i = 0; i < text.Length; i++)
        {
            var charSize = Measure(labelFont, text[i].ToString());
            if (i > 0)
                width += letterSpacing;

            width += charSize.X;
            height = Math.Max(height, charSize.Y);
        }

        return new Vector2(width, height);
    }

    public static void Draw(
        ImDrawListPtr drawList,
        ImFontPtr font,
        float fontSize,
        Vector2 pos,
        string text,
        OverlayLabelStyleConfig style,
        float letterSpacing,
        bool isGrayedOut = false)
    {
        if (string.IsNullOrEmpty(text))
            return;

        var labelFont = Resolve(font, fontSize);
        var textColor = ToColorU32(ApplyGray(style.TextColor, isGrayedOut));
        var edgeColor = ToColorU32(ApplyGray(style.EdgeColor, isGrayedOut));

        if (style.EdgeThickness > 0.01f && style.EdgeColor.W > 0f)
        {
            foreach (var offset in EdgeOffsets)
            {
                DrawTextLayer(
                    drawList,
                    labelFont,
                    pos + offset * style.EdgeThickness,
                    text,
                    edgeColor,
                    letterSpacing);
            }
        }

        DrawTextLayer(drawList, labelFont, pos, text, textColor, letterSpacing);
    }

    private static LabelFont Resolve(ImFontPtr source, float requestedSize)
    {
        if (!PanelRasterFonts.TryGetLabel(source, requestedSize, out var sharp))
            return new LabelFont(source, requestedSize, false);

        return new LabelFont(sharp, sharp.FontSize, true);
    }

    private static void DrawTextLayer(
        ImDrawListPtr drawList,
        LabelFont labelFont,
        Vector2 pos,
        string text,
        uint color,
        float letterSpacing)
    {
        if (Math.Abs(letterSpacing) < 0.001f)
        {
            drawList.AddText(labelFont.Font, labelFont.Size, pos, color, text);
            return;
        }

        var x = pos.X;
        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i].ToString();
            drawList.AddText(labelFont.Font, labelFont.Size, new Vector2(x, pos.Y), color, character);
            x += Measure(labelFont, character).X + letterSpacing;
        }
    }

    private static Vector2 Measure(LabelFont labelFont, string text)
    {
        if (!labelFont.Rasterized)
            return ImGui.CalcTextSize(text) * (labelFont.Size / ImGui.GetFontSize());

        using (ImRaii.PushFont(labelFont.Font))
            return ImGui.CalcTextSize(text);
    }

    private static Vector4 ApplyGray(Vector4 color, bool isGrayedOut) =>
        isGrayedOut
            ? new Vector4(color.X * 0.5f, color.Y * 0.5f, color.Z * 0.5f, color.W)
            : color;

    private static uint ToColorU32(Vector4 color) =>
        ImGui.ColorConvertFloat4ToU32(color);
}
