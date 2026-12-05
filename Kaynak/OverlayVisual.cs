using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace MorPulse;

internal sealed record OverlaySnapshot(
    float? CpuTemp,
    float? CpuLoad,
    float? CpuPower,
    float? GpuTemp,
    float? GpuLoad,
    float? GpuPower,
    float? GpuVramUsed,
    float? GpuVramTotal,
    int? Fps,
    int? Low1Percent,
    int? Low01Percent,
    double? FrameTimeMs,
    double[]? RecentFrameTimesMs);

internal sealed class OverlayVisual : IDisposable
{
    private static readonly Color AccentPurple = Color.FromArgb(0x9D, 0x7C, 0xF4);
    private static readonly Color SpikeAmber = Color.FromArgb(0xF5, 0x9E, 0x0B);
    private static readonly Color SpikeRose = Color.FromArgb(0xF4, 0x3F, 0x5E);

    private const int AccentBarWidth = 2;
    private const int HorizontalHeight = 52;
    private const int HorizontalGraphWidth = 110;
    private const int DefaultColumnWidth = 84;
    private const int VramColumnWidth = 104;
    private const int PowerColumnWidth = 152;
    private const int Low01ColumnWidth = 90;

    private const int VerticalWidth = 220;
    private const int VerticalPaddingY = 6;
    private const int VerticalRowHeight = 22;
    private const int VerticalGraphHeight = 44;

    private const int MinimalHeight = 30;
    private const int MinimalGraphWidth = 88;
    private const int MinimalPaddingX = 10;
    private const int MinimalItemGap = 12;

    private readonly Font caption = new("Segoe UI Semibold", 10, GraphicsUnit.Pixel);
    private readonly Font number = new("Segoe UI Semibold", 19, GraphicsUnit.Pixel);
    private readonly Font compactValue = new("Segoe UI Semibold", 14, GraphicsUnit.Pixel);
    private readonly Font verticalLabel = new("Segoe UI Semibold", 11, GraphicsUnit.Pixel);
    private readonly Font verticalValue = new("Segoe UI Semibold", 13, GraphicsUnit.Pixel);
    private readonly Font graphLabel = new("Segoe UI Semibold", 8.5f, GraphicsUnit.Pixel);

    private readonly record struct MetricItem(string Label, string Value, Color Color, int ColumnWidth, bool CompactFont = false);

    public static Size ScaledSize(OverlayPreferences preferences, float dpiScale, Size available)
    {
        if (!preferences.HasContent || available.Width <= 0 || available.Height <= 0)
            return Size.Empty;

        Size logical = LogicalSize(preferences);
        if (logical.IsEmpty)
            return Size.Empty;

        float scale = Math.Min(preferences.SizePercent / 100f * dpiScale,
            Math.Min(available.Width / (float)logical.Width, available.Height / (float)logical.Height));
        return new Size(Math.Max(1, (int)Math.Round(logical.Width * scale)), Math.Max(1, (int)Math.Round(logical.Height * scale)));
    }

    public void Draw(Graphics graphics, Rectangle bounds, OverlayPreferences preferences,
        float? cpu, float? gpu, int? fps, ThresholdSettings thresholds,
        int? low1Percent = null, double? frameTimeMs = null)
    {
        var snapshot = new OverlaySnapshot(
            cpu, null, null,
            gpu, null, null, null, null,
            fps, low1Percent, null, frameTimeMs, null);
        Draw(graphics, bounds, preferences, snapshot, thresholds);
    }

