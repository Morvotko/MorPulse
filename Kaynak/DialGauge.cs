using System.Drawing.Drawing2D;
using System.Globalization;

namespace SicaklikGosterge;

internal sealed class DialGauge : Control
{
    internal static readonly Color PanelColor = Color.FromArgb(16, 22, 32);
    internal static readonly Color TextColor = Color.FromArgb(237, 243, 251);
    internal static readonly Color MutedColor = Color.FromArgb(157, 174, 195);
    internal static readonly Color BorderColor = Color.FromArgb(43, 57, 76);
    private static readonly Color TrackColor = Color.FromArgb(57, 73, 94);
    private static readonly Color Amber = Color.FromArgb(255, 183, 89);
    private static readonly Color Red = Color.FromArgb(255, 105, 114);
    private static readonly Color Green = Color.FromArgb(83, 229, 180);
    private static readonly Color ReadoutBackground = Color.FromArgb(11, 17, 26);
    private const float StartAngle = 160;
    private const float SweepAngle = 220;
    private const float Radius = 72;
    private const int CompactHeight = 216;
    private const int BaseHeight = 256;
    private const int ReadoutStep = 38;
    private const int MemorySegments = 12;
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private readonly Font titleFont = new("Segoe UI Semibold", 13, GraphicsUnit.Pixel);
    private readonly Font valueFont = new("Segoe UI Semibold", 30, GraphicsUnit.Pixel);
    private readonly Font readoutFont = new("Segoe UI Semibold", 15, GraphicsUnit.Pixel);
    private readonly Font captionFont = new("Segoe UI", 11, GraphicsUnit.Pixel);
    private Reading[] readings = [];
    private int? warning;

    private readonly record struct Reading(Sample Sample, float? Minimum, float? Maximum);

    public int CardHeight => readings.Length == 1 && readings[0].Sample.Key != Metrics.RamLoad
        ? CompactHeight
        : BaseHeight + Math.Max(0, (readings.Length - 2) / 2) * ReadoutStep;
    public string MeasurementDetails { get; private set; } = string.Empty;

