using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace MorPulse;

internal sealed class TemperatureIcon : IDisposable
{
    private const int MaxTooltipLength = 127;
    private readonly NotifyIcon icon;
    private Icon? image;
    private (string Number, bool Hot)? last;
    private bool disposed;

    public TemperatureIcon(ContextMenuStrip menu)
    {
        icon = new NotifyIcon { ContextMenuStrip = menu, Text = "MorPulse" };
    }

    public bool Visible { set => icon.Visible = value; }

    public event MouseEventHandler MouseClick
    {
        add => icon.MouseClick += value;
        remove => icon.MouseClick -= value;
    }

    public void Update(MeasurementSession session, ThresholdSettings settings)
    {
        float? cpu = session.Get(Metrics.CpuTemperature)?.Value;
        float? gpu = session.Get(Metrics.GpuTemperature)?.Value;
        bool cpuHot = Metrics.IsHot(cpu, settings.Cpu);
        bool gpuHot = Metrics.IsHot(gpu, settings.Gpu);
        bool useGpu = cpu is null || (gpuHot && !cpuHot);
        string number = (useGpu ? gpu : cpu) is float value
            ? MathF.Floor(value).ToString("0", CultureInfo.InvariantCulture)
            : Metrics.Missing;
        bool hot = cpuHot || gpuHot;

        if (last != (number, hot))
        {
            Icon next = CreateImage(number, hot);
            icon.Icon = next;
            image?.Dispose();
            image = next;
            last = (number, hot);
        }

        string cpuLine = $"CPU  {Metrics.Format(cpu, "°C")} · {Metrics.Format(session.Get(Metrics.CpuPower)?.Value, "W")}";
        string gpuLine = $"GPU  {Metrics.Format(gpu, "°C")} · {Metrics.Format(session.Get(Metrics.GpuPower)?.Value, "W")}";
        string tooltip = useGpu ? gpuLine + "\n" + cpuLine : cpuLine + "\n" + gpuLine;
        if (tooltip.Length > MaxTooltipLength)
            tooltip = string.Concat(tooltip.AsSpan(0, MaxTooltipLength - 1), "…");
        if (icon.Text != tooltip)
            icon.Text = tooltip;
    }

    private static Icon CreateImage(string number, bool hot)
    {
        using var bitmap = DashboardIcon.Draw(32, number, hot);

        nint handle = bitmap.GetHicon();
        try
        {
            using Icon borrowed = Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    public void ShowAlert(string title, string message)
    {
        if (disposed || !icon.Visible || string.IsNullOrWhiteSpace(message))
            return;

        try
        {
            string safeTitle = string.IsNullOrWhiteSpace(title) ? "MorPulse" : title;
            icon.ShowBalloonTip(4000, safeTitle, message, ToolTipIcon.Warning);
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
        {
            Debug.WriteLine(ex);
        }
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        icon.Visible = false;
        icon.Dispose();
        image?.Dispose();
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(nint icon);
}