    public void Draw(Graphics graphics, Rectangle bounds, OverlayPreferences preferences,
        OverlaySnapshot snapshot, ThresholdSettings thresholds)
    {
        if (!preferences.HasContent || bounds.IsEmpty)
            return;

        Size logical = LogicalSize(preferences);
        if (logical.IsEmpty)
            return;

        GraphicsState previous = graphics.Save();
        try
        {
            graphics.TranslateTransform(bounds.X, bounds.Y);
            graphics.ScaleTransform(bounds.Width / (float)logical.Width, bounds.Height / (float)logical.Height);
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            Color foreground = preferences.TextColor;
            using var background = new SolidBrush(preferences.BackgroundColor);
            using var accentBrush = new SolidBrush(AccentPurple);
            using var border = new Pen(Color.FromArgb(68, foreground));
            using var captionBrush = new SolidBrush(Color.FromArgb(192, foreground));

            graphics.FillRectangle(background, 0, 0, logical.Width, logical.Height);
            graphics.FillRectangle(accentBrush, 0, 0, AccentBarWidth, logical.Height);
            graphics.DrawRectangle(border, 0.5f, 0.5f, logical.Width - 1, logical.Height - 1);

            switch (preferences.Layout)
            {
                case OverlayLayout.Vertical:
                    DrawVertical(graphics, logical, preferences, snapshot, thresholds, foreground, border, captionBrush);
                    break;
                case OverlayLayout.Minimal:
                    DrawMinimal(graphics, logical, preferences, snapshot, thresholds, foreground, border, captionBrush);
                    break;
                default:
                    DrawHorizontal(graphics, logical, preferences, snapshot, thresholds, foreground, border, captionBrush);
                    break;
            }
        }
        finally
        {
            graphics.Restore(previous);
        }
    }

    private void DrawHorizontal(Graphics graphics, Size logical, OverlayPreferences preferences,
        OverlaySnapshot snapshot, ThresholdSettings thresholds, Color foreground, Pen border, Brush captionBrush)
    {
        List<MetricItem> items = BuildMetrics(preferences, snapshot, thresholds, foreground);
        using var center = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter
        };

        int left = AccentBarWidth;
        for (int i = 0; i < items.Count; i++)
        {
            MetricItem item = items[i];
            if (i > 0)
                graphics.DrawLine(border, left, 10, left, HorizontalHeight - 10);

            using var valueBrush = new SolidBrush(item.Color);
            graphics.DrawString(item.Label, caption, captionBrush, new RectangleF(left, 6, item.ColumnWidth, 14), center);
            Font valueFont = item.CompactFont ? compactValue : number;
            graphics.DrawString(item.Value, valueFont, valueBrush, new RectangleF(left, 20, item.ColumnWidth, 26), center);
            left += item.ColumnWidth;
        }