    public DialGauge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        AccessibleRole = AccessibleRole.Indicator;
        TabStop = false;
    }

    public bool Update(IEnumerable<Measurement> component, ThresholdSettings settings)
    {
        Reading[] next = component.Select(row => new Reading(row.Sample, row.Minimum, row.Maximum))
            .OrderByDescending(PrimaryPriority).ToArray();
        Sample primary = next[0].Sample;
        int? threshold = primary.Key switch
        {
            Metrics.CpuTemperature => settings.Cpu,
            Metrics.GpuTemperature => settings.Gpu,
            _ => null
        };

        if (warning == threshold && readings.AsSpan().SequenceEqual(next))
            return false;

        readings = next;
        warning = threshold;
        AccessibleName = primary.Component;
        MeasurementDetails = string.Join(Environment.NewLine, readings.Select(reading =>
            $"{reading.Sample.Label}: {Metrics.Format(reading.Sample.Value, reading.Sample.Unit)}  " +
            $"(Min {Metrics.Format(reading.Minimum, reading.Sample.Unit)} · Maks {Metrics.Format(reading.Maximum, reading.Sample.Unit)})"));
        if (primary.Key == Metrics.RamLoad && MemoryUsage?.Capacity is float capacity)
            MeasurementDetails += $"{Environment.NewLine}Toplam bellek: {Metrics.Format(capacity, "GiB")}";
        string state = DescribeState(primary);
        AccessibleDescription = state.Length == 0 ? MeasurementDetails : $"{state}. {MeasurementDetails}";
        Invalidate();
        return true;
    }

    private static int PrimaryPriority(Reading reading)
    {
        Sample sample = reading.Sample;
        if (sample.Unit != "°C")
            return sample.Key == Metrics.RamLoad ? 1 : 0;

        return sample.Label == "Sıcaklık" || sample.Label.Contains("Composite", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (readings.Length == 0)
            return;

        Reading primary = readings[0];
        Sample current = primary.Sample;
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        float dpi = DeviceDpi / 96f;
        g.ScaleTransform(dpi, dpi);
        float width = ClientSize.Width / dpi;
        float height = ClientSize.Height / dpi;
        if (width < 100 || height < CompactHeight - 1)
            return;

        Color accent = Accent(current);
        using var card = RoundedCard(width, height);
        using var surface = new LinearGradientBrush(new RectangleF(0, 0, width, height),
            Color.FromArgb(22, 30, 43), PanelColor, 90);
        using var border = new Pen(BorderColor);
        g.FillPath(surface, card);
        g.DrawPath(border, card);

        using var stripe = new SolidBrush(accent);
        g.FillRectangle(stripe, 14, 15, 3, current.Unit == "°C" || current.Key == Metrics.RamLoad ? 29 : 18);
        DrawText(g, current.Component, titleFont, TextColor, new RectangleF(25, 10, width - 39, 20));

        if (current.Key == Metrics.RamLoad)
            DrawMemory(g, current, accent, width);
        else
            DrawStandard(g, primary, accent, width);

        float dividerY = height - 31;
        g.DrawLine(border, 14, dividerY, width - 14, dividerY);
        DrawText(g, $"Min {Metrics.Format(primary.Minimum, current.Unit)}", captionFont, MutedColor,
            new RectangleF(14, dividerY + 4, width / 2 - 18, 20));
        DrawText(g, $"Maks {Metrics.Format(primary.Maximum, current.Unit)}", captionFont, MutedColor,
            new RectangleF(width / 2 + 4, dividerY + 4, width / 2 - 18, 20), StringAlignment.Far);
    }

    private void DrawStandard(Graphics g, Reading primary, Color accent, float width)
    {
        Sample current = primary.Sample;
        bool hasTemperature = current.Unit == "°C";
        if (hasTemperature)
        {
            DrawText(g, current.Label, captionFont, MutedColor, new RectangleF(25, 30, width - 39, 16));
            float bottom = Math.Min(current.Value ?? 0, primary.Minimum ?? 0);
            float low = Math.Min(0, MathF.Floor(bottom / 20) * 20);
            float peak = Math.Max(current.Value ?? 0, primary.Maximum ?? 0);
            float upperLimit = Math.Max(peak, warning.GetValueOrDefault() + 15);
            float high = Math.Max(120, MathF.Ceiling(upperLimit / 20) * 20);
            DrawDial(g, new PointF(width / 2, 116), current, accent, low, high);
        }
        else
        {
            DrawText(g, current.Label, captionFont, MutedColor,
                new RectangleF(12, 87, width - 24, 16), StringAlignment.Center);
        }

        float valueY = hasTemperature ? 132 : 101;
        DrawText(g, Metrics.Format(current.Value, current.Unit), valueFont, hasTemperature ? TextColor : accent,
            new RectangleF(12, valueY, width - 24, 36), StringAlignment.Center);
        DrawText(g, DescribeState(current), captionFont, accent,
            new RectangleF(12, valueY + 36, width - 24, 15), StringAlignment.Center);

        if (readings.Length > 1)
            DrawReadouts(g, width);
    }

    private Sample? MemoryUsage => readings.FirstOrDefault(reading => reading.Sample.Key == Metrics.RamUsed).Sample;

    private void DrawMemory(Graphics g, Sample load, Color accent, float width)
    {
        DrawText(g, "Bellek kullanımı", captionFont, MutedColor, new RectangleF(25, 30, width - 39, 16));
        DrawText(g, Metrics.Format(load.Value, load.Unit), valueFont, accent,
            new RectangleF(14, 54, width - 28, 36), StringAlignment.Center);
        DrawText(g, DescribeState(load), captionFont, accent,
            new RectangleF(14, 91, width - 28, 15), StringAlignment.Center);

        const float inset = 20;
        const float gap = 4;
        const float segmentTop = 114;
        const float segmentHeight = 26;
        float trackWidth = width - 2 * inset;
        float segmentWidth = (trackWidth - (MemorySegments - 1) * gap) / MemorySegments;
        float filledSegments = Math.Clamp((load.Value ?? 0) / 100, 0, 1) * MemorySegments;
        using var track = new SolidBrush(TrackColor);
        using var active = new LinearGradientBrush(new RectangleF(0, segmentTop, 1, segmentHeight),
            accent, Color.FromArgb(155, accent), 90);
        for (int index = 0; index < MemorySegments; index++)
        {
            float x = inset + index * (segmentWidth + gap);
            g.FillRectangle(track, x, segmentTop, segmentWidth, segmentHeight);
            float fill = Math.Clamp(filledSegments - index, 0, 1) * segmentWidth;
            if (fill > 0)
                g.FillRectangle(active, x, segmentTop, fill, segmentHeight);
        }

        var scale = new RectangleF(inset, 146, trackWidth, 16);
        DrawText(g, "0 %", captionFont, MutedColor, scale);
        DrawText(g, "50 %", captionFont, MutedColor, scale, StringAlignment.Center);
        DrawText(g, "100 %", captionFont, MutedColor, scale, StringAlignment.Far);

        Sample? memory = MemoryUsage;
        const float y = 181;
        float column = (width - 28) / 2;
        using var background = new SolidBrush(ReadoutBackground);
        using var separator = new Pen(BorderColor);
        g.FillRectangle(background, 14, y, width - 28, 39);
        g.DrawLine(separator, width / 2, y + 7, width / 2, y + 32);
        DrawReadout(g, "Kullanılan", Metrics.Format(memory?.Value, "GiB"),
            memory is null ? MutedColor : Accent(memory), 14, y + 2, column);
        DrawReadout(g, "Toplam", Metrics.Format(memory?.Capacity, "GiB"), TextColor,
            14 + column, y + 2, column);
    }

    private void DrawDial(Graphics g, PointF center, Sample current, Color accent, float low, float high)
    {
        float range = high - low;
        var arc = new RectangleF(center.X - Radius, center.Y - Radius, Radius * 2, Radius * 2);
        using var track = new Pen(TrackColor, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(track, arc, StartAngle, SweepAngle);

        if (warning is int threshold)
        {
            float warningStart = (Math.Max(low, threshold - 10) - low) / range;
            float hotStart = (threshold - low) / range;
            DrawArc(g, arc, Color.FromArgb(132, 94, 56), warningStart, hotStart);
            DrawArc(g, arc, Color.FromArgb(128, 55, 70), hotStart, 1);
        }

        using var minor = new Pen(TrackColor);
        using var major = new Pen(MutedColor, 1.4f);
        for (int tick = 0; tick <= 20; tick++)
        {
            float angle = Angle(tick / 20f);
            bool marked = tick % 5 == 0;
            g.DrawLine(marked ? major : minor, PointAt(center, Radius - 6, angle),
                PointAt(center, Radius - (marked ? 13 : 10), angle));
        }

        if (current.Value is float value)
        {
            float fraction = Math.Clamp((value - low) / range, 0, 1);
            if (fraction > 0)
                DrawArc(g, arc, Color.FromArgb(171, accent), 0, fraction);
            float angle = Angle(fraction);
            using var needle = new Pen(accent, 2.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLine(needle, PointAt(center, -7, angle), PointAt(center, Radius - 17, angle));
        }

        using var hub = new SolidBrush(accent);
        using var hubCenter = new SolidBrush(PanelColor);
        g.FillEllipse(hub, center.X - 4, center.Y - 4, 8, 8);
        g.FillEllipse(hubCenter, center.X - 2, center.Y - 2, 4, 4);
        DrawText(g, low.ToString("0.#", Turkish), captionFont, MutedColor,
            new RectangleF(center.X - 99, 143, 39, 15), StringAlignment.Center);
        DrawText(g, high.ToString("0.#", Turkish), captionFont, MutedColor,
            new RectangleF(center.X + 60, 143, 39, 15), StringAlignment.Center);
    }

    private void DrawReadouts(Graphics g, float width)
    {
        using var background = new SolidBrush(ReadoutBackground);
        using var line = new Pen(BorderColor);
        for (int index = 1; index < readings.Length; index += 2)
        {
            float y = 186 + (index - 1) / 2 * ReadoutStep;
            float available = width - 28;
            bool paired = index + 1 < readings.Length;
            float column = paired ? available / 2 : available;
            g.FillRectangle(background, 14, y, available, 35);
            Sample first = readings[index].Sample;
            DrawReadout(g, first.Label, Metrics.Format(first.Value, first.Unit), Accent(first), 14, y, column);
            if (paired)
            {
                g.DrawLine(line, width / 2, y + 5, width / 2, y + 30);
                Sample second = readings[index + 1].Sample;
                DrawReadout(g, second.Label, Metrics.Format(second.Value, second.Unit), Accent(second), 14 + column, y, column);
            }
        }
    }

    private void DrawReadout(Graphics g, string label, string value, Color accent, float x, float y, float width)
    {
        DrawText(g, label, captionFont, MutedColor,
            new RectangleF(x + 4, y, width - 8, 15), StringAlignment.Center);
        DrawText(g, value, readoutFont, accent,
            new RectangleF(x + 4, y + 13, width - 8, 21), StringAlignment.Center);
    }

    private Color Accent(Sample current)
    {
        if (current.Value is not float value)
            return MutedColor;
        if (current.Key == readings[0].Sample.Key && warning is int threshold)
            return Metrics.IsHot(value, threshold) ? Red : value >= threshold - 10 ? Amber : Green;

        return current.Unit switch
        {
            "%" when value >= 85 => Amber,
            "%" => Color.FromArgb(139, 170, 255),
            "W" => Color.FromArgb(193, 158, 255),
            "GiB" => Color.FromArgb(114, 215, 166),
            "RPM" => Color.FromArgb(247, 206, 121),
            _ => Color.FromArgb(92, 211, 238)
        };
    }

    private string DescribeState(Sample current)
    {
        if (current.Value is not float value)
            return "Ölçüm yok";

        if (warning is int threshold)
        {
            if (Metrics.IsHot(value, threshold))
                return $"Sıcaklık uyarısı · {threshold} °C";
            if (value >= threshold - 10)
                return $"Eşiğe yakın · {threshold} °C";

            return $"Uyarı eşiği · {threshold} °C";
        }

        return current.Unit == "%" && value >= 85 ? "Yüksek kullanım" : string.Empty;
    }

    private static float Angle(float fraction) => StartAngle + SweepAngle * fraction;

    private static PointF PointAt(PointF center, float radius, float angle)
    {
        float radians = angle * MathF.PI / 180;
        return new PointF(center.X + radius * MathF.Cos(radians), center.Y + radius * MathF.Sin(radians));
    }

    private static void DrawArc(Graphics g, RectangleF bounds, Color color, float from, float to)
    {
        using var pen = new Pen(color, 4) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawArc(pen, bounds, Angle(from), SweepAngle * (to - from));
    }

    private static GraphicsPath RoundedCard(float width, float height)
    {
        const float corner = 22;
        var path = new GraphicsPath();
        path.AddArc(1, 1, corner, corner, 180, 90);
        path.AddArc(width - corner - 1, 1, corner, corner, 270, 90);
        path.AddArc(width - corner - 1, height - corner - 1, corner, corner, 0, 90);
        path.AddArc(1, height - corner - 1, corner, corner, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void DrawText(Graphics g, string text, Font font, Color color, RectangleF bounds,
        StringAlignment alignment = StringAlignment.Near)
    {
        using var brush = new SolidBrush(color);
        using var layout = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = alignment,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter
        };
        g.DrawString(text, font, brush, bounds, layout);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            titleFont.Dispose();
            valueFont.Dispose();
            readoutFont.Dispose();
            captionFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
