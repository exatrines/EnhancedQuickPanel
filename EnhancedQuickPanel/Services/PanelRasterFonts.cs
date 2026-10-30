using Dalamud.Interface;
using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.ManagedFontAtlas;

namespace EnhancedQuickPanel.Services;

/// <summary>Rasterizes tooltip and overlay-label fonts at the requested size.</summary>
internal static class PanelRasterFonts
{
    private const int MaxLabelSizes = 8;

    private static IFontAtlas? _tooltipAtlas;
    private static IFontHandle? _tooltipReady;
    private static IFontHandle? _tooltipPending;
    private static float _tooltipReadyPx = -1f;
    private static float _tooltipPendingPx = -1f;

    private static IFontAtlas? _labelAtlas;
    private static readonly Dictionary<LabelFontKey, LabelSlot> LabelSlots = new();
    private static readonly List<ILockedImFont> LabelLocks = new();
    private static int _labelLockFrame = -1;

    private readonly record struct LabelFontKey(bool Icon, int SizeMilli);

    public static IDisposable PushTooltip(float scale)
    {
        var stepped = MathF.Round(scale * 10f) / 10f;
        if (stepped <= 0f || MathF.Abs(stepped - 1f) < 0.001f)
            return NoOpDisposable.Instance;

        var sizePx = TooltipBaseSizePx() * stepped;
        if (sizePx <= 0f)
            return NoOpDisposable.Instance;

        EnsureTooltip(sizePx);
        if (_tooltipReady is { Available: true })
            return _tooltipReady.Push();

        return NoOpDisposable.Instance;
    }

    public static bool TryGetLabel(ImFontPtr source, float requestedPx, out ImFontPtr font)
    {
        font = default;
        ReleaseStaleLabelLocks();
        if (source.IsNull || requestedPx <= 1f)
            return false;

        var uiSize = ImGui.GetFontSize();
        if (uiSize <= 1f)
            return false;

        var icon = IsIconFont(source);
        if (!icon && MathF.Abs(requestedPx - uiSize) < 0.5f)
            return false;

        if (icon && MathF.Abs(requestedPx - source.FontSize) < 0.5f)
            return false;

        var sizePx = MathF.Max(1f, MathF.Round(UiBuilder.DefaultFontSizePx * (requestedPx / uiSize) * 2f) / 2f);
        var key = new LabelFontKey(icon, (int)MathF.Round(sizePx * 100f));
        var slot = EnsureLabel(key, sizePx);
        if (slot.Ready is not { Available: true } handle)
            return false;

        if (handle.TryLock(out _) is not { } locked)
            return false;

        LabelLocks.Add(locked);
        font = locked.ImFont;
        return !font.IsNull;
    }

    public static void Dispose()
    {
        _tooltipPending?.Dispose();
        _tooltipReady?.Dispose();
        _tooltipPending = null;
        _tooltipReady = null;
        _tooltipReadyPx = -1f;
        _tooltipPendingPx = -1f;
        _tooltipAtlas?.Dispose();
        _tooltipAtlas = null;

        ReleaseLabelLocks();
        foreach (var slot in LabelSlots.Values)
            slot.Dispose();

        LabelSlots.Clear();
        _labelAtlas?.Dispose();
        _labelAtlas = null;
    }

    private static void EnsureTooltip(float sizePx)
    {
        _tooltipAtlas ??= PluginServices.PluginInterface.UiBuilder.CreateFontAtlas(
            FontAtlasAutoRebuildMode.Async,
            isGlobalScaled: true,
            debugName: "EnhancedQuickPanel.Tooltip");

        if (_tooltipPending != null)
        {
            if (MathF.Abs(_tooltipPendingPx - sizePx) < 0.01f)
            {
                if (_tooltipPending.Available)
                    PromoteTooltip();
                return;
            }

            _tooltipPending.Dispose();
            _tooltipPending = null;
        }

        if (_tooltipReady != null && MathF.Abs(_tooltipReadyPx - sizePx) < 0.01f)
            return;

        _tooltipPendingPx = sizePx;
        _tooltipPending = TooltipSpec(sizePx).CreateFontHandle(_tooltipAtlas);
        _ = _tooltipAtlas.BuildFontsAsync();
    }