        if (preferences.ShowFrametimeGraph)
        {
            if (items.Count > 0)
                graphics.DrawLine(border, left, 8, left, HorizontalHeight - 8);
            var graphRect = new RectangleF(left + 6, 7, HorizontalGraphWidth - 12, HorizontalHeight - 14);
            DrawFrametimeGraph(graphics, graphRect, snapshot.RecentFrameTimesMs, foreground);
        }
    }

    private void DrawVertical(Graphics graphics, Size logical, OverlayPreferences preferences,
        OverlaySnapshot snapshot, ThresholdSettings thresholds, Color foreground, Pen border, Brush captionBrush)
    {
        List<MetricItem> items = BuildMetrics(preferences, snapshot, thresholds, foreground);
        using var leftAlign = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center
        };
        using var rightAlign = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Far,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter
        };
        using var rowDivider = new Pen(Color.FromArgb(28, foreground));

        int y = VerticalPaddingY;
        const int contentLeft = AccentBarWidth + 8;
        int contentWidth = logical.Width - contentLeft - 8;

        for (int i = 0; i < items.Count; i++)
        {
            MetricItem item = items[i];
            if (i > 0)
                graphics.DrawLine(rowDivider, contentLeft, y, logical.Width - 8, y);

            using var valueBrush = new SolidBrush(item.Color);
            graphics.DrawString(item.Label, verticalLabel, captionBrush, new RectangleF(contentLeft, y, 72, VerticalRowHeight), leftAlign);
            graphics.DrawString(item.Value, verticalValue, valueBrush, new RectangleF(contentLeft + 52, y, contentWidth - 52, VerticalRowHeight), rightAlign);
            y += VerticalRowHeight;
        }

        if (preferences.ShowFrametimeGraph)
        {
            if (items.Count > 0)
                graphics.DrawLine(border, contentLeft, y + 2, logical.Width - 8, y + 2);
            var graphRect = new RectangleF(contentLeft, y + 7, contentWidth, VerticalGraphHeight - 12);
            DrawFrametimeGraph(graphics, graphRect, snapshot.RecentFrameTimesMs, foreground);
        }
    }

    private void DrawMinimal(Graphics graphics, Size logical, OverlayPreferences preferences,
        OverlaySnapshot snapshot, ThresholdSettings thresholds, Color foreground, Pen border, Brush captionBrush)
    {
        List<MetricItem> items = BuildMinimalMetrics(preferences, snapshot, thresholds, foreground);
        using var align = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Center
        };

        int x = AccentBarWidth + MinimalPaddingX;
        for (int i = 0; i < items.Count; i++)
        {
            MetricItem item = items[i];
            if (i > 0)
            {
                graphics.DrawLine(border, x - MinimalItemGap / 2f, 7, x - MinimalItemGap / 2f, MinimalHeight - 7);
            }

            float labelWidth = graphics.MeasureString(item.Label, caption, 200, align).Width;
            float valueWidth = graphics.MeasureString(item.Value, compactValue, 200, align).Width;

            using var valueBrush = new SolidBrush(item.Color);
            graphics.DrawString(item.Label, caption, captionBrush, new RectangleF(x, 0, labelWidth + 2, MinimalHeight), align);
            graphics.DrawString(item.Value, compactValue, valueBrush, new RectangleF(x + labelWidth + 3, 0, valueWidth + 2, MinimalHeight), align);
            x += (int)Math.Ceiling(labelWidth + 3 + valueWidth) + MinimalItemGap;
        }

        if (preferences.ShowFrametimeGraph)
        {
            int graphX = logical.Width - MinimalGraphWidth;
            if (items.Count > 0)
                graphics.DrawLine(border, graphX, 6, graphX, MinimalHeight - 6);
            var graphRect = new RectangleF(graphX + 6, 5, MinimalGraphWidth - 12, MinimalHeight - 10);
            DrawFrametimeGraph(graphics, graphRect, snapshot.RecentFrameTimesMs, foreground);
        }
    }

    private void DrawFrametimeGraph(Graphics graphics, RectangleF rect, double[]? samples, Color foreground)
    {
        if (rect.Width <= 4 || rect.Height <= 4)
            return;

        SmoothingMode previousSmoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        try
        {
            using var plotBg = new SolidBrush(Color.FromArgb(36, 0, 0, 0));
            using var plotBorder = new Pen(Color.FromArgb(36, foreground));
            graphics.FillRectangle(plotBg, rect);
            graphics.DrawRectangle(plotBorder, rect.X, rect.Y, rect.Width, rect.Height);

            double maxSample = 0;
            int validCount = 0;
            if (samples is not null)
            {
                foreach (double s in samples)
                {
                    if (double.IsFinite(s) && s > 0)
                    {
                        validCount++;
                        if (s > maxSample)
                            maxSample = s;
                    }
                }
            }

            double axisMax = Math.Max(33.3, maxSample * 1.15);
            float refY = rect.Bottom - (float)(16.6 / axisMax) * rect.Height;
            if (refY > rect.Top && refY < rect.Bottom)
            {
                using var refPen = new Pen(Color.FromArgb(65, foreground)) { DashStyle = DashStyle.Dot };
                graphics.DrawLine(refPen, rect.Left + 1, refY, rect.Right - 1, refY);
            }

            if (validCount < 2 || samples is null)
            {
                using var muted = new SolidBrush(Color.FromArgb(140, foreground));
                using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                graphics.DrawString("FT", graphLabel, muted, rect, center);
                return;
            }

            int count = samples.Length;
            float stepX = (rect.Width - 2) / Math.Max(1, count - 1);
            using var normalPen = new Pen(AccentPurple, 1.5f);
            using var warnPen = new Pen(SpikeAmber, 1.6f);
            using var highPen = new Pen(SpikeRose, 1.8f);

            PointF? prev = null;
            for (int i = 0; i < count; i++)
            {
                double val = samples[i];
                if (!double.IsFinite(val) || val < 0)
                {
                    prev = null;
                    continue;
                }

                float px = rect.Left + 1 + i * stepX;
                float clamped = (float)Math.Clamp(val / axisMax, 0.0, 1.0);
                float py = rect.Bottom - 1 - clamped * (rect.Height - 2);
                var current = new PointF(px, py);

                if (prev is PointF p0)
                {
                    double peak = Math.Max(val, i > 0 && double.IsFinite(samples[i - 1]) ? samples[i - 1] : val);
                    Pen segmentPen = peak > 33.3 ? highPen : peak > 16.6 ? warnPen : normalPen;
                    graphics.DrawLine(segmentPen, p0, current);
                }

                prev = current;
            }
        }
        finally
        {
            graphics.SmoothingMode = previousSmoothing;
        }
    }

    private static Size LogicalSize(OverlayPreferences preferences)
    {
        if (!preferences.HasContent)
            return Size.Empty;

        return preferences.Layout switch
        {
            OverlayLayout.Vertical => new Size(
                VerticalWidth,
                VerticalPaddingY * 2 +
                preferences.MetricCount * VerticalRowHeight +
                (preferences.ShowFrametimeGraph ? VerticalGraphHeight : 0)),
            OverlayLayout.Minimal => LogicalMinimalSize(preferences),
            _ => new Size(
                AccentBarWidth +
                HorizontalMetricsWidth(preferences) +
                (preferences.ShowFrametimeGraph ? HorizontalGraphWidth : 0),
                HorizontalHeight)
        };
    }

    private static int HorizontalMetricsWidth(OverlayPreferences preferences)
    {
        int width = 0;
        if (preferences.ShowCpu) width += DefaultColumnWidth;
        if (preferences.ShowCpuLoad) width += DefaultColumnWidth;
        if (preferences.ShowGpu) width += DefaultColumnWidth;
        if (preferences.ShowGpuLoad) width += DefaultColumnWidth;
        if (preferences.ShowVram) width += VramColumnWidth;
        if (preferences.ShowPower) width += PowerColumnWidth;
        if (preferences.ShowFps) width += DefaultColumnWidth;
        if (preferences.ShowLow1Percent) width += DefaultColumnWidth;
        if (preferences.ShowLow01Percent) width += Low01ColumnWidth;
        if (preferences.ShowFrameTime) width += DefaultColumnWidth;
        return width;
    }

    private static Size LogicalMinimalSize(OverlayPreferences preferences)
    {
        int count = 0;
        if (preferences.ShowFps) count++;
        if (preferences.ShowCpu) count++;
        if (preferences.ShowGpu) count++;
        if (count == 0)
            count = Math.Min(3, preferences.MetricCount);

        int metricsWidth = count > 0 ? MinimalPaddingX * 2 + count * 68 + (count - 1) * MinimalItemGap : 0;
        int totalWidth = AccentBarWidth + metricsWidth + (preferences.ShowFrametimeGraph ? MinimalGraphWidth : 0);
        return new Size(Math.Max(AccentBarWidth + 40, totalWidth), MinimalHeight);
    }

    private static List<MetricItem> BuildMetrics(OverlayPreferences preferences, OverlaySnapshot snapshot,
        ThresholdSettings thresholds, Color foreground)
    {
        var items = new List<MetricItem>(10);
        if (preferences.ShowCpu)
            items.Add(new("CPU", Temperature(snapshot.CpuTemp), TemperatureColor(snapshot.CpuTemp, thresholds.Cpu, preferences), DefaultColumnWidth));
        if (preferences.ShowCpuLoad)
            items.Add(new("CPU %", Percentage(snapshot.CpuLoad), foreground, DefaultColumnWidth));
        if (preferences.ShowGpu)
            items.Add(new("GPU", Temperature(snapshot.GpuTemp), TemperatureColor(snapshot.GpuTemp, thresholds.Gpu, preferences), DefaultColumnWidth));
        if (preferences.ShowGpuLoad)
            items.Add(new("GPU %", Percentage(snapshot.GpuLoad), foreground, DefaultColumnWidth));
        if (preferences.ShowVram)
            items.Add(new("VRAM", Vram(snapshot.GpuVramUsed, snapshot.GpuVramTotal), foreground, VramColumnWidth, CompactFont: true));
        if (preferences.ShowPower)
            items.Add(new("PWR", Power(snapshot.CpuPower, snapshot.GpuPower), foreground, PowerColumnWidth, CompactFont: true));
        if (preferences.ShowFps)
            items.Add(new("FPS", snapshot.Fps?.ToString(CultureInfo.InvariantCulture) ?? Metrics.Missing, foreground, DefaultColumnWidth));
        if (preferences.ShowLow1Percent)
            items.Add(new("1% LOW", snapshot.Low1Percent?.ToString(CultureInfo.InvariantCulture) ?? Metrics.Missing, foreground, DefaultColumnWidth));
        if (preferences.ShowLow01Percent)
            items.Add(new("0.1% LOW", snapshot.Low01Percent?.ToString(CultureInfo.InvariantCulture) ?? Metrics.Missing, foreground, Low01ColumnWidth));
        if (preferences.ShowFrameTime)
            items.Add(new("MS", FrameTime(snapshot.FrameTimeMs), foreground, DefaultColumnWidth));
        return items;
    }

    private static List<MetricItem> BuildMinimalMetrics(OverlayPreferences preferences, OverlaySnapshot snapshot,
        ThresholdSettings thresholds, Color foreground)
    {
        var items = new List<MetricItem>(3);
        if (preferences.ShowFps)
            items.Add(new("FPS", snapshot.Fps?.ToString(CultureInfo.InvariantCulture) ?? Metrics.Missing, foreground, DefaultColumnWidth));
        if (preferences.ShowCpu)
            items.Add(new("CPU", Temperature(snapshot.CpuTemp), TemperatureColor(snapshot.CpuTemp, thresholds.Cpu, preferences), DefaultColumnWidth));
        if (preferences.ShowGpu)
            items.Add(new("GPU", Temperature(snapshot.GpuTemp), TemperatureColor(snapshot.GpuTemp, thresholds.Gpu, preferences), DefaultColumnWidth));

        if (items.Count == 0 && preferences.MetricCount > 0)
        {
            foreach (MetricItem fallback in BuildMetrics(preferences, snapshot, thresholds, foreground))
            {
                items.Add(fallback);
                if (items.Count == 3)
                    break;
            }
        }

        return items;
    }

    private static string Temperature(float? value) =>
        value is float actual && float.IsFinite(actual) ? Metrics.Format(MathF.Round(actual), "°C") : Metrics.Missing;

    private static string Percentage(float? value) =>
        value is float actual && float.IsFinite(actual)
            ? $"{MathF.Round(actual).ToString(CultureInfo.InvariantCulture)}%"
            : Metrics.Missing;

    private static string Vram(float? used, float? total)
    {
        if (used is not float u || !float.IsFinite(u))
            return Metrics.Missing;
        if (total is float t && float.IsFinite(t) && t > 0)
            return $"{u.ToString("0.0", CultureInfo.InvariantCulture)}/{t.ToString("0.0", CultureInfo.InvariantCulture)}G";
        return $"{u.ToString("0.0", CultureInfo.InvariantCulture)}G";
    }

    private static string Power(float? cpuPower, float? gpuPower)
    {
        bool hasCpu = cpuPower is float cp && float.IsFinite(cp);
        bool hasGpu = gpuPower is float gp && float.IsFinite(gp);
        return (hasCpu, hasGpu) switch
        {
            (true, true) => $"CPU {MathF.Round(cpuPower!.Value).ToString(CultureInfo.InvariantCulture)}W · GPU {MathF.Round(gpuPower!.Value).ToString(CultureInfo.InvariantCulture)}W",
            (true, false) => $"CPU {MathF.Round(cpuPower!.Value).ToString(CultureInfo.InvariantCulture)}W",
            (false, true) => $"GPU {MathF.Round(gpuPower!.Value).ToString(CultureInfo.InvariantCulture)}W",
            _ => Metrics.Missing
        };
    }

    private static string FrameTime(double? frameTimeMs) =>
        frameTimeMs is double ms && double.IsFinite(ms)
            ? ms.ToString("0.0", CultureInfo.InvariantCulture)
            : Metrics.Missing;

    public static Color TemperatureColor(float? temperature, int threshold, OverlayPreferences preferences) =>
        (preferences.TemperatureWarnings, temperature) switch
        {
            (true, float value) when value >= threshold => Color.FromArgb(255, 105, 114),
            (true, float value) when value >= threshold - 10 => Color.FromArgb(255, 183, 89),
            _ => preferences.TextColor
        };

    public void Dispose()
    {
        caption.Dispose();
        number.Dispose();
        compactValue.Dispose();
        verticalLabel.Dispose();
        verticalValue.Dispose();
        graphLabel.Dispose();
    }
}
