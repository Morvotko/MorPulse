using System.Drawing.Text;
using System.Globalization;

namespace MorPulse;

internal sealed class OverlayVisual : IDisposable
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private const int MetricWidth = 84;
    private const int Height = 52;
    private readonly Font caption = new("Segoe UI Semibold", 10, GraphicsUnit.Pixel);
    private readonly Font number = new("Segoe UI Semibold", 19, GraphicsUnit.Pixel);

    public static Size ScaledSize(OverlayPreferences preferences, float dpiScale, Size available)
    {
        if (preferences.MetricCount == 0 || available.Width <= 0 || available.Height <= 0)
            return Size.Empty;

        int width = preferences.MetricCount * MetricWidth;
        float scale = Math.Min(preferences.SizePercent / 100f * dpiScale,
            Math.Min(available.Width / (float)width, available.Height / (float)Height));
        return new Size(Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(Height * scale)));
    }

    public void Draw(Graphics graphics, Rectangle bounds, OverlayPreferences preferences,
        float? cpu, float? gpu, int? fps, ThresholdSettings thresholds,
        int? low1Percent = null, double? frameTimeMs = null)
    {
        if (preferences.MetricCount == 0 || bounds.IsEmpty)
            return;

        int width = preferences.MetricCount * MetricWidth;
        var previous = graphics.Save();
        try
        {
            graphics.TranslateTransform(bounds.X, bounds.Y);
            graphics.ScaleTransform(bounds.Width / (float)width, bounds.Height / (float)Height);
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            Color foreground = preferences.TextColor;
            using var background = new SolidBrush(preferences.BackgroundColor);
            using var border = new Pen(Color.FromArgb(68, foreground));
            using var captionBrush = new SolidBrush(Color.FromArgb(192, foreground));
            using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            graphics.FillRectangle(background, 0, 0, width, Height);
            graphics.DrawRectangle(border, 0.5f, 0.5f, width - 1, Height - 1);
            for (int x = MetricWidth; x < width; x += MetricWidth)
                graphics.DrawLine(border, x, 10, x, 42);

            int left = 0;
            if (preferences.ShowCpu)
                DrawMetric("CPU", Temperature(cpu), TemperatureColor(cpu, thresholds.Cpu, preferences));
            if (preferences.ShowGpu)
                DrawMetric("GPU", Temperature(gpu), TemperatureColor(gpu, thresholds.Gpu, preferences));
            if (preferences.ShowFps)
                DrawMetric("FPS", fps?.ToString(CultureInfo.InvariantCulture) ?? Metrics.Missing, foreground);
            if (preferences.ShowLow1Percent)
                DrawMetric("1% LOW", low1Percent?.ToString(CultureInfo.InvariantCulture) ?? Metrics.Missing, foreground);
            if (preferences.ShowFrameTime)
                DrawMetric("MS", frameTimeMs is double ms && double.IsFinite(ms) ? ms.ToString("0.0", Turkish) : Metrics.Missing, foreground);

            void DrawMetric(string label, string value, Color color)
            {
                using var valueBrush = new SolidBrush(color);
                graphics.DrawString(label, caption, captionBrush, new RectangleF(left, 6, MetricWidth, 14), center);
                graphics.DrawString(value, number, valueBrush, new RectangleF(left, 20, MetricWidth, 26), center);
                left += MetricWidth;
            }
        }
        finally
        {
            graphics.Restore(previous);
        }
    }

    private static string Temperature(float? value) =>
        value is float actual ? Metrics.Format(MathF.Round(actual), "°C") : Metrics.Missing;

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
    }
}