    private static void PromoteTooltip()
    {
        if (_tooltipPending is not { Available: true })
            return;

        _tooltipReady?.Dispose();
        _tooltipReady = _tooltipPending;
        _tooltipReadyPx = _tooltipPendingPx;
        _tooltipPending = null;
    }

    private static float TooltipBaseSizePx()
    {
        if (PluginServices.PluginInterface.UiBuilder.DefaultFontSpec is SingleFontSpec spec && spec.SizePx > 0f)
            return spec.SizePx;

        return 0f;
    }

    private static SingleFontSpec TooltipSpec(float sizePx)
    {
        var baseSpec = PluginServices.PluginInterface.UiBuilder.DefaultFontSpec as SingleFontSpec
            ?? new SingleFontSpec { FontId = DalamudDefaultFontAndFamilyId.Instance };

        return baseSpec with { SizePx = sizePx };
    }

    private static LabelSlot EnsureLabel(LabelFontKey key, float sizePx)
    {
        if (!LabelSlots.TryGetValue(key, out var slot))
        {
            slot = new LabelSlot();
            LabelSlots[key] = slot;
        }

        slot.LastFrame = ImGui.GetFrameCount();
        if (slot.Pending != null)
        {
            if (slot.Pending.Available)
                slot.Promote();

            return slot;
        }

        if (slot.Ready != null)
            return slot;

        _labelAtlas ??= PluginServices.PluginInterface.UiBuilder.CreateFontAtlas(
            FontAtlasAutoRebuildMode.Async,
            isGlobalScaled: true,
            debugName: "EnhancedQuickPanel.OverlayLabels");

        slot.Pending = _labelAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
        {
            if (key.Icon)
            {
                tk.AddFontAwesomeIconFont(new SafeFontConfig { SizePx = sizePx });
                return;
            }

            tk.AddDalamudDefaultFont(sizePx);
        }));
        _ = _labelAtlas.BuildFontsAsync();
        EvictLabel(key);
        return slot;
    }

    private static void EvictLabel(LabelFontKey keep)
    {
        if (LabelSlots.Count <= MaxLabelSizes)
            return;

        LabelFontKey? oldest = null;
        var oldestFrame = int.MaxValue;
        foreach (var (key, slot) in LabelSlots)
        {
            if (key == keep || slot.LastFrame >= oldestFrame)
                continue;

            oldest = key;
            oldestFrame = slot.LastFrame;
        }

        if (oldest is not { } drop || !LabelSlots.Remove(drop, out var removed))
            return;

        removed.Dispose();
    }

    private static unsafe bool IsIconFont(ImFontPtr font) =>
        font.Handle == UiBuilder.IconFont.Handle;

    private static void ReleaseStaleLabelLocks()
    {
        var frame = ImGui.GetFrameCount();
        if (frame == _labelLockFrame)
            return;

        ReleaseLabelLocks();
        _labelLockFrame = frame;
    }

    private static void ReleaseLabelLocks()
    {
        foreach (var locked in LabelLocks)
            locked.Dispose();

        LabelLocks.Clear();
    }

    private sealed class LabelSlot
    {
        public IFontHandle? Ready;
        public IFontHandle? Pending;
        public int LastFrame;

        public void Promote()
        {
            if (Pending is not { Available: true })
                return;

            Ready?.Dispose();
            Ready = Pending;
            Pending = null;
        }

        public void Dispose()
        {
            Pending?.Dispose();
            Ready?.Dispose();
            Pending = null;
            Ready = null;
        }
    }

    private sealed class NoOpDisposable : IDisposable
    {
        public static readonly NoOpDisposable Instance = new();

        public void Dispose()
        {
        }
    }
}
